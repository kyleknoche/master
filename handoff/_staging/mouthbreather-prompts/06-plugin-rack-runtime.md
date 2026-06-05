# Prompt: Plugin Rack Runtime

Strengthen the plugin rack runtime.

Project: `Workbench.Plugins`

Goal:

Turn DLL scanning into a real mounted rack runtime.

Keep plugin contracts in Core if needed:

- `IMBSPlugin`
- `MBSPluginManifest`

Runtime classes:

- `PluginScanner`
- `PluginAssemblyLoader`
- `PluginRackMounter`
- `PluginDependencyResolver`
- `PluginLoadReport`
- `PluginLoadError`

Mount states:

- Mounted
- Faulted
- MissingDependency
- DuplicateId
- VersionMismatch
- Bypassed

Requirements:

- bad DLLs do not crash the rack
- every DLL scan produces a report
- every mounted plugin has source assembly path
- duplicate plugin ids are faulted
- missing dependencies are visible
- do not implement hot unload yet
- keep loader code explicit and traceable; avoid hiding load behavior behind clever conventions

Deliverables:

- runtime project
- adapter from plugin runtime to COVEN Gen 3 project objects
- build passes
