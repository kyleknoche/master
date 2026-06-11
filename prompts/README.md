# Mouthbreather Studio++ Prompt Pack

These prompts are for preserving and extending the non-visual functionality libraries.

Use them as working prompts for AI-assisted implementation. Each prompt is scoped to one engineering move and assumes plain, explicit C#: no ORMs, no plugin frameworks, and no hidden registration conventions.

## Implementation Style

Favor verbose, human-readable implementation over clever compact code. Avoid magic registration, reflection-heavy binding, hidden conventions, or framework-like abstractions unless the codebase truly needs them.

## Order

1. `01-architecture-slice.md`
2. `02-oml-surface-object-architecture.md`
3. `03-custom-dal.md`
4. `04-coven-artifact-graph.md`
5. `05-quick-build-dll-forge.md`
6. `06-plugin-rack-runtime.md`

## Rule

Keep host-neutral COVEN and object-modeling functionality in `Workbench.Core`. New UI work starts from a clean app layer and should consume these libraries rather than reviving the retired shell.

## Nova Structure

A Nova-leaning prompt system now exists in `prompts/nova` with modular folders for foundation, OML grid design slices, and engineering slices.
