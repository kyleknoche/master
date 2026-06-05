# Architecture Overview

## Host Composition

MyDotNetWorkbench is split into focused projects so the host can evolve without tight coupling:

- **Workbench.Wpf**
  - Owns visual layout, interaction flow, and host shell state presentation.
- **Workbench.Navigation**
  - Owns typed navigation declarations and provides route metadata to the host.
- **Workbench.Core**
  - Owns shared contracts and host models used across layers.
- **KyleAI.Core**
  - Owns placeholder AI model types for future Phase 2 integration.

## Phase Boundaries

- **Phase 1 (implemented):** host shell, typed navigation, placeholder module loading, inspector metadata, and event logging.
- **Phase 2 (deferred):** provider abstraction, prompt send/receive, request/response history, and real AI integration.
