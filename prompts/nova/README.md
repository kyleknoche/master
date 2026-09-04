# Nova Prompt System

This folder is a Nova-leaning prompt structure for Mouthbreather Studio++.

## Goals

- Keep prompts modular and composable.
- Separate product intent from UI language and engineering tasks.
- Preserve product intent while keeping the current repository focused on non-visual functionality libraries.

## Folder Map

1. `00-foundation`
   - Core voice, constraints, and guardrails.
2. `20-oml-grid`
   - Focused prompt slices for the OML canvas/grid visual surface.
3. `40-engineering-slices`
   - Buildable implementation slices for code generation and refactors.

## Naming

Use numbered files to keep execution order obvious:

- `01-<topic>.md`
- `02-<topic>.md`
- `03-<topic>.md`

## Prompt Contract Template

Every prompt should include:

- Purpose
- Inputs
- Required Output
- Constraints
- Acceptance Criteria
