using ConstructorBots.Simulation;

internal static class LayoutReconfigurationAssertions
{
    public static void Run()
    {
        var simulation = new Simulation();
        simulation.Design.Place(new DesignElement("pallet", "logistics.pallet", 1, 2, 2, 2, ["access", "storage"]));
        simulation.Design.Place(new DesignElement("warehouse", "logistics.warehouse", 8, 2, 4, 3, ["road", "freight"]));
        simulation.Design.Place(new DesignElement("factory", "construction.factory", 15, 2, 5, 4, ["materials", "units"]));
        var system = new LayoutReconfigurationSystem(simulation);
        var initialRevision = simulation.Design.Revision;

        var move = system.BeginRelocation("move-pallet", "pallet", 5, 6, workRequired: 5);
        if (move.SourcePlanRevision != initialRevision || move.SourceSnapshot.Ports.SequenceEqual(["access", "storage"]) is false)
            throw new InvalidOperationException("Layout project must capture the exact source plan revision and port contract.");
        if (move.State != LayoutReconfigurationState.Planned || move.WorkCompleted != 0)
            throw new InvalidOperationException("New layout project must begin planned with zero work.");
        if (!simulation.Design.Elements.Single(item => item.Id == "pallet").Equals(
            new DesignElement("pallet", "logistics.pallet", 1, 2, 2, 2, simulation.Design.Elements.Single(item => item.Id == "pallet").Ports)))
            throw new InvalidOperationException("Creating a layout project must not move its source element.");
        if (!simulation.Events.Any(item => item.Contains("materials=none", StringComparison.Ordinal)))
            throw new InvalidOperationException("Layout project event must declare its time-only, no-material contract.");

        Throws<InvalidOperationException>(() => system.BeginRelocation("duplicate-move", "pallet", 9, 9, 1),
            "one active layout project owns an element at a time");
        Throws<InvalidOperationException>(() => system.BeginRelocation("no-op", "warehouse", 8, 2, 1),
            "no-op relocation is rejected");
        system.Advance("move-pallet", 2);
        var unchanged = simulation.Design.Elements.Single(item => item.Id == "pallet");
        if (unchanged.X != 1 || unchanged.Y != 2 || move.WorkCompleted != 2
            || move.State != LayoutReconfigurationState.InProgress || simulation.Design.Revision != initialRevision)
            throw new InvalidOperationException("Partial dismantle/rebuild work must not move the authored layout early.");

        system.Advance("move-pallet", 3);
        var moved = simulation.Design.Elements.Single(item => item.Id == "pallet");
        if (moved.X != 5 || moved.Y != 6 || moved.ArchetypeId != "logistics.pallet"
            || moved.Width != 2 || moved.Height != 2
            || !moved.Ports.SequenceEqual(["access", "storage"])
            || move.State != LayoutReconfigurationState.Complete || move.WorkCompleted != 5
            || simulation.Design.Revision != initialRevision + 1)
            throw new InvalidOperationException("Completed relocation must move only the selected footprint and preserve its identity and ports.");
        Throws<InvalidOperationException>(() => system.Advance("move-pallet", 1),
            "completed layout projects cannot advance again");

        // A second asset can be moved independently; overlaps remain visible design
        // conflicts rather than being silently discarded by a relocation command.
        var moveWarehouse = system.BeginRelocation("move-warehouse", "warehouse", 5, 6, 1);
        system.Advance(moveWarehouse.Id, 1);
        if (!simulation.Design.FindFootprintConflicts().Any(conflict =>
            (conflict.FirstElementId == "pallet" && conflict.SecondElementId == "warehouse")
            || (conflict.FirstElementId == "warehouse" && conflict.SecondElementId == "pallet")))
            throw new InvalidOperationException("A completed move must preserve overlapping layout intent for explicit conflict inspection.");

        var staleSimulation = new Simulation();
        staleSimulation.Design.Place(new DesignElement("yard", "construction.yard", 0, 0, 3, 3, ["road"]));
        var staleSystem = new LayoutReconfigurationSystem(staleSimulation);
        var stale = staleSystem.BeginRelocation("stale-move", "yard", 10, 10, 3);
        staleSimulation.Design.Revise(new DesignElement("yard", "construction.yard", 1, 0, 3, 3, ["road"]));
        Throws<InvalidOperationException>(() => staleSystem.Advance(stale.Id, 1),
            "a move cannot overwrite an intervening edit to its captured source element");
        if (stale.WorkCompleted != 0 || stale.State != LayoutReconfigurationState.Stale)
            throw new InvalidOperationException("A stale relocation attempt must become terminal without consuming work.");
        var retry = staleSystem.BeginRelocation("retry-move", "yard", 12, 10, 2);
        if (retry.State != LayoutReconfigurationState.Planned)
            throw new InvalidOperationException("A stale project must release its element so a corrected move can be planned.");
    }


    public static object CreateProjection()
    {
        var simulation = new Simulation();
        simulation.Design.Place(new DesignElement("yard-pallet", "logistics.pallet", 1, 2, 2, 2, ["access", "storage"]));
        simulation.Design.Place(new DesignElement("yard-warehouse", "logistics.warehouse", 9, 2, 4, 3, ["road", "freight"]));
        simulation.Design.Place(new DesignElement("yard-foundry", "construction.factory", 16, 2, 5, 4, ["materials", "units"]));
        var system = new LayoutReconfigurationSystem(simulation);
        var project = system.BeginRelocation("reconfigure-pallet", "yard-pallet", 5, 6, workRequired: 5);
        var planned = new
        {
            x = project.SourceSnapshot.X,
            y = project.SourceSnapshot.Y,
            workCompleted = project.WorkCompleted,
            workRequired = project.WorkRequired,
            state = project.State.ToString()
        };
        system.Advance(project.Id, 2);
        var partial = new
        {
            x = simulation.Design.Elements.Single(item => item.Id == "yard-pallet").X,
            y = simulation.Design.Elements.Single(item => item.Id == "yard-pallet").Y,
            workCompleted = project.WorkCompleted,
            workRequired = project.WorkRequired,
            state = project.State.ToString()
        };
        system.Advance(project.Id, 3);
        var completed = new
        {
            x = simulation.Design.Elements.Single(item => item.Id == "yard-pallet").X,
            y = simulation.Design.Elements.Single(item => item.Id == "yard-pallet").Y,
            workCompleted = project.WorkCompleted,
            workRequired = project.WorkRequired,
            state = project.State.ToString()
        };
        return new
        {
            schema = "constructorbots.layout-reconfiguration-projection.v1",
            fixture = "deterministic-time-only-layout-move",
            evidenceKind = "deterministic-simulation-fixture",
            scope = "Authored design elements only; operational facilities, factories, roads, and corridor alignments are not relocated.",
            costModel = "Work only; no materials, factory stock, or crew are consumed.",
            projectId = project.Id,
            elementId = project.ElementId,
            archetypeId = project.SourceSnapshot.ArchetypeId,
            footprint = new { width = project.SourceSnapshot.Width, height = project.SourceSnapshot.Height },
            ports = project.SourceSnapshot.Ports,
            target = new { x = project.TargetX, y = project.TargetY },
            stages = new[]
            {
                new { id = "planned", state = planned },
                new { id = "partial-work", state = partial },
                new { id = "completed", state = completed }
            },
            otherElements = simulation.Design.Elements.Where(item => item.Id != project.ElementId)
                .OrderBy(item => item.Id).Select(item => new { id = item.Id, archetypeId = item.ArchetypeId, x = item.X, y = item.Y }),
            events = simulation.Events
        };
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"FAIL: expected {typeof(T).Name}: {message}");
    }
}
