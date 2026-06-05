# Prompt: Architecture Slice

You are implementing Mouthbreather Studio++ as a vanilla C# / WPF desktop workbench.

Goal: create the real solution structure without adding external frameworks.

Current projects:

- `Workbench.Core`
- `Workbench.Navigation`
- `Workbench.Wpf`
- `KyleAI.Core`
- `KyleAI.OpenAI`

Add or plan these projects:

- `Workbench.Controls`
- `Workbench.Data`
- `Workbench.Build`
- `Workbench.Plugins`

Constraints:

- Use vanilla MVVM.
- Do not add external MVVM frameworks or toolkits.
- No ORM.
- No plugin framework.
- Prefer plain C#, WPF `UserControl` / `CustomControl`, `DependencyProperty`, `INotifyPropertyChanged`, `ICommand`, `ObservableCollection`, and explicit composition.
- Make the implementation verbose, human-like, and readable. Prefer named classes and methods over clever generic helpers.
- Keep edits incremental and build after each slice.

Deliverables:

- Updated solution structure.
- Short architecture note showing ownership boundaries.
- No UI redesign yet.

Important boundaries:

- `Workbench.Core`: COVEN Gen 1/2, artifact graph models, shared contracts.
- `Workbench.Controls`: reusable WPF controls only.
- `Workbench.Data`: custom file-backed DAL.
- `Workbench.Build`: generated C# project writer and DLL builder.
- `Workbench.Plugins`: plugin scan/load/mount runtime.
- `Workbench.Wpf`: composition root and shell.
