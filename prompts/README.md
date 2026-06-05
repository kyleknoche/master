# Mouthbreather Studio++ Prompt Pack

These prompts are for building the real implementation after the garage mockup.

Use them as working prompts for AI-assisted implementation. Each prompt is scoped to one engineering move and assumes vanilla C# / WPF with vanilla MVVM: no external MVVM toolkits, no ORMs, no plugin frameworks.

## Implementation Style

Favor verbose, human-readable implementation over clever compact code. MVVM can get slippery fast, so use explicit view models, named commands, clear property setters, small helper methods, and direct composition. Avoid magic registration, reflection-heavy view binding, hidden conventions, or framework-like abstractions unless the codebase truly needs them.

## Order

1. `01-architecture-slice.md`
2. `02-custom-controls.md`
3. `03-custom-dal.md`
4. `04-coven-artifact-graph.md`
5. `05-quick-build-dll-forge.md`
6. `06-plugin-rack-runtime.md`
7. `07-wpf-shell-integration.md`

## Rule

Keep COVEN Gen 1 and Gen 2 in `Workbench.Core`. Gen 3 belongs to the project that owns/render it, such as `Workbench.Wpf`.

## Nova Structure

A Nova-leaning prompt system now exists in `prompts/nova` with modular folders for foundation, UI system work, engineering slices, and release smoke validation.
