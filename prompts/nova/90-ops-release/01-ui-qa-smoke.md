# UI QA Smoke

## Purpose

Define a repeatable smoke pass for desktop UI updates.

## Inputs

- Latest build output
- Targeted feature areas changed in this pass

## Required Output

- Pass/fail notes by module
- Visual regressions list
- Next-fix shortlist ordered by severity

## Constraints

- Validate desktop window sizes at minimum and default bounds
- Verify key interaction states: hover, selected, disabled, loading
- Confirm readability in dense tables and inspector sections

## Acceptance Criteria

- Smoke notes are actionable and specific
- Regressions include exact file and section references
- Follow-up tasks are scoped to small implementation slices
