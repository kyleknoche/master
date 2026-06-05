# Prompt: WPF Shell Integration

Integrate the real rack/build/data systems into the WPF shell.

Project: `Workbench.Wpf`

Goal:

Replace hardcoded Plugin Rack mock data with real data from:

- `Workbench.Data`
- `Workbench.Plugins`
- `Workbench.Build`
- `Workbench.Core/Artifacts`
- `Workbench.Controls`

Shell responsibilities:

- composition root
- navigation
- module host
- event log
- inspector

Do not let `MainWindow.xaml` become the whole app.

Move large rack UI into `Workbench.Controls`.
Use vanilla MVVM with readable view models and `ICommand` implementations. No external MVVM toolkit.

Plugin Rack must show:

- slot
- device
- category
- mount state
- route
- source DLL
- artifact path
- upstream trace
- downstream trace
- load/build errors

Actions:

- Scan
- Build
- Mount
- Bypass
- Reveal artifact folder

First milestone:

Click `System -> Plugin Rack`, click `Scan`, see real rack scan report persisted to disk.
