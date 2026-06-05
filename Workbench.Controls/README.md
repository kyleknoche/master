# Workbench.Controls

Reusable WPF controls for Mouthbreather Studio++ live here.

This project should stay visual and reusable. It can define `UserControl`, `CustomControl`, dependency properties, templates, and small view-only helper types. It should not own shell composition, data persistence, plugin loading, generated build output, or COVEN domain models.

## Current Library Assets

- `Themes/WorkbenchTheme.xaml`
	- Shared palette and shell styles for the studio UI surface.
	- Owns `Brush*` resources and common styles such as `CardBorderStyle`, `FlatHeaderButtonStyle`, `WorkbenchTextBoxStyle`, and `NavigationItemStyle`.
- `Themes/Generic.xaml`
	- Theme entrypoint for controls and reusable dictionaries in this assembly.
