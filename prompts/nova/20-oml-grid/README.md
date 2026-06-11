# OML Grid Prompt Series

This folder designs the Object Model Lab grid/surface in focused slices.

The goal is to avoid one giant UI prompt. Each prompt should own one visual or interaction layer of the OML canvas so the work can be judged, revised, and implemented deliberately.

## Mockup Rule

UI prompts in this series must produce realistic WPF-grounded mockups and implementation notes. Do not fantasize beyond what can plausibly be built with WPF, XAML styles/templates, panels, drawing primitives, adorners, custom controls, or a deliberately chosen rendering surface. Every visual idea should map to a concrete WPF mechanism.

## Series Order

1. `01-border-and-thematic-touches.md`
   - Outer frame, canvas border, corner hardware, edge rails, measurement ticks, thematic markings, and status accents.
2. `02-grid-lines-and-scale.md`
   - Major/minor grid lines, zoom behavior, snap hints, depth cues, and readability.
3. `03-node-footprints-and-placement.md`
   - Object/device footprints, shadows, depth, drop targets, alignment, and collision hints.
4. `04-port-and-cable-anchors.md`
   - Input/output sockets, cable attachment points, hover affordances, and valid/invalid route feedback.
5. `05-selection-and-inspection-overlays.md`
   - Selection outlines, handles, inline labels, inspect badges, route-authoring overlays, and diagnostics.
6. `06-viewport-tools-and-navigation.md`
   - Pan/zoom controls, minimap, camera bookmarks, coordinate readouts, and focus commands.

## Design Rule

The OML grid is the product surface. It should feel like a technical modeling bench, not a web dashboard and not a decorative background.
