using System.Text;
using System.Text.Json;
using ConstructorBots.Experience;
using TheSingularityWorkshop.FSM_API;
using TheSingularityWorkshop.FSM_UserIO;

namespace ConstructorBots.Simulation.Tests;

public static class FirstPersonNavigationAssertions
{
    public static void Run()
    {
        using var keyboard = new FirstPersonPlayerSession("keyboard-player");
        using var touch = new FirstPersonPlayerSession("touch-player");

        Require(keyboard.CurrentState == "Active" && touch.CurrentState == "Active",
            "each player receives an independent live FSM_API session handle");

        Require(keyboard.ApplyInteraction(Move("keyboard", 1d, 0d, Id(1))).Kind == FeedbackKind.Accepted,
            "keyboard movement maps to the source-neutral movement intent");
        Require(touch.ApplyInteraction(Move("touch", 1d, 0d, Id(2))).Kind == FeedbackKind.Accepted,
            "touch movement maps to the same source-neutral movement intent");

        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var keyboardMoved = keyboard.AdvanceFrame(1d / 60d);
        var touchMoved = touch.AdvanceFrame(1d / 60d);
        Require(keyboardMoved.Z < 0d, "forward movement advances along the initial forward axis");
        Require(Near(keyboardMoved.X, touchMoved.X) && Near(keyboardMoved.Z, touchMoved.Z),
            "keyboard and touch produce equivalent authoritative player movement");

        Require(keyboard.ApplyInteraction(Look("pointer", 270d, -12d, Id(3))).Kind == FeedbackKind.Accepted,
            "pointer look is a separate semantic interaction");
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var looked = keyboard.AdvanceFrame(0d);
        Require(Near(looked.YawDegrees, 270d) && Near(looked.PitchDegrees, -12d),
            "yaw can rotate through the full circle while pitch remains independently bounded");

        Require(keyboard.ApplyInteraction(Look("pointer", 90d, 0d, Id(4))).Kind == FeedbackKind.Accepted,
            "additional look deltas are accepted");
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var wrapped = keyboard.AdvanceFrame(0d);
        Require(Near(wrapped.YawDegrees, 0d), "yaw wraps cleanly across 360 degrees");

        Require(keyboard.ApplyInteraction(Look("pointer", 0d, 180d, Id(5))).Kind == FeedbackKind.Accepted,
            "a finite pitch delta is accepted");
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var boundedPitch = keyboard.AdvanceFrame(0d);
        Require(Near(boundedPitch.PitchDegrees, 80d), "pitch is clamped before camera inversion");

        var beforeRelease = keyboard.Snapshot();
        Require(keyboard.ApplyInteraction(Move("keyboard", 0d, 0d, Id(6))).Kind == FeedbackKind.Accepted,
            "a zero-axis source-loss/release observation is accepted");
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var afterRelease = keyboard.AdvanceFrame(1d / 60d);
        Require(Near(beforeRelease.X, afterRelease.X) && Near(beforeRelease.Z, afterRelease.Z) && !afterRelease.IsMoving,
            "source loss releases held movement instead of leaving the player drifting");

        var invalid = new SemanticInteraction(
            new SemanticIntent(FirstPersonPlayerSession.MoveIntent),
            new InteractionContext(Id(7), ParticipantId: "test"),
            new SemanticObservation("keyboard.axes", DateTimeOffset.UnixEpoch, "keyboard", Confidence: 1d),
            new SemanticExpression("move.axes", DateTimeOffset.UnixEpoch, "keyboard"),
            new SemanticPayload("application/json", FirstPersonPlayerSession.MovePayloadSchema,
                Encoding.UTF8.GetBytes("{\"Forward\":NaN,\"Strafe\":0}")));
        Require(keyboard.ApplyInteraction(invalid).Kind == FeedbackKind.Rejected,
            "non-finite movement payloads fail closed");

        var missingCorrelation = Inspect("foundry-crane-01", Guid.Empty);
        Require(keyboard.ApplyInteraction(missingCorrelation, stationWithinRange: true).Kind == FeedbackKind.Rejected,
            "interactions without a correlation ID fail closed");

        var malformedStationReference = new SemanticInteraction(
            new SemanticIntent(FirstPersonPlayerSession.InspectIntent),
            new InteractionContext(Id(8), ParticipantId: "test-player"),
            new SemanticObservation("activate", DateTimeOffset.UnixEpoch, "pointer-or-keyboard", Confidence: 1d),
            new SemanticExpression("station.inspect", DateTimeOffset.UnixEpoch, "pointer-or-keyboard"),
            new SemanticPayload("text/plain", FirstPersonPlayerSession.StationPayloadSchema, new byte[] { 0xC3, 0x28 }));
        Require(keyboard.ApplyInteraction(malformedStationReference, stationWithinRange: true).Kind == FeedbackKind.Rejected,
            "malformed UTF-8 station references fail closed instead of being replacement-decoded");

        var inspect = Inspect("foundry-crane-01", Id(9));
        Require(keyboard.ApplyInteraction(inspect, stationWithinRange: true).Kind == FeedbackKind.Accepted,
            "inspection is a distinct host-gated semantic intent");
        Require(keyboard.Snapshot().LastInspectedStationId == "foundry-crane-01",
            "accepted inspection records the station identity");
        Require(keyboard.ApplyInteraction(Inspect("far-station", Id(10)), stationWithinRange: false).Kind == FeedbackKind.Rejected,
            "the host rejects inspection outside its authoritative interaction range");

        keyboard.Pause();
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        Require(keyboard.AdvanceFrame(1d / 60d).State == "Paused",
            "FSM_API advances the player session into its paused lifecycle state");
        Require(keyboard.ApplyInteraction(Move("keyboard", 1d, 0d, Id(10))).Kind == FeedbackKind.Rejected,
            "paused sessions reject new movement input");

        keyboard.Resume();
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        Require(keyboard.AdvanceFrame(0d).State == "Active",
            "FSM_API resumes the player session through its active state");

        keyboard.Complete();
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        Require(keyboard.AdvanceFrame(0d).State == "Completed",
            "FSM_API advances the player session into a terminal completed state");
        Require(keyboard.ApplyInteraction(Move("keyboard", 1d, 0d, Id(11))).Kind == FeedbackKind.Rejected,
            "completed sessions reject further input");

        using var replayA = new FirstPersonPlayerSession("replay-a");
        using var replayB = new FirstPersonPlayerSession("replay-b");
        replayA.ApplyInteraction(Move("keyboard", 1d, 0.25d, Id(12)));
        replayB.ApplyInteraction(Move("touch", 1d, 0.25d, Id(13)));
        replayA.ApplyInteraction(Look("pointer", 45d, 5d, Id(14)));
        replayB.ApplyInteraction(Look("controller", 45d, 5d, Id(15)));
        FsmApi.Interaction.Update(FirstPersonPlayerSession.ProcessingGroup);
        var replaySnapshotA = replayA.AdvanceFrame(1d / 30d);
        var replaySnapshotB = replayB.AdvanceFrame(1d / 30d);
        Require(Near(replaySnapshotA.X, replaySnapshotB.X)
            && Near(replaySnapshotA.Z, replaySnapshotB.Z)
            && Near(replaySnapshotA.YawDegrees, replaySnapshotB.YawDegrees)
            && Near(replaySnapshotA.PitchDegrees, replaySnapshotB.PitchDegrees),
            "identical semantic inputs replay to the same player pose regardless of source labels");

        Console.WriteLine("First-person navigation: FSM_API lifecycle, FSM_UserIO semantic input, movement/look separation, source-loss, inspection gate, and replay passed.");
    }

