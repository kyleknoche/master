# Nova Prompt System

This folder is a Nova-leaning prompt structure for Mouthbreather Studio++.

## Goals

- Keep prompts modular and composable.
- Separate product intent from UI language and engineering tasks.
- Preserve the noir-industrial, cyan-accent brand direction.

## Folder Map

1. `00-foundation`
   - Core voice, constraints, and guardrails.
2. `10-product`
   - Product-level user outcomes and acceptance criteria.
3. `20-ui-system`
   - Visual direction, interaction language, and component-level behavior.
4. `30-audio-workflows`
   - Domain prompts for bounce analysis, routing, and rack operations.
5. `40-engineering-slices`
   - Buildable implementation slices for code generation and refactors.
6. `90-ops-release`
   - Validation, rollout, and release readiness prompts.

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
