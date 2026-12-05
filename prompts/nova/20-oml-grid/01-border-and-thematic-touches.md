N# Prompt: OML Grid Border And Thematic Touches

You are designing the first visual slice of the Object Model Lab grid for Mouthbreather Studio++.

Purpose:

Create the border, frame, and thematic treatment around the OML modeling grid. This prompt is only about the grid perimeter and surrounding visual language, not nodes, cables, panels, drawers, menus, or full shell layout.

Product feel:

The OML surface should feel like Visio, a serious object model builder, and a studio patch bay merged into a precise technical bench. The border should make the grid feel like an instrument surface: engineered, inspectable, and ready for object-routing work.

Inputs:

- Existing product direction: noir-industrial studio tool.
- OML surface intent: diagram-first, large interactive modeling canvas.
- Future renderer: WPF first, but the visual language should not depend on WPF-only concepts.
- Canvas interior: light or neutral for readability.
- Surrounding shell: restrained dark technical workspace.

Required output:

Produce a concise implementation-ready design spec and a realistic WPF-grounded mockup plan for the OML grid border and thematic touches.

Include:

- Border anatomy.
- Color tokens.
- Stroke weights.
- Corner treatment.
- Edge rail treatment.
- Coordinate/tick treatment.
- Status accent treatment.
- Hover/focus/active route edge states.
- Error/warning edge states.
- Accessibility/readability rules.
- A WPF implementation plan using concrete XAML/control concepts.
- A simple textual mockup description that could be built directly in WPF.

Border anatomy:

Define these pieces separately:

- `CanvasPlate`: the light neutral modeling surface.
- `GridFrame`: the dark industrial frame around the plate.
- `InnerHairline`: the fine line separating the plate from the frame.
- `OuterRail`: the heavier outside containment edge.
- `CornerBrackets`: small engineered corner markers, not decorative blobs.
- `EdgeTicks`: subtle ruler-like ticks on top and left edges.
- `ZoneLabels`: tiny technical labels for origin, scale, snap, and route mode.
- `StatusLamps`: small cyan/amber/red indicators embedded in the frame.
- `CableDockHints`: subdued edge markings showing where off-surface cable routes may later dock.

Visual constraints:

- Mockups must be realistic and grounded in WPF.
- Every visual element must map to WPF primitives such as `Border`, `Grid`, `Canvas`, `Rectangle`, `Line`, `TextBlock`, `Adorner`, `ControlTemplate`, `DrawingBrush`, `Path`, or a named custom control.
- Do not describe effects that require speculative rendering tech unless the prompt explicitly chooses a rendering surface such as `Canvas`, `DrawingVisual`, or `Viewport3D`.
- Do not make dashboard cards.
- Do not make a marketing hero.
- Do not use glowing orbs, bokeh blobs, or decorative gradients.
- Do not let the border dominate the canvas.
- Do not use negative letter spacing.
- Do not scale font size with viewport width.
- Keep corners technical and squared, with radius no greater than 4px unless the local UI system later says otherwise.
- Keep the canvas interior readable for object modeling.
- Use cyan sparingly for active/focus states.
- Use amber for route/draft/warning intent.
- Use restrained red only for errors or blocked route states.

Suggested color direction:

- Shell/frame base: near-black charcoal, not pure black.
- Canvas plate: warm technical neutral or pale cool gray, not beige-heavy.
- Inner grid border: low-contrast gray.
- Active accent: cyan.
- Warning/route accent: amber.
- Error accent: muted red.
- Disabled/inactive marks: low-contrast graphite.

Interaction states:

- Idle: border is quiet; ticks and labels are visible but secondary.
- Hovering canvas: inner hairline brightens slightly.
- Panning: edge ticks become a little more legible.
- Route authoring: source-side edge receives a thin amber pulse or emphasis marker.
- Dragging near edge: cable dock hints become visible.
- Invalid action: affected edge/corner shows restrained red state without flashing aggressively.
- Focused surface: cyan focus line appears inside the frame, never over the modeling content.

Thematic touches:

Add only details that support the workbench illusion:

- Tiny etched coordinate marks.
- Small status lamps.
- Frame screw/fastener hints only if extremely subtle.
- Thin segmented rail lines.
- Origin marker in the top-left or bottom-left depending on coordinate convention.
- A small scale readout such as `1:1`, `75%`, or `SNAP 16`.
- Optional route mode label such as `ROUTE`, `PATCH`, or `MODEL`.

Avoid:

- Fake grime.
- Excessive glow.
- Busy texture.
- Big labels.
- Decorative panels pretending to be controls.
- Anything that competes with nodes and cables.

WPF implementation note:

When implementation begins, prefer:

- Resource keys for colors, brushes, thicknesses, and typography.
- A dedicated OML grid frame control or view component, not scattered border styling.
- Template parts or named elements that map to the anatomy above.
- Clear visual states for idle, hover, focus, pan, route authoring, drag-near-edge, warning, and error.
- No business logic in the visual border.

Name the likely WPF pieces:

- `OmlGridFrameControl`
- `OmlGridFrameStyle`
- `OmlGridBorderTokens.xaml`
- `CanvasPlate` as a `Border` or custom control background layer.
- `GridFrame` as a containing `Border`/`Grid`.
- `CornerBrackets` as four small `Path` or `Rectangle` groups.
- `EdgeTicks` as lightweight `Line` elements, a `DrawingBrush`, or a custom drawing layer.
- `StatusLamps` as tiny `Ellipse` elements with tokenized brushes.

Acceptance criteria:

- The spec clearly separates the OML border from grid lines, nodes, cables, and shell panels.
- The border makes the canvas feel like an engineered modeling surface.
- The light canvas remains the visual priority for readability.
- The style supports future 2D and 2.5D/3D OML renderers.
- The prompt produces an implementable design, not a vague mood board.
- The mockup is plausible in WPF and names the controls/templates/drawing primitives needed.
- The result does not resemble a generic admin dashboard.
