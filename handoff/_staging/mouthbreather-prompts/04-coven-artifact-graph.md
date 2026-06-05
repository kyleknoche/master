# Prompt: COVEN Artifact Graph

Build the artifact graph model for AI-generated quick-build DLLs.

Project: `Workbench.Core`

Folder:

`Workbench.Core/Artifacts`

Models:

- `CovenArtifact`
- `CovenArtifactDependency`
- `CovenArtifactGraph`
- `CovenArtifactBuildStatus`
- `CovenArtifactTopologyResult`
- `CovenArtifactTopology`

Each artifact should track:

- id
- display name
- version
- source prompt path
- generated source folder
- compiled DLL path
- manifest path
- build status
- created timestamp
- updated timestamp

Each dependency should track:

- from artifact id
- to artifact id
- dependency kind

Topology requirements:

- topological sort
- detect missing nodes
- detect duplicate artifact ids
- detect cycles
- report orphan nodes

No external graph library.
Make the topology code readable and inspectable. Prefer obvious loops, named intermediate collections, and clear error records over dense LINQ-only graph logic.

Deliverables:

- graph models
- topology sorter
- comments only where useful
- build passes
