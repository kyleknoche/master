namespace Workbench.Core.Artifacts;

/// <summary>Analyzes an artifact dependency graph for ordering and structural errors.</summary>
public sealed class CovenArtifactTopology
{
	/// <summary>Analyzes duplicates, missing nodes, cycles, orphan artifacts, and build order.</summary>
	/// <param name="graph">Graph to analyze.</param>
	/// <returns>A topology result containing the ordered artifacts and diagnostics.</returns>
	public CovenArtifactTopologyResult Analyze(CovenArtifactGraph graph)
	{
		var artifacts = graph.Artifacts.ToList();
		var dependencies = graph.Dependencies.ToList();
		var duplicateIds = FindDuplicateArtifactIds(artifacts);
		var artifactsById = BuildArtifactLookup(artifacts, duplicateIds);
		var missingNodeDependencies = FindMissingNodeDependencies(dependencies, artifactsById);
		var usableDependencies = dependencies
			.Where(dependency => artifactsById.ContainsKey(dependency.FromArtifactId))
			.Where(dependency => artifactsById.ContainsKey(dependency.ToArtifactId))
			.ToList();

		var sortedArtifacts = SortArtifacts(artifactsById, usableDependencies, out var remainingNodeIds);
		var cycles = FindCycles(remainingNodeIds, usableDependencies);
		var orphanArtifacts = FindOrphanArtifacts(artifactsById, usableDependencies);
		var errors = BuildErrorList(duplicateIds, missingNodeDependencies, cycles);

		return new CovenArtifactTopologyResult(
			errors.Count == 0,
			sortedArtifacts,
			duplicateIds,
			missingNodeDependencies,
			cycles,
			orphanArtifacts,
			errors);
	}

	private static IReadOnlyList<string> FindDuplicateArtifactIds(IReadOnlyList<CovenArtifact> artifacts)
	{
		var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var duplicateIds = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var artifact in artifacts)
		{
			if (!seenIds.Add(artifact.Id))
			{
				duplicateIds.Add(artifact.Id);
			}
		}

