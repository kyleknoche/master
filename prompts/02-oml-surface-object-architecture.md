# Prompt: OML Surface Object Architecture

You are architecting the Object Model Lab surface for Mouthbreather Studio++.

Purpose:

Create the host-neutral OML surface object model that a future WPF/3D UI will render. This is not a mockup and not a dashboard. It is the core object architecture for a diagram-first modeling workbench: think Visio, a serious object model builder, a rack patch bay, and 3D studio devices with visible input/output cable ports.

Project:

`Workbench.Core`

Folder:

`Workbench.Core/ObjectModelLab`

Core concept:

OML has a first-class `OmlSurface` aggregate. The surface owns a spatial modeling scene made of object nodes, plugin/device nodes, ports, routed cables, selection state, inspection metadata, and authoring sessions. The surface should be renderable as a flat 2D canvas today and as a 2.5D/3D object workspace later.

Visual/product intent:

- Large diagram-first workspace.
- Objects feel like physical modeling devices, not dashboard cards.
- Nodes can have depth, faces, ports, status lamps, and cable routes.
- Input/output ports are explicit attach points.
- Routes are cable-like connections between compatible ports.
- The model must support future WPF, canvas, viewport, or 3D projection without referencing WPF.
- OML should feel like Visio and Enterprise Architect had a technical studio patch-bay child.

Required domain classes:

- `OmlSurface`
- `OmlSurfaceId`
- `OmlSurfaceMetadata`
- `OmlSceneSpace`
- `OmlCameraBookmark`
- `OmlVector2`
- `OmlVector3`
- `OmlSize3`
- `OmlTransform`
- `OmlNode`
- `OmlNodeId`
- `OmlNodeKind`
- `OmlNodeStatus`
- `OmlNodeGeometry`
- `OmlNodeFace`
- `OmlPort`
- `OmlPortId`
- `OmlPortDirection`
- `OmlPortCompatibility`
- `OmlPortAnchor`
- `OmlRoute`
- `OmlRouteId`
- `OmlRouteKind`
- `OmlRouteBend`
- `OmlRouteStatus`
- `OmlCableStyle`
- `OmlSelectionState`
- `OmlInspectionTarget`
- `OmlRouteAuthoringSession`
- `OmlSurfaceCommand`
- `OmlSurfaceCommandResult`
- `OmlDiagnostic`

Behavior requirements:

- Create a new empty OML surface with sensible default metadata and scene space.
- Add object nodes and plugin/device nodes.
- Move nodes using explicit transform methods.
- Add input, output, and bidirectional ports to nodes.
- Anchor ports to node faces such as left, right, top, bottom, front, and back.
- Validate routes before creating them.
- Create routes from output to input ports when compatible.
- Reject invalid routes with diagnostics rather than throwing for normal user mistakes.
- Delete routes without deleting nodes.
- Delete nodes and remove affected routes.
- Maintain single and multi-selection state.
- Begin, update, cancel, and complete a route-authoring session.
- Resolve inspection targets for surface, node, port, and route.
- Keep route and node identifiers stable.
- Provide a sample fixture/factory that creates a small surface with three nodes and two cable routes.

Important modeling details:

- Do not model nodes as UI controls.
- Do not store WPF brushes, colors, dependency properties, mouse events, or canvas coordinates that only make sense in WPF.
- Spatial data is allowed: position, size, depth, rotation, face anchors, port offsets, route bends, and camera bookmarks.
- Use plain C# classes/records/enums.
- Prefer explicit methods over an anemic bag of public setters.
- Keep collections private where useful and expose read-only views.
- Include diagnostics for duplicate ids, missing nodes, missing ports, incompatible ports, self-routes, duplicate routes, and invalid route sessions.
- Make the model easy to serialize later, but do not build persistence in this slice.

Route/cable semantics:

- A route connects one source port to one target port.
- Source must normally be output or bidirectional.
- Target must normally be input or bidirectional.
- Compatibility should be explicit and inspectable.
- A route should know its route kind: object reference, data flow, plugin signal, diagnostic link, or loose draft.
- A route should have status: healthy, warning, error, muted, draft.
- Cable style should be semantic, not renderer-specific: signal color key, thickness key, dashed/solid intent, and emphasis.

Surface command shape:

Create clear command/result classes or methods for:

- `AddNode`
- `MoveNode`
- `ResizeNode`
- `AddPort`
- `BeginRoute`
- `PreviewRoute`
- `CompleteRoute`
- `CancelRoute`
- `DeleteRoute`
- `DeleteNode`
- `Select`
- `ClearSelection`
- `Inspect`

Constraints:

- No WPF references.
- No external diagramming framework.
- No external MVVM toolkit.
- No hidden registration conventions.
- No reflection-heavy magic.
- No UI project in this slice.
- Keep code readable and object-oriented.
- Build must pass after implementation.

Acceptance criteria:

- `dotnet build .\MouthbreatherStudioPlusPlus.slnx` succeeds.
- The OML surface model lives under `Workbench.Core/ObjectModelLab`.
- A future WPF renderer could project the surface without changing the core model.
- The sample fixture proves nodes, ports, routes, selection, inspection, and route authoring can exist without UI.
- Invalid cable/route attempts return useful diagnostics.
- The architecture makes the surface itself feel like a real object in the system, not just a canvas full of ad hoc shapes.
