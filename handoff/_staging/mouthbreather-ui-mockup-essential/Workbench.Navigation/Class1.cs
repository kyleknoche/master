namespace Workbench.Navigation;

/// <summary>
/// Root object for workbench navigation metadata.
/// </summary>
public sealed class WorkbenchNavigationRoot
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchNavigationRoot"/> class.
	/// </summary>
	/// <param name="groups">Ordered group collection.</param>
	public WorkbenchNavigationRoot(IReadOnlyList<WorkbenchNavigationGroup> groups)
	{
		Groups = groups;
	}

	/// <summary>
	/// Gets ordered navigation groups.
	/// </summary>
	public IReadOnlyList<WorkbenchNavigationGroup> Groups { get; }
}

/// <summary>
/// Group definition for a section in left-side navigation.
/// </summary>
public sealed class WorkbenchNavigationGroup
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchNavigationGroup"/> class.
	/// </summary>
	/// <param name="id">Stable group id.</param>
	/// <param name="displayName">Group display title.</param>
	/// <param name="description">Group description text.</param>
	/// <param name="items">Ordered navigation items in this group.</param>
	public WorkbenchNavigationGroup(
		string id,
		string displayName,
		string description,
		IReadOnlyList<WorkbenchNavigationItem> items)
	{
		Id = id;
		DisplayName = displayName;
		Description = description;
		Items = items;
	}

	/// <summary>
	/// Gets the stable group id.
	/// </summary>
	public string Id { get; }

	/// <summary>
	/// Gets the group display title.
	/// </summary>
	public string DisplayName { get; }

	/// <summary>
	/// Gets short group description text.
	/// </summary>
	public string Description { get; }

	/// <summary>
	/// Gets ordered navigation items in this group.
	/// </summary>
	public IReadOnlyList<WorkbenchNavigationItem> Items { get; }
}

/// <summary>
/// One actionable navigation item representing a host route.
/// </summary>
public sealed class WorkbenchNavigationItem
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchNavigationItem"/> class.
	/// </summary>
	/// <param name="id">Stable item id.</param>
	/// <param name="displayName">Item display title.</param>
	/// <param name="category">Group/category name.</param>
	/// <param name="description">Item description text.</param>
	/// <param name="status">Phase status text.</param>
	/// <param name="route">Target route metadata.</param>
	public WorkbenchNavigationItem(
		string id,
		string displayName,
		string category,
		string description,
		string status,
		WorkbenchRoute route)
	{
		Id = id;
		DisplayName = displayName;
		Category = category;
		Description = description;
		Status = status;
		Route = route;
	}

	/// <summary>
	/// Gets the stable item id.
	/// </summary>
	public string Id { get; }

	/// <summary>
	/// Gets display title shown in navigation.
	/// </summary>
	public string DisplayName { get; }

	/// <summary>
	/// Gets logical category/group name.
	/// </summary>
	public string Category { get; }

	/// <summary>
	/// Gets short item description.
	/// </summary>
	public string Description { get; }

	/// <summary>
	/// Gets phase status such as Placeholder, Future, or Active.
	/// </summary>
	public string Status { get; }

	/// <summary>
	/// Gets route metadata for host selection.
	/// </summary>
	public WorkbenchRoute Route { get; }
}

/// <summary>
/// Route metadata used by the host shell to resolve content.
/// </summary>
public sealed class WorkbenchRoute
{
	/// <summary>
	/// Initializes a new instance of the <see cref="WorkbenchRoute"/> class.
	/// </summary>
	/// <param name="targetKey">Target key for host resolution.</param>
	/// <param name="targetKind">Target kind for host resolution.</param>
	public WorkbenchRoute(string targetKey, string targetKind)
	{
		TargetKey = targetKey;
		TargetKind = targetKind;
	}

	/// <summary>
	/// Gets target key for host resolution.
	/// </summary>
	public string TargetKey { get; }

	/// <summary>
	/// Gets target kind for host resolution.
	/// </summary>
	public string TargetKind { get; }
}

