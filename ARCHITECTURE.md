# Architecture Overview

## Current Composition

Mouthbreather Studio++ combines the active MouthbreatherStudio.Wpf application with shared functionality libraries.

- **Workbench.Core**
  - Owns shared contracts, COVEN Gen 1/2 models, artifact graph models, and host-neutral domain types.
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

- MouthbreatherStudio.Wpf is the UI composition root and currently references Workbench.Core.
- `Workbench.Data`, `Workbench.Build`, and `Workbench.Plugins` may reference `Workbench.Core`.
- `Workbench.Core` stays host-neutral and should not reference WPF, data, build, plugin, or provider projects.

## Current Slice

- The active WPF app provides catalog, music matchmaking, and object model workspaces.
- Kept the functionality libraries for object modeling, artifacts, persistence, build orchestration, plugins, AI contracts, provider integration, and bounce/audio workflows.
- UI work continues in MouthbreatherStudio.Wpf and consumes libraries through explicit composition.
