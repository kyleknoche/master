# Prompt: Custom Controls

Build the custom WPF control library for Mouthbreather Studio++.

Project: `Workbench.Controls`

Visual target:

- rough studio rack
- worn hardware modules
- tape labels
- cigarette/ashtray visual clutter
- Kentucky Deluxe / cheap studio bench flavor
- not clean enterprise dashboard

Controls to create:

- `RackSurface`
- `RackSlotControl`
- `RackDeviceFaceplate`
- `TapeLabel`
- `TracePanel`
- `BuildConsoleControl`

Constraints:

- Vanilla WPF only.
- Use vanilla MVVM bindings where a control needs state from a view model.
- Use `DependencyProperty` for bindable control inputs.
- No third-party control libraries.
- Keep controls reusable and not tied to `MainWindowViewModel`.
- Prefer readable XAML and code-behind support methods over dense clever templates.

First milestone:

Move the current Plugin Rack mockup out of `MainWindow.xaml` and into reusable controls while preserving behavior.

Inputs expected by controls:

- slot number
- display name
- category
- state text
- route key
- upstream trace
- downstream trace
- artifact path
- error text
