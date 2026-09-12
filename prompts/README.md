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
7. `07-complete-xml-documentation.md`

## Rule

Keep host-neutral COVEN and object-modeling functionality in `Workbench.Core`. New UI work starts from a clean app layer and should consume these libraries rather than reviving the retired shell.

## Nova Structure

A Nova-leaning prompt system now exists in `prompts/nova` with modular folders for foundation, OML grid design slices, and engineering slices.

## Agent Assessments And Provenance

Agent reports, investigations, and handoffs live in [docs/agent-records](../docs/agent-records/README.md). Keep reusable instructions here and link to attributable reports there. An assessment or proposed contract is not adopted policy merely because it is saved in the repository.
