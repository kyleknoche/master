# COVEN Object Model

COVEN is the host-agnostic object model for Mouthbreather Studio++ surfaces.

## Generation 1

`CovenObject` supplies observable identity, state, metadata, and timestamps.

## Generation 2

`CovenHostObject` adds host-facing tree behavior such as header, region, selection, expansion, visibility, sort order, and children.

## Generation 3

Generation 3 is always project-owned. A host project creates its own concrete device/module objects by inheriting Generation 2.

Example: `Workbench.Wpf/Coven/WpfCovenRackDevice.cs` adapts mounted plugin rack slots into WPF-bindable device objects.
