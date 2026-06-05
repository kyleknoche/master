# Mouthbreather Studio++ UI Mockup Handoff

This lightweight bundle is for UI mockup work only.

Focus areas:

- `Workbench.Wpf/MainWindow.xaml` contains the current shell and rough Plugin Rack mockup.
- `Workbench.Wpf/MainWindow.xaml.cs` contains click handlers.
- `Workbench.Wpf/MainWindowViewModel.cs` contains mock rack data and UI bindings.
- `Workbench.Wpf/Coven/WpfCovenRackDevice.cs` is the project-owned COVEN Gen 3 rack device model.
- `Workbench.Navigation/Class1.cs` contains the current navigation item definitions.
- `Workbench.Core/Coven/*` contains COVEN Gen 1/2 base models needed to understand the rack device inheritance.

Keep this bundle visual and lightweight. The real DAL, build system, plugin runtime, and generated DLL underbelly stay in the main repo.