/// <summary>
/// Defines a provider that returns typed workbench navigation metadata.
/// </summary>
public interface IWorkbenchNavigationProvider
{
	/// <summary>
	/// Returns the typed navigation root for the workbench host shell.
	/// </summary>
	/// <returns>Navigation root data.</returns>
	WorkbenchNavigationRoot GetNavigation();
}

/// <summary>
/// Provides hardcoded typed navigation metadata for Phase 1 host shell.
/// </summary>
public sealed class StaticWorkbenchNavigationProvider : IWorkbenchNavigationProvider
{
	/// <summary>
	/// Returns typed navigation data used by the host shell.
	/// </summary>
	/// <returns>Navigation root with ordered groups and items.</returns>
	public WorkbenchNavigationRoot GetNavigation()
	{
		return new WorkbenchNavigationRoot(
			[
				new WorkbenchNavigationGroup(
					"ai-tools",
					"AI Tools",
					"Reserved for prompt and AI model experiments.",
					[
						new WorkbenchNavigationItem(
							"prompt-lab",
							"Prompt Lab",
							"AI Tools",
							"Compose, inspect, and refine prompts in a dedicated lab surface.",
							"Placeholder",
							new WorkbenchRoute("prompt.lab", "Module")),
						new WorkbenchNavigationItem(
							"ai-object-lab",
							"AI Object Lab",
							"AI Tools",
							"Preview future request/response object behavior for Phase 2.",
							"Future",
							new WorkbenchRoute("ai.object.lab", "Module"))
					]),
				new WorkbenchNavigationGroup(
					"file-tools",
					"File Tools",
					"Host area for file system and catalog workflows.",
					[
						new WorkbenchNavigationItem(
							"file-lab",
							"File Lab",
							"File Tools",
							"Try file operations and transformations in an isolated workspace.",
							"Placeholder",
							new WorkbenchRoute("file.lab", "Module")),
						new WorkbenchNavigationItem(
							"catalog-lab",
							"Catalog Lab",
							"File Tools",
							"Inspect catalog indexing and metadata flow for future modules.",
							"Placeholder",
							new WorkbenchRoute("catalog.lab", "Module"))
					]),
				new WorkbenchNavigationGroup(
					"music-tools",
					"Music Tools",
					"Modules related to audio workflow operations.",
					[
						new WorkbenchNavigationItem(
							"bounce-manager",
							"Bounce Manager",
							"Music Tools",
							"Manage export-ready bounce jobs and placeholders.",
							"Future",
							new WorkbenchRoute("music.bounce.manager", "Module"))
					]),
				new WorkbenchNavigationGroup(
					"object-model-labs",
					"Object Model Labs",
					"Experiment with typed object graph behavior.",
					[
						new WorkbenchNavigationItem(
							"navigation-lab",
							"Navigation Lab",
							"Object Model Labs",
							"Validate typed navigation definitions and route outcomes.",
							"Active",
							new WorkbenchRoute("navigation.lab", "Module")),
						new WorkbenchNavigationItem(
							"object-model-lab",
							"Object Model Lab",
							"Object Model Labs",
							"Inspect and evolve class design in a sandbox module.",
							"Placeholder",
							new WorkbenchRoute("object.model.lab", "Module"))
					]),
				new WorkbenchNavigationGroup(
					"system",
					"System",
					"Host diagnostics and internal system surfaces.",
					[
						new WorkbenchNavigationItem(
							"resource-investigator",
							"Resource Investigator",
							"System",
							"Inspect local computer resources such as RAM, pressure, and future CPU or disk probes.",
							"Active",
							new WorkbenchRoute("system.resource.investigator", "Module")),
						new WorkbenchNavigationItem(
							"plugin-rack",
							"Plugin Rack",
							"System",
							"Inspect mounted plugin devices, quick-build DLL traces, and rack slot state.",
							"Mockup",
							new WorkbenchRoute("system.plugin.rack", "Module")),
						new WorkbenchNavigationItem(
							"console-log",
							"Console Log",
							"System",
							"Review host events and route activity.",
							"Active",
							new WorkbenchRoute("system.console.log", "Panel"))
					])
			]);
	}
}
