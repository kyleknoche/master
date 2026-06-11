# Prompt: Architecture Slice

You are maintaining the Mouthbreather Studio++ non-visual functionality foundation.

Goal: keep the active solution library-only until the new UI layer is intentionally created from scratch.

Current projects:

- `Workbench.Core`
- `KyleAI.Core`
- `KyleAI.OpenAI`
- `Workbench.Data`
- `Workbench.Build`
- `Workbench.Plugins`
- `Workbench.Bounce`

Constraints:

- No ORM.
- No plugin framework.
- Prefer plain C#, explicit classes, and direct composition.
- Make the implementation verbose, human-like, and readable. Prefer named classes and methods over clever generic helpers.
- Keep edits incremental and build after each slice.
- Do not revive the retired WPF shell, controls project, or static navigation shell.

Deliverables:

- Updated solution structure.
- Short architecture note showing ownership boundaries.
- Library-only build verification.

Important boundaries:

- `Workbench.Core`: COVEN Gen 1/2, artifact graph models, shared contracts.
- `Workbench.Data`: custom file-backed DAL.
- `Workbench.Build`: generated C# project writer and DLL builder.
- `Workbench.Plugins`: plugin scan/load/mount runtime.
- `Workbench.Bounce`: audio and Reason project investigation workflows.
- Future UI project: fresh composition root, created later, consuming the libraries above.
