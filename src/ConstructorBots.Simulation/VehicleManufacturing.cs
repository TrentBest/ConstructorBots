using System.Collections.ObjectModel;

namespace ConstructorBots.Simulation;

public enum VehicleManufacturingOrderState { InProgress, Complete }

public sealed record VehicleManufacturingFactory(string Id, string NodeId, Inventory Stock);

public sealed record VehicleManufacturingRecipe(
    string Id,
    VehicleChassisArchitecture Chassis,
    IReadOnlyList<VehicleMountedModule> Modules,
    IReadOnlyDictionary<ResourceKind, int> MaterialCost,
    int WorkRequired,
    int BatteryCapacity,
    VehicleRole Role = VehicleRole.General);

public sealed record VehicleManufacturingOrderSnapshot(
    string Id, string FactoryId, string VehicleId, string RecipeId,
    VehicleManufacturingOrderState State, int WorkCompleted, int WorkRequired,
    IReadOnlyDictionary<ResourceKind, int> CommittedMaterials,
    VehicleArchitectureResultant Architecture);

/// <summary>
/// Material-fed, deterministic vehicle production. Recipe validation is delegated to
/// VehicleArchitecture; factory stock is committed atomically at order creation; work
/// advances through stable operation IDs; and the exact resultant is registered once.
/// This system creates an uncommissioned vehicle, never a production-ready shortcut.
/// </summary>
public sealed class VehicleManufacturingSystem
{
    private sealed class Order
    {
        public required string Id { get; init; }
        public required string FactoryId { get; init; }
        public required string VehicleId { get; init; }
        public required VehicleManufacturingRecipe Recipe { get; init; }
        public required VehicleArchitectureResultant Architecture { get; init; }
        public required IReadOnlyDictionary<ResourceKind, int> Materials { get; init; }
        public int WorkCompleted { get; set; }
        public bool Complete { get; set; }
        public Dictionary<string, (int Work, VehicleManufacturingOrderSnapshot Snapshot)> Advances { get; } = new(StringComparer.Ordinal);
    }

    private readonly Simulation _simulation;
    private readonly SortedDictionary<string, VehicleManufacturingFactory> _factories = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, VehicleManufacturingRecipe> _recipes = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, VehicleArchitectureResultant> _recipeArchitectures = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, Order> _orders = new(StringComparer.Ordinal);

