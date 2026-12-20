using System.Text;
using System.Text.Json;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_UserIO;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace ConstructorBots.Experience;

/// <summary>
/// A host-neutral first-person navigation session. Device adapters create semantic
/// interactions; this session validates them and owns the authoritative player pose.
/// Optional revisioned Physics snapshots can provide bounded static-AABB movement and
/// geometric support evidence; dynamic grounding remains Physics-owned integration work.
/// </summary>
public sealed class FirstPersonPlayerSession : IDisposable
{
    public const string ProcessingGroup = "ConstructorBots.Player";
    public const string StateMachineName = "ConstructorBots.PlayerSession";

    public const string MoveIntent = "constructorbots.navigation.move";
    public const string LookIntent = "constructorbots.navigation.look";
    public const string InspectIntent = "constructorbots.navigation.inspect";

    public const string MovePayloadSchema = "constructorbots.navigation.axes.v1";
    public const string LookPayloadSchema = "constructorbots.navigation.look-delta.v1";
    public const string StationPayloadSchema = "constructorbots.station-reference.v1";

    private const string ActiveState = "Active";
    private const string PausedState = "Paused";
    private const string CompletedState = "Completed";
    private const double MaximumFrameSeconds = 0.25d;
    private const double MinimumAxisMagnitude = 0.000001d;

    private readonly PlayerContext _context;
    private readonly FSMHandle _handle;
    private readonly double _movementSpeed;
    private double _pendingYawDelta;
    private double _pendingPitchDelta;
    private bool _disposed;
    private string? _lastPhysicsWorldSnapshotId;
    private string? _lastPhysicsCoordinateFrameId;
    private long _lastPhysicsWorldRevision;
    private long _lastPhysicsLogicalTick;

    public FirstPersonPlayerSession(string playerName = "ConstructorBots Player", double movementSpeed = 5d)
    {
        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("A player name is required.", nameof(playerName));
        if (!double.IsFinite(movementSpeed) || movementSpeed <= 0d || movementSpeed > 100d)
            throw new ArgumentOutOfRangeException(nameof(movementSpeed), "Movement speed must be finite and between 0 and 100 units per second.");

        _movementSpeed = movementSpeed;
        _context = new PlayerContext(playerName);
        EnsureStateMachineDefinition();
        _handle = FsmApi.Create.CreateInstance(StateMachineName, _context, ProcessingGroup);
    }

    /// <summary>
    /// The host must call FsmApi.Interaction.Update(ProcessingGroup) exactly once per
    /// host frame, before advancing its player sessions. Do not call it once per session:
    /// the processing group contains every live player handle in this host process.
    /// FSM_API runtime interaction must remain serialized on the host thread.
    /// </summary>
    public static string StateProcessingGroup => ProcessingGroup;

    public string CurrentState => _handle.CurrentState;
    public bool IsDisposed => _disposed;

    /// <summary>Gets the latest host-committed Physics evidence; support remains geometric, not grounded state.</summary>
    public FirstPersonPhysicsObservation? LastPhysicsObservation { get; private set; }

    /// <summary>
    /// Converts a validated source-neutral UserIO interaction into player input or a
    /// host-gated inspection request. Source labels are descriptive, not trusted identity.
    /// </summary>
    public SemanticFeedback ApplyInteraction(
        SemanticInteraction interaction,
        bool stationWithinRange = false)
    {
        ArgumentNullException.ThrowIfNull(interaction);
        ThrowIfDisposed();

        if (interaction.Context.CorrelationId == Guid.Empty)
            return Feedback(interaction, FeedbackKind.Rejected, "The interaction correlation ID is required.");

        if (_context.PauseRequested || _context.CompletionRequested || CurrentState != ActiveState)
            return Feedback(interaction, FeedbackKind.Rejected, "The player session is not accepting input in its current state.");

        switch (interaction.Intent.Name)
        {
            case MoveIntent:
                if (!TryReadJson(interaction, MovePayloadSchema, out MovementAxes? axes)
                    || axes is null
                    || !double.IsFinite(axes.Forward)
                    || !double.IsFinite(axes.Strafe)
                    || Math.Abs(axes.Forward) > 1d
                    || Math.Abs(axes.Strafe) > 1d)
                {
                    return Feedback(interaction, FeedbackKind.Rejected, "Movement payload was invalid or outside the supported axis range.");
                }

                _context.ForwardAxis = axes.Forward;
                _context.StrafeAxis = axes.Strafe;
                return Feedback(interaction, FeedbackKind.Accepted, "Movement input accepted by the player host.");

            case LookIntent:
                if (!TryReadJson(interaction, LookPayloadSchema, out LookDelta? look)
                    || look is null
                    || !double.IsFinite(look.YawDegrees)
                    || !double.IsFinite(look.PitchDegrees)
                    || Math.Abs(look.YawDegrees) > 360d
                    || Math.Abs(look.PitchDegrees) > 180d)
                {
                    return Feedback(interaction, FeedbackKind.Rejected, "Look payload was invalid or outside the supported delta range.");
                }

                _pendingYawDelta = Math.Clamp(_pendingYawDelta + look.YawDegrees, -720d, 720d);
                _pendingPitchDelta = Math.Clamp(_pendingPitchDelta + look.PitchDegrees, -360d, 360d);
                return Feedback(interaction, FeedbackKind.Accepted, "Look input accepted independently of movement.");

            case InspectIntent:
                if (!TryReadStationReference(interaction, out var stationId))
                    return Feedback(interaction, FeedbackKind.Rejected, "Station reference payload was invalid.");

                if (!stationWithinRange)
                    return Feedback(interaction, FeedbackKind.Rejected, "The host rejected inspection because the player is not within station range.");

                _context.LastInspectedStationId = stationId;
                return Feedback(interaction, FeedbackKind.Accepted, "The host accepted the station inspection request.");

            default:
                return Feedback(interaction, FeedbackKind.Rejected, "The player host does not recognize this semantic intent.");
        }
    }

