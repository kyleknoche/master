using System.Text.Json;

namespace Workbench.Build;

/// <summary>Writes the generated C# project, plugin source, manifest, prompt, and graph files.</summary>
public sealed class GeneratedProjectWriter
{
	/// <summary>Writes all source and traceability files for a build plan.</summary>
	/// <param name="plan">Plan describing output paths and request values.</param>
	/// <param name="cancellationToken">Token used to cancel file operations.</param>
	public async Task WriteAsync(CovenBuildPlan plan, CancellationToken cancellationToken = default)
	{
		var coreProjectPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Workbench.Core", "Workbench.Core.csproj"));
		if (!File.Exists(coreProjectPath))
		{
			coreProjectPath = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "Workbench.Core", "Workbench.Core.csproj"));
		}

		await File.WriteAllTextAsync(plan.DirectoryBuildPropsPath, CreateDirectoryBuildProps(plan), cancellationToken);
		await File.WriteAllTextAsync(plan.ProjectFilePath, CreateProjectFile(coreProjectPath, plan), cancellationToken);
		await File.WriteAllTextAsync(plan.PluginSourceFilePath, CreatePluginSource(plan.Request), cancellationToken);
		await File.WriteAllTextAsync(plan.PromptPath, plan.Request.PromptText, cancellationToken);
		await File.WriteAllTextAsync(plan.ManifestPath, CreateManifestJson(plan.Request), cancellationToken);
		await File.WriteAllTextAsync(plan.GraphPath, CreateGraphJson(plan), cancellationToken);
	}

	private static string CreateProjectFile(string coreProjectPath, CovenBuildPlan plan)
	{
		var coreReference = Path.GetRelativePath(plan.SourceFolder, coreProjectPath);
		return $"""
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <ProjectReference Include="{coreReference}" />
  </ItemGroup>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AssemblyName>{plan.Request.ArtifactId}</AssemblyName>
    <OutputPath>{Path.GetRelativePath(plan.SourceFolder, plan.BinFolder)}</OutputPath>
  </PropertyGroup>
</Project>
""";
	}

	private static string CreateDirectoryBuildProps(CovenBuildPlan plan)
	{
		return $"""
<Project>
  <PropertyGroup>
    <BaseIntermediateOutputPath>{Path.GetRelativePath(plan.SourceFolder, plan.ObjFolder)}\</BaseIntermediateOutputPath>
  </PropertyGroup>
</Project>
""";
	}

	private static string CreatePluginSource(CovenBuildRequest request)
	{
		var className = MakeClassName(request.ArtifactId);
		return $$"""
using Workbench.Core.Plugins;

namespace Generated.CovenPlugins;

/// <summary>Generated plugin implementation for one COVEN artifact request.</summary>
public sealed class {{className}} : IMBSPlugin
{
	public MBSPluginManifest Manifest { get; } = new(
		"{{Escape(request.ArtifactId)}}",
		"{{Escape(request.DisplayName)}}",
		"{{Escape(request.Description)}}",
		"{{Escape(request.Version)}}",
		"{{Escape(request.RouteKey)}}",
		"{{Escape(request.RouteKind)}}",
		"{{Escape(request.Category)}}",
		{{request.RackOrder}});
}
""";
	}

	private static string CreateManifestJson(CovenBuildRequest request)
	{
		return JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
	}

	private static string CreateGraphJson(CovenBuildPlan plan)
	{
		var graph = new
		{
			artifacts = new[]
			{
				new
				{
					id = plan.Request.ArtifactId,
					displayName = plan.Request.DisplayName,
					version = plan.Request.Version,
					manifestPath = plan.ManifestPath,
				},
			},
			dependencies = Array.Empty<object>(),
		};

		return JsonSerializer.Serialize(graph, new JsonSerializerOptions { WriteIndented = true });
	}

	private static string MakeClassName(string artifactId)
	{
		var parts = artifactId.Split(['.', '-', '_', ' '], StringSplitOptions.RemoveEmptyEntries);
		var className = string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
		return string.IsNullOrWhiteSpace(className) ? "GeneratedPlugin" : $"{className}Plugin";
	}

	private static string Escape(string value)
	{
		return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
	}
}
