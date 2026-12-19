# Browser Navigation Input Adapter Probe

## Status

The /navigation-probe route is an input/session probe for the host-neutral FirstPersonPlayerSession. It is not a rendered 3D scene or a playable construction loop. The Pages artifact emits a static index fallback at /fabrication-yard/navigation-probe/ so direct navigation and browser refresh resolve the Blazor route instead of depending on client-side navigation history. The Experience layer now has a separate tested FirstPersonPhysicsAdapter, but this Browser route does not call it and does not supply a revisioned obstacle snapshot.

## Implemented boundary

- Browser keyboard WASD/arrow-key observations map to the source-neutral constructorbots.navigation.move semantic intent.
- Touch directional controls map to the same movement intent. Pointer-lock mouse deltas and touch drags on the look surface map independently to constructorbots.navigation.look.
- The browser host constructs FSM_UserIO SemanticInteraction envelopes using the exact payload schemas accepted by FirstPersonPlayerSession.
- The browser animation-frame callback owns cadence: it updates the shared ConstructorBots.Player FSM_API processing group once per frame, then advances the player session.
- Window blur and document visibility loss clear held movement; pointer cancellation and lost pointer capture clear touch look and captured movement controls. Component disposal cancels the scheduled animation frame, removes DOM listeners, releases pointer lock, and destroys the session handle. Failed .NET interop stops the adapter. Pointer-capture failures are non-fatal.
- The page displays the host-owned planar pose as telemetry and explicitly identifies its limitations.

## Explicit non-claims

This probe does not implement a 3D camera or scene, Renderer/Visualize submission, Physics collision or grounding, vertical movement, station inspection, Simulation dispatch, visible ConstructionBot representations, AnyApp, or MyVR. It is not the first-person playable slice described in issue #40.

## Next integration boundary

The next vertical slice must replace telemetry-only presentation with the source-grounded Renderer frame contract, feed actual Simulation-assigned ConstructionBot identity/pose data, and resolve those frames through Visualize's browser submission contract. Physics movement/collision must be connected through a tested adapter before the player pose is treated as physically constrained. Station interaction must call a real Simulation operation only after host-side range and authorization checks.