    /// <summary>Requests a pause. The host applies the state transition on its next group update.</summary>
    public void Pause()
    {
        ThrowIfDisposed();
        if (_context.CompletionRequested || CurrentState == CompletedState)
            return;

        _context.PauseRequested = true;
        ClearHeldInput();
    }

    /// <summary>Requests a resume. The host applies the state transition on its next group update.</summary>
    public void Resume()
    {
        ThrowIfDisposed();
        if (_context.CompletionRequested || CurrentState == CompletedState)
            return;

        _context.PauseRequested = false;
        ClearHeldInput();
    }

    /// <summary>Marks the session complete. The terminal state is applied on the next group update.</summary>
    public void Complete()
    {
        ThrowIfDisposed();
        _context.CompletionRequested = true;
        ClearHeldInput();
    }

    /// <summary>
    /// Advances this player's pose after the host has updated the shared FSM processing
    /// group once for the frame. This method does not tick FSM_API or own a scheduler.
    /// </summary>
    public PlayerNavigationSnapshot AdvanceFrame(
        double elapsedSeconds,
        FirstPersonPhysicsWorldSnapshot? physicsWorld = null)
    {
        ThrowIfDisposed();
        if (!double.IsFinite(elapsedSeconds) || elapsedSeconds < 0d || elapsedSeconds > MaximumFrameSeconds)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds), $"Frame delta must be finite and between 0 and {MaximumFrameSeconds} seconds.");

        if (_context.PauseRequested || _context.CompletionRequested || CurrentState != ActiveState)
        {
            ClearHeldInput();
            return Snapshot();
        }

        _context.YawDegrees = WrapDegrees(_context.YawDegrees + _pendingYawDelta);
        _context.PitchDegrees = Math.Clamp(_context.PitchDegrees + _pendingPitchDelta, -80d, 80d);
        _pendingYawDelta = 0d;
        _pendingPitchDelta = 0d;

        var forward = _context.ForwardAxis;
        var strafe = _context.StrafeAxis;
        var magnitude = Math.Sqrt((forward * forward) + (strafe * strafe));
        if (magnitude > 1d)
        {
            forward /= magnitude;
            strafe /= magnitude;
        }

        var radians = _context.YawDegrees * Math.PI / 180d;
        var forwardX = Math.Sin(radians);
        var forwardZ = -Math.Cos(radians);
        var rightX = Math.Cos(radians);
        var rightZ = Math.Sin(radians);
        var distance = _movementSpeed * elapsedSeconds;
        var requestedDisplacement = new Vector3d(
            ((forwardX * forward) + (rightX * strafe)) * distance,
            0d,
            ((forwardZ * forward) + (rightZ * strafe)) * distance);

        if (physicsWorld is null)
        {
            _context.X += requestedDisplacement.X;
            _context.Z += requestedDisplacement.Z;
            _context.IsMoving = Math.Abs(forward) > MinimumAxisMagnitude || Math.Abs(strafe) > MinimumAxisMagnitude;
            LastPhysicsObservation = null;
            return Snapshot();
        }

        AdvanceWithPhysics(physicsWorld, requestedDisplacement);
        return Snapshot();
    }

    private void AdvanceWithPhysics(
        FirstPersonPhysicsWorldSnapshot world,
        Vector3d requestedDisplacement)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (_lastPhysicsWorldSnapshotId is not null
            && !string.Equals(_lastPhysicsWorldSnapshotId, world.WorldSnapshotId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The player session cannot silently switch Physics world snapshot identities.");
        }
        if (_lastPhysicsCoordinateFrameId is not null
            && !string.Equals(_lastPhysicsCoordinateFrameId, world.CoordinateFrameId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The player session cannot silently switch Physics coordinate frames.");
        }
        if (world.WorldRevision < _lastPhysicsWorldRevision)
            throw new InvalidOperationException("A stale Physics world revision cannot be applied to the player session.");
        if (world.LogicalTick <= _lastPhysicsLogicalTick)
            throw new InvalidOperationException("Physics logical ticks must increase monotonically for each player observation.");

        var currentBounds = CreatePlayerBounds(_context.X, _context.Z);
        var isNewWorldRevision = _lastPhysicsWorldSnapshotId is null
            || world.WorldRevision > _lastPhysicsWorldRevision;

        if (isNewWorldRevision && _lastPhysicsWorldSnapshotId is not null)
        {
            var currentSupport = FirstPersonPhysicsAdapter.Resolve(
                currentBounds,
                Vector3d.Zero,
                world.Obstacles,
                maximumSupportSeparationMetres: 0d);
            if (!currentSupport.IsMovementSupported || !currentSupport.HasGeometricSupportSurface)
            {
                LastPhysicsObservation = CreatePhysicsObservation(
                    world,
                    currentSupport,
                    requestedDisplacement,
                    worldRevisionAccepted: false);
                _lastPhysicsLogicalTick = world.LogicalTick;
                _context.IsMoving = false;
                return;
            }
        }

        var resolution = FirstPersonPhysicsAdapter.Resolve(
            currentBounds,
            requestedDisplacement,
            world.Obstacles,
            maximumSupportSeparationMetres: 0d);

        const bool worldRevisionAccepted = true;
        if (resolution.IsMovementSupported && resolution.HasGeometricSupportSurface)
        {
            _context.X = (resolution.ProposedBounds.Min.X + resolution.ProposedBounds.Max.X) / 2d;
            _context.Z = (resolution.ProposedBounds.Min.Z + resolution.ProposedBounds.Max.Z) / 2d;
            var achieved = resolution.Movement.AchievedDisplacement;
            _context.IsMoving = Math.Abs(achieved.X) > 1e-9d || Math.Abs(achieved.Z) > 1e-9d;
        }
        else
        {
            _context.IsMoving = false;
        }

        _lastPhysicsWorldSnapshotId = world.WorldSnapshotId;
        _lastPhysicsCoordinateFrameId = world.CoordinateFrameId;
        _lastPhysicsWorldRevision = world.WorldRevision;
        _lastPhysicsLogicalTick = world.LogicalTick;
        LastPhysicsObservation = CreatePhysicsObservation(
            world,
            resolution,
            requestedDisplacement,
            worldRevisionAccepted);
    }

    private static AxisAlignedBounds CreatePlayerBounds(double x, double z) =>
        new(x - 0.3d, 0d, z - 0.3d, x + 0.3d, 1.8d, z + 0.3d);

    private static FirstPersonPhysicsObservation CreatePhysicsObservation(
        FirstPersonPhysicsWorldSnapshot world,
        FirstPersonPhysicsResolution resolution,
        Vector3d requestedDisplacement,
        bool worldRevisionAccepted)
    {
        var movement = resolution.Movement;
        var tangentialOverlaps = movement.TangentialCollisionEvidence is { } tangent
            ? tangent.InitialOverlapObstacleIds
            : Enumerable.Empty<string>();
        var tangentialImpacts = movement.TangentialCollisionEvidence is { } tangentEvidence
            ? tangentEvidence.Impacts.Select(impact => impact.ObstacleId)
            : Enumerable.Empty<string>();
        var contacts = movement.InitialCollisionEvidence.InitialOverlapObstacleIds
            .Concat(movement.InitialCollisionEvidence.Impacts.Select(impact => impact.ObstacleId))
            .Concat(tangentialOverlaps)
            .Concat(tangentialImpacts)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        return new FirstPersonPhysicsObservation(
            world.WorldSnapshotId,
            world.WorldRevision,
            world.LogicalTick,
            world.CoordinateFrameId,
            world.LengthUnitId,
            movement.Status,
            resolution.IsMovementSupported,
            requestedDisplacement,
            movement.AchievedDisplacement,
            resolution.SupportObservation.Status,
            resolution.HasGeometricSupportSurface,
            Array.AsReadOnly(contacts),
            resolution.SupportObservation.SupportingObstacleIds,
            resolution.SupportObservation.VerticalGapMetres,
            worldRevisionAccepted);
    }

    public PlayerNavigationSnapshot Snapshot()
    {
        ThrowIfDisposed();
        return new PlayerNavigationSnapshot(
            _context.X,
            _context.Z,
            _context.YawDegrees,
            _context.PitchDegrees,
            _context.ForwardAxis,
            _context.StrafeAxis,
            _context.IsMoving,
            CurrentState,
            _context.LastInspectedStationId);
    }

    /// <summary>
    /// Explicitly destroys this session's FSM_API handle. Call on the same serialized
    /// host thread used for group updates; FSM_API destruction is not a concurrent operation.
    /// The caller-owned context is not disposed by FSM_API.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _context.IsValid = false;
        FsmApi.Interaction.DestroyInstance(_handle);
        _disposed = true;
    }

    private static void EnsureStateMachineDefinition()
    {
        if (FsmApi.Interaction.Exists(StateMachineName, ProcessingGroup))
            return;

        FsmApi.Create.CreateFiniteStateMachine(
                StateMachineName,
                processRate: -1,
                processingGroup: ProcessingGroup)
            .State(ActiveState, onEnter: null, onUpdate: null, onExit: null)
            .State(PausedState, onEnter: null, onUpdate: null, onExit: null)
            .State(CompletedState, onEnter: null, onUpdate: null, onExit: null)
            .WithInitialState(ActiveState)
            .Transition(ActiveState, CompletedState, context => ((PlayerContext)context).CompletionRequested)
            .Transition(ActiveState, PausedState, context => ((PlayerContext)context).PauseRequested)
            .Transition(PausedState, CompletedState, context => ((PlayerContext)context).CompletionRequested)
            .Transition(PausedState, ActiveState, context => !((PlayerContext)context).PauseRequested)
            .BuildDefinition();
    }

    private static bool TryReadJson<T>(SemanticInteraction interaction, string schema, out T? value)
        where T : class
    {
        value = null;
        var payload = interaction.Payload;
        if (payload is null
            || payload.MediaType != "application/json"
            || payload.Schema != schema
            || payload.Data.Length is 0 or > 256)
        {
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize<T>(payload.Data.Span);
            return value is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryReadStationReference(SemanticInteraction interaction, out string stationId)
    {
        stationId = string.Empty;
        var payload = interaction.Payload;
        if (payload is null
            || payload.MediaType != "text/plain"
            || payload.Schema != StationPayloadSchema
            || payload.Data.Length is 0 or > 128)
        {
            return false;
        }

        try
        {
            stationId = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(payload.Data.Span);
        }
        catch (DecoderFallbackException)
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(stationId)
            && stationId.Length <= 128
            && !stationId.Any(char.IsControl);
    }

    private static SemanticFeedback Feedback(
        SemanticInteraction interaction,
        FeedbackKind kind,
        string message) =>
        new(interaction.Context.CorrelationId, kind, message);

    private static double WrapDegrees(double degrees)
    {
        var wrapped = degrees % 360d;
        return wrapped < 0d ? wrapped + 360d : wrapped;
    }

    private void ClearHeldInput()
    {
        _context.ForwardAxis = 0d;
        _context.StrafeAxis = 0d;
        _context.IsMoving = false;
        _pendingYawDelta = 0d;
        _pendingPitchDelta = 0d;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(FirstPersonPlayerSession));
    }

    private sealed class PlayerContext(string name) : IStateContext
    {
        public string Name { get; set; } = name;
        public bool IsValid { get; set; } = true;
        public bool PauseRequested { get; set; }
        public bool CompletionRequested { get; set; }
        public bool IsMoving { get; set; }
        public double X { get; set; }
        public double Z { get; set; }
        public double YawDegrees { get; set; }
        public double PitchDegrees { get; set; }
        public double ForwardAxis { get; set; }
        public double StrafeAxis { get; set; }
        public string? LastInspectedStationId { get; set; }
    }

    private sealed record MovementAxes(double Forward, double Strafe);
    private sealed record LookDelta(double YawDegrees, double PitchDegrees);
}

public sealed record PlayerNavigationSnapshot(
    double X,
    double Z,
    double YawDegrees,
    double PitchDegrees,
    double ForwardAxis,
    double StrafeAxis,
    bool IsMoving,
    string State,
    string? LastInspectedStationId);
