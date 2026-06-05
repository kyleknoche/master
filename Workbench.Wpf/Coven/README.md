# WPF COVEN Generation 3

Generation 3 COVEN objects live in the project that renders or owns them.

`WpfCovenRackDevice` is the WPF project's concrete rack device. It inherits the agnostic Generation 2 `CovenHostObject` from `Workbench.Core.Coven` and adapts plugin rack slots into WPF-bindable device objects.
