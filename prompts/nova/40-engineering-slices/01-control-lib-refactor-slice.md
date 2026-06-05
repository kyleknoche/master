# Control Library Refactor Slice

## Purpose

Implement reusable style and control extraction from the shell into Workbench.Controls.

## Inputs

- Existing shell XAML
- Existing Workbench.Controls theme and dictionaries

## Required Output

- New or updated control-library resources
- Shell updates consuming those shared resources
- Build verification summary

## Constraints

- Keep behavior unchanged unless explicitly requested
- Refactor in small safe steps with compile checks
- Avoid moving domain logic into control library

## Acceptance Criteria

- Shared UI styles live in Workbench.Controls
- Workbench.Wpf merges those resources at app level
- Solution builds successfully after refactor