    public VehicleManufacturingSystem(Simulation simulation) =>
        _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));

    public IReadOnlyDictionary<string, VehicleManufacturingFactory> Factories =>
        new ReadOnlyDictionary<string, VehicleManufacturingFactory>(_factories);
    public IReadOnlyDictionary<string, VehicleManufacturingRecipe> Recipes =>
        new ReadOnlyDictionary<string, VehicleManufacturingRecipe>(_recipes);
    public IReadOnlyDictionary<string, VehicleManufacturingOrderSnapshot> Orders =>
        new ReadOnlyDictionary<string, VehicleManufacturingOrderSnapshot>(
            _orders.ToDictionary(pair => pair.Key, pair => Snapshot(pair.Value), StringComparer.Ordinal));

    public void RegisterFactory(VehicleManufacturingFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (string.IsNullOrWhiteSpace(factory.Id) || string.IsNullOrWhiteSpace(factory.NodeId))
            throw new InvalidOperationException("A vehicle factory needs stable identity and node IDs.");
        ArgumentNullException.ThrowIfNull(factory.Stock);
        if (!_simulation.Tracks.ContainsNode(factory.NodeId))
            throw new InvalidOperationException($"Vehicle factory {factory.Id} references unregistered network node {factory.NodeId}.");
        if (!_factories.TryAdd(factory.Id, factory))
            throw new InvalidOperationException($"Vehicle factory {factory.Id} is already registered.");
    }

    public void RegisterRecipe(VehicleManufacturingRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (string.IsNullOrWhiteSpace(recipe.Id) || recipe.WorkRequired <= 0 || recipe.BatteryCapacity <= 0
            || !Enum.IsDefined(recipe.Role))
            throw new ArgumentException("A vehicle recipe needs an ID, positive work, positive battery capacity, and a defined vehicle role.", nameof(recipe));
        ArgumentNullException.ThrowIfNull(recipe.Chassis);
        ArgumentNullException.ThrowIfNull(recipe.Modules);
        ArgumentNullException.ThrowIfNull(recipe.MaterialCost);
        if (recipe.MaterialCost.Count == 0 || recipe.MaterialCost.Any(item => !Enum.IsDefined(item.Key) || item.Value <= 0))
            throw new ArgumentException("A vehicle recipe needs positive finite material quantities.", nameof(recipe));

        var modules = Array.AsReadOnly(recipe.Modules.ToArray());
        var architecture = VehicleArchitecture.Assemble(recipe.Chassis, modules);
        var normalized = recipe with
        {
            Modules = modules,
            MaterialCost = new ReadOnlyDictionary<ResourceKind, int>(
                new SortedDictionary<ResourceKind, int>(recipe.MaterialCost.ToDictionary(item => item.Key, item => item.Value)))
        };
        if (!_recipes.TryAdd(normalized.Id, normalized))
            throw new InvalidOperationException($"Vehicle recipe {normalized.Id} is already registered.");
        _recipeArchitectures.Add(normalized.Id, architecture);
    }

    /// <summary>Preflights identity, recipe, factory and every material before committing stock.</summary>
    public VehicleManufacturingOrderSnapshot CreateOrder(
        string orderId, string factoryId, string vehicleId, string recipeId)
    {
        if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(vehicleId))
            throw new ArgumentException("Stable order and vehicle IDs are required.");
        if (!_factories.TryGetValue(factoryId, out var factory))
            throw new InvalidOperationException($"Unknown vehicle factory {factoryId}.");
        if (!_recipes.TryGetValue(recipeId, out var recipe))
            throw new InvalidOperationException($"Unknown vehicle recipe {recipeId}.");
        if (_orders.ContainsKey(orderId))
            throw new InvalidOperationException($"Vehicle manufacturing order {orderId} already exists.");
        if (_simulation.Vehicles.ContainsKey(vehicleId)
            || _orders.Values.Any(order => StringComparer.Ordinal.Equals(order.VehicleId, vehicleId)))
            throw new InvalidOperationException($"Vehicle identity {vehicleId} is already reserved or registered.");

        // Use the exact immutable resultant validated when this recipe was registered.
        var architecture = _recipeArchitectures[recipeId];
        var domain = VehicleArchitectureFingerprint.DomainOf(architecture);
        var hasDomainNode = domain switch
        {
            VehicleDomain.Ground => _simulation.Tracks.ContainsNode(factory.NodeId),
            VehicleDomain.Air => _simulation.AirRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, factory.NodeId)),
            VehicleDomain.Water => _simulation.WaterRoutes.Waypoints.Any(item => StringComparer.Ordinal.Equals(item.Id, factory.NodeId)),
            _ => false
        };
        if (!hasDomainNode)
            throw new InvalidOperationException($"Factory {factory.Id} at {factory.NodeId} is not connected to the {domain} manufacturing domain.");

        foreach (var (resource, quantity) in recipe.MaterialCost)
            factory.Stock.EnsureCanRemove(resource, quantity);

        // No rejecting operation follows the first inventory mutation.
        foreach (var (resource, quantity) in recipe.MaterialCost)
            factory.Stock.Remove(resource, quantity);

        var order = new Order
        {
            Id = orderId, FactoryId = factoryId, VehicleId = vehicleId,
            Recipe = recipe, Architecture = architecture,
            Materials = new ReadOnlyDictionary<ResourceKind, int>(
                new SortedDictionary<ResourceKind, int>(recipe.MaterialCost.ToDictionary(item => item.Key, item => item.Value)))
        };
        _orders.Add(orderId, order);
        _simulation.RecordConstructionEvent($"vehicle.manufacturing.started:{orderId}:{factoryId}:{vehicleId}:{recipeId}:materials-committed");
        return Snapshot(order);
    }

    /// <summary>Applies one deterministic work operation; an identical retry is a no-op.</summary>
    public VehicleManufacturingOrderSnapshot Advance(string orderId, string operationId, int workUnits = 1)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("A stable manufacturing operation ID is required.", nameof(operationId));
        if (workUnits <= 0) throw new ArgumentOutOfRangeException(nameof(workUnits));
        if (!_orders.TryGetValue(orderId, out var order))
            throw new InvalidOperationException($"Unknown vehicle manufacturing order {orderId}.");
        if (order.Advances.TryGetValue(operationId, out var prior))
        {
            if (prior.Work != workUnits)
                throw new InvalidOperationException($"Manufacturing operation {operationId} was replayed with different work.");
            return prior.Snapshot;
        }
        if (order.Complete)
            throw new InvalidOperationException($"Vehicle manufacturing order {orderId} is already complete.");

        var remainingWork = order.Recipe.WorkRequired - order.WorkCompleted;
        var grantedWork = Math.Min(workUnits, remainingWork);
        var nextWork = checked(order.WorkCompleted + grantedWork);
        var completes = nextWork == order.Recipe.WorkRequired;
        Vehicle? output = null;
        if (completes)
        {
            var factory = _factories[order.FactoryId];
            output = new Vehicle(order.VehicleId, order.Recipe.Role, factory.NodeId,
                order.Recipe.BatteryCapacity, Math.Max(1, order.Architecture.PayloadCapacity),
                DeriveTools(order.Architecture));
        }

        order.WorkCompleted = nextWork;
        if (output is not null)
        {
            switch (VehicleArchitectureFingerprint.DomainOf(order.Architecture))
            {
                case VehicleDomain.Ground:
                    _simulation.RegisterManufacturedVehicle(output);
                    break;
                case VehicleDomain.Air:
                    _simulation.RegisterManufacturedAirVehicle(output);
                    break;
                case VehicleDomain.Water:
                    _simulation.RegisterManufacturedWaterVehicle(output);
                    break;
                default:
                    throw new InvalidOperationException("The manufactured architecture has no supported operational domain.");
            }
            order.Complete = true;
            _simulation.RecordConstructionEvent($"vehicle.manufacturing.completed:{order.Id}:{output.Id}:{order.Recipe.Id}:commissioning-required");
        }
        else
        {
            _simulation.RecordConstructionEvent($"vehicle.manufacturing.work:{order.Id}:{operationId}:{workUnits}:{nextWork}/{order.Recipe.WorkRequired}");
        }

        var snapshot = Snapshot(order);
        order.Advances.Add(operationId, (workUnits, snapshot));
        return snapshot;
    }

    private static VehicleTool DeriveTools(VehicleArchitectureResultant architecture)
    {
        var tools = VehicleTool.None;
        if (architecture.Transactors.Contains(VehicleTransactorKind.Drill))
            tools |= VehicleTool.MiningDrill;
        if (architecture.Transactors.Contains(VehicleTransactorKind.CargoManipulator))
            tools |= VehicleTool.CargoHandling;
        if (architecture.Transactors.Contains(VehicleTransactorKind.MechanicalHand))
            tools |= VehicleTool.HandCollection;
        return tools;
    }

    private static VehicleManufacturingOrderSnapshot Snapshot(Order order) => new(
        order.Id, order.FactoryId, order.VehicleId, order.Recipe.Id,
        order.Complete ? VehicleManufacturingOrderState.Complete : VehicleManufacturingOrderState.InProgress,
        order.WorkCompleted, order.Recipe.WorkRequired, order.Materials, order.Architecture);
}