    private static SemanticInteraction Move(string source, double forward, double strafe, Guid correlationId) =>
        CreateJsonInteraction(
            source,
            "move.axes",
            FirstPersonPlayerSession.MoveIntent,
            FirstPersonPlayerSession.MovePayloadSchema,
            new MovementAxes(forward, strafe),
            correlationId);

    private static SemanticInteraction Look(string source, double yaw, double pitch, Guid correlationId) =>
        CreateJsonInteraction(
            source,
            "look.delta",
            FirstPersonPlayerSession.LookIntent,
            FirstPersonPlayerSession.LookPayloadSchema,
            new LookDelta(yaw, pitch),
            correlationId);

    private static SemanticInteraction CreateJsonInteraction<T>(
        string source,
        string expression,
        string intent,
        string schema,
        T payload,
        Guid correlationId)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        return new SemanticInteraction(
            new SemanticIntent(intent),
            new InteractionContext(correlationId, ParticipantId: "test-player"),
            new SemanticObservation(source + ".input", DateTimeOffset.UnixEpoch, source, Confidence: 1d),
            new SemanticExpression(expression, DateTimeOffset.UnixEpoch, source),
            new SemanticPayload("application/json", schema, bytes));
    }

    private static SemanticInteraction Inspect(string stationId, Guid correlationId) =>
        new(
            new SemanticIntent(FirstPersonPlayerSession.InspectIntent),
            new InteractionContext(correlationId, ParticipantId: "test-player"),
            new SemanticObservation("activate", DateTimeOffset.UnixEpoch, "pointer-or-keyboard", Confidence: 1d),
            new SemanticExpression("station.inspect", DateTimeOffset.UnixEpoch, "pointer-or-keyboard"),
            new SemanticPayload("text/plain", FirstPersonPlayerSession.StationPayloadSchema, Encoding.UTF8.GetBytes(stationId)));

    private static Guid Id(int value) =>
        Guid.Parse($"20000000-0000-0000-0000-{value:000000000000}");

    private static bool Near(double left, double right) => Math.Abs(left - right) < 0.000001d;

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"FAIL: first-person navigation: {message}");
    }

    private sealed record MovementAxes(double Forward, double Strafe);
    private sealed record LookDelta(double YawDegrees, double PitchDegrees);
}
