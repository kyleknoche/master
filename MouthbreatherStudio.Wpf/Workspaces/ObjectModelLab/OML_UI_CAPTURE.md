# OML UI Capture

This file captures the current Object Model Lab look so future changes do not drift.

## Keep Stable

- Dark industrial shell around a light neutral modeling field.
- Rail ticks, corner brackets, cyan/amber/red status accents, and compact mono labels.
- Right-side annotation plaques for what is live, missing, and next.
- Model-backed nodes, ports, routes, selection, and drag movement.
- Build and relaunch after visual changes.

## Change Safely

- Keep the frame and canvas treatment stable unless explicitly redesigning the shell.
- Prefer edits inside `OmlGridFrameControl` renderer helpers over broad XAML rewrites.
- New node visuals should feel like physical modules: faceplates, rails, bolts, vents, ports, and signal labels.
- Avoid dashboard cards, marketing panels, and generic rounded tiles.

## Next Visual Direction

- Object and plugin nodes should read like small engine/rack modules.
- Plugin devices can be chunkier rack units with amber signal identity.
- Abstract object nodes can be compact ZEUS-style module blocks with cyan identity.
