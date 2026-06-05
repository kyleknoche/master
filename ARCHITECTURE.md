# Architecture Overview

## Host Composition

Mouthbreather Studio++ is split into focused projects so the WPF shell can compose features without owning every implementation detail.

- **Workbench.Wpf**
  - Owns the application shell, visual layout, window-level events, and explicit object composition.
  - May reference feature projects to compose real screens and runtime services.
- **Workbench.Navigation**
  - Owns typed navigation declarations and route metadata used by the shell.
- **Workbench.Core**
  - Owns shared contracts, COVEN Gen 1/2 models, artifact graph models, and host-neutral domain types.
- **Workbench.Controls**
  - Owns reusable WPF controls only: `UserControl`, `CustomControl`, dependency properties, and visual helper types.
- **Workbench.Data**
  - Owns the custom file-backed data access layer.
  - Uses plain C# and explicit file formats. No ORM.
- **Workbench.Build**
  - Owns generated C# project writing and DLL build orchestration.
- **Workbench.Plugins**
  - Owns plugin scan, load, validation, and mount runtime behavior.
  - Keeps plugin discovery explicit. No plugin framework.
- **KyleAI.Core**
  - Owns provider-neutral AI request and response contracts.
- **KyleAI.OpenAI**
  - Owns OpenAI-specific provider integration.

## Dependency Direction

- `Workbench.Wpf` is the composition root and may reference the other workbench feature projects.
- `Workbench.Navigation`, `Workbench.Data`, `Workbench.Build`, and `Workbench.Plugins` may reference `Workbench.Core`.
- `Workbench.Controls` stays visual and reusable. It should not own domain workflows or persistence.
- `Workbench.Core` stays host-neutral and should not reference WPF, data, build, plugin, or provider projects.

## Current Slice

- Added the project boundaries for controls, data, build, and plugins.
- Kept implementation placeholders minimal so the next prompt slices can fill each boundary deliberately.
- No UI redesign is part of this slice.
