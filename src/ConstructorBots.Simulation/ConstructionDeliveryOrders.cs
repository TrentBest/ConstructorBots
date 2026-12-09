namespace ConstructorBots.Simulation;

public sealed partial class Simulation
{
    /// <summary>
    /// Creates a delivery order bound to one approved, unfinished construction project.
    /// The receiver is the project's site facility; accepted quantities are reserved
    /// against the remaining material manifest so concurrent orders cannot overbook it.
    /// </summary>
    public ResourceDeliveryOrderSnapshot CreateConstructionDeliveryOrder(
        string orderId,
        string vehicleId,
        string sourceId,
        ConstructionSystem construction,
        string projectId,
        int quantity)
    {
        ArgumentNullException.ThrowIfNull(construction);
        if (!construction.IsBoundTo(this))
            throw new InvalidOperationException("ConstructionSystem belongs to a different Simulation instance.");
        if (string.IsNullOrWhiteSpace(projectId))
            throw new ArgumentException("A construction project ID is required.", nameof(projectId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (!construction.Projects.TryGetValue(projectId, out var project))
            throw new InvalidOperationException($"Unknown construction project {projectId}.");
        if (!project.IsApproved)
            throw new InvalidOperationException($"Construction project {projectId} must be approved before material dispatch.");
        if (project.State == ConstructionProjectState.WorkComplete
            || project.WorkCompleted != 0 || project.MaterialsCommitted)
            throw new InvalidOperationException($"Construction project {projectId} has already committed materials or begun work.");

        if (!_resourceSources.TryGetValue(sourceId, out var source))
            throw new InvalidOperationException($"Unknown resource source {sourceId}.");
        var resource = source.Source.Profile.Resource;
        if (!project.RequiredMaterials.TryGetValue(resource, out var requiredQuantity))
            throw new InvalidOperationException($"Construction project {projectId} does not require {resource}.");

        var site = FacilityById(project.SiteFacilityId);
        var alreadyAtSite = site.Stock[resource];
        var activeInboundQuantity = _resourceDeliveryOrders.Values
            .Where(order => StringComparer.Ordinal.Equals(order.DestinationFacilityId, project.SiteFacilityId)
                && order.Resource == resource
                && order.Status != ResourceDeliveryOrderStatus.Completed
                && (order.ConstructionProjectId is null
                    || StringComparer.Ordinal.Equals(order.ConstructionProjectId, projectId)))
            .Aggregate(0, (total, order) => checked(total + order.PlannedQuantity));
        var uncommittedRequirement = Math.Max(0,
            checked(requiredQuantity - alreadyAtSite - activeInboundQuantity));
        if (quantity > uncommittedRequirement)
            throw new InvalidOperationException(
                $"Construction project {projectId} has room for only {uncommittedRequirement} additional {resource} units after site stock and active inbound orders.");

        _ = CreateResourceDeliveryOrderCore(orderId, vehicleId, sourceId,
            project.SiteFacilityId, quantity, allowProjectBoundInbound: true);
        var accepted = _resourceDeliveryOrders[orderId];
        accepted.ConstructionProjectId = projectId;
        _events.Add($"construction.material.order.bound:{orderId}:{projectId}:{resource}:{quantity}:{project.SiteFacilityId}");
        return accepted.Snapshot();
    }
}