		return duplicateIds.ToList();
	}

	private static Dictionary<string, CovenArtifact> BuildArtifactLookup(
		IReadOnlyList<CovenArtifact> artifacts,
		IReadOnlyList<string> duplicateIds)
	{
		var duplicates = new HashSet<string>(duplicateIds, StringComparer.OrdinalIgnoreCase);
		var lookup = new Dictionary<string, CovenArtifact>(StringComparer.OrdinalIgnoreCase);

		foreach (var artifact in artifacts)
		{
			if (duplicates.Contains(artifact.Id) || lookup.ContainsKey(artifact.Id))
			{
				continue;
			}

			lookup.Add(artifact.Id, artifact);
		}

		return lookup;
	}

	private static IReadOnlyList<CovenArtifactDependency> FindMissingNodeDependencies(
		IReadOnlyList<CovenArtifactDependency> dependencies,
		IReadOnlyDictionary<string, CovenArtifact> artifactsById)
	{
		var missing = new List<CovenArtifactDependency>();

		foreach (var dependency in dependencies)
		{
			if (!artifactsById.ContainsKey(dependency.FromArtifactId) || !artifactsById.ContainsKey(dependency.ToArtifactId))
			{
				missing.Add(dependency);
			}
		}

		return missing;
	}

	private static IReadOnlyList<CovenArtifact> SortArtifacts(
		IReadOnlyDictionary<string, CovenArtifact> artifactsById,
		IReadOnlyList<CovenArtifactDependency> dependencies,
		out IReadOnlyList<string> remainingNodeIds)
	{
		var incomingCounts = artifactsById.Keys.ToDictionary(id => id, _ => 0, StringComparer.OrdinalIgnoreCase);
		var outgoing = artifactsById.Keys.ToDictionary(id => id, _ => new List<string>(), StringComparer.OrdinalIgnoreCase);

		foreach (var dependency in dependencies)
		{
			outgoing[dependency.FromArtifactId].Add(dependency.ToArtifactId);
			incomingCounts[dependency.ToArtifactId]++;
		}

		var ready = new Queue<string>(incomingCounts
			.Where(pair => pair.Value == 0)
			.Select(pair => pair.Key)
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase));

		var sorted = new List<CovenArtifact>();

		while (ready.Count > 0)
		{
			var artifactId = ready.Dequeue();
			sorted.Add(artifactsById[artifactId]);

			foreach (var dependentId in outgoing[artifactId].OrderBy(id => id, StringComparer.OrdinalIgnoreCase))
			{
				incomingCounts[dependentId]--;
				if (incomingCounts[dependentId] == 0)
				{
					ready.Enqueue(dependentId);
				}
			}
		}

		remainingNodeIds = incomingCounts
			.Where(pair => pair.Value > 0)
			.Select(pair => pair.Key)
			.OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
			.ToList();

		return sorted;
	}

	private static IReadOnlyList<IReadOnlyList<string>> FindCycles(
		IReadOnlyList<string> remainingNodeIds,
		IReadOnlyList<CovenArtifactDependency> dependencies)
	{
		if (remainingNodeIds.Count == 0)
		{
			return [];
		}

		var remaining = new HashSet<string>(remainingNodeIds, StringComparer.OrdinalIgnoreCase);
		var cycles = new List<IReadOnlyList<string>>();
		var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var stack = new List<string>();
		var stackSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var outgoing = dependencies
			.Where(dependency => remaining.Contains(dependency.FromArtifactId) && remaining.Contains(dependency.ToArtifactId))
			.GroupBy(dependency => dependency.FromArtifactId, StringComparer.OrdinalIgnoreCase)
			.ToDictionary(
				group => group.Key,
				group => group.Select(dependency => dependency.ToArtifactId).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
				StringComparer.OrdinalIgnoreCase);

		foreach (var nodeId in remainingNodeIds)
		{
			VisitForCycles(nodeId, outgoing, visited, stack, stackSet, cycles);
		}

		return cycles;
	}

	private static void VisitForCycles(
		string nodeId,
		IReadOnlyDictionary<string, List<string>> outgoing,
		HashSet<string> visited,
		List<string> stack,
		HashSet<string> stackSet,
		List<IReadOnlyList<string>> cycles)
	{
		if (stackSet.Contains(nodeId))
		{
			var cycleStartIndex = stack.FindIndex(id => string.Equals(id, nodeId, StringComparison.OrdinalIgnoreCase));
			if (cycleStartIndex >= 0)
			{
				cycles.Add(stack.Skip(cycleStartIndex).Append(nodeId).ToList());
			}

			return;
		}

		if (!visited.Add(nodeId))
		{
			return;
		}

		stack.Add(nodeId);
		stackSet.Add(nodeId);

		if (outgoing.TryGetValue(nodeId, out var dependentIds))
		{
			foreach (var dependentId in dependentIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase))
			{
				VisitForCycles(dependentId, outgoing, visited, stack, stackSet, cycles);
			}
		}

		stack.RemoveAt(stack.Count - 1);
		stackSet.Remove(nodeId);
	}

	private static IReadOnlyList<CovenArtifact> FindOrphanArtifacts(
		IReadOnlyDictionary<string, CovenArtifact> artifactsById,
		IReadOnlyList<CovenArtifactDependency> dependencies)
	{
		var connectedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		foreach (var dependency in dependencies)
		{
			connectedIds.Add(dependency.FromArtifactId);
			connectedIds.Add(dependency.ToArtifactId);
		}

		return artifactsById.Values
			.Where(artifact => !connectedIds.Contains(artifact.Id))
			.OrderBy(artifact => artifact.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private static IReadOnlyList<string> BuildErrorList(
		IReadOnlyList<string> duplicateIds,
		IReadOnlyList<CovenArtifactDependency> missingNodeDependencies,
		IReadOnlyList<IReadOnlyList<string>> cycles)
	{
		var errors = new List<string>();

		foreach (var duplicateId in duplicateIds)
		{
			errors.Add($"Duplicate artifact id: {duplicateId}");
		}

		foreach (var dependency in missingNodeDependencies)
		{
			errors.Add($"Dependency references a missing artifact: {dependency.FromArtifactId} -> {dependency.ToArtifactId}");
		}

		foreach (var cycle in cycles)
		{
			errors.Add($"Dependency cycle: {string.Join(" -> ", cycle)}");
		}

		return errors;
	}
}
