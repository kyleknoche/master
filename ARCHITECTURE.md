# Architecture Overview

## Current Composition

Mouthbreather Studio++ is currently a library-only foundation. The previous WPF shell, WPF controls, and static navigation shell were retired so the new UI can start cleanly.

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

- A future UI app will be the composition root and may reference the other workbench feature projects.
- `Workbench.Data`, `Workbench.Build`, and `Workbench.Plugins` may reference `Workbench.Core`.
- `Workbench.Core` stays host-neutral and should not reference WPF, data, build, plugin, or provider projects.

## Current Slice

- Retired the old UI projects and old shell navigation metadata.
- Kept the functionality libraries for object modeling, artifacts, persistence, build orchestration, plugins, AI contracts, provider integration, and bounce/audio workflows.
- New UI work should start in a fresh app project and consume these libraries through explicit composition.
