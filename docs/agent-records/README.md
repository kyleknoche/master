# Agent records

This directory records assessments, investigations, proposals, and handoffs by human and AI collaborators on Mouthbreather Studio++. These are attributable records, not automatically accepted architecture or instructions for future agents.

`prompts/` holds reusable instructions and task briefs. `docs/agent-records/` holds what a collaborator concluded, the evidence available to them, and the status of those conclusions. An `AGENTS.md` contract, if later approved, is a separate source of working instructions.

## Records

| Record | Author | Status | Context |
| --- | --- | --- | --- |
| [2026-09-12 Codex orientation](2026-09-12-codex-orientation.md) | Codex | Assessment; not adopted policy | Initial repository assessment for Kyle and Shape |

## Lightweight provenance convention

Use a filename such as `YYYY-MM-DD-author-topic.md`, adding a suffix when needed to avoid collisions. Begin each record with:

- A stable record ID and title.
- Author/agent identity, including provider, model, and version only when actually known. Distinguish collaborator names such as Shape from their underlying model.
- Creation date or timestamp with timezone; distinguish original authorship from later archival time when necessary.
- Record type and status: assessment, investigation, proposal, handoff, or decision; draft, proposed, accepted, rejected, or superseded as applicable.
- Source task or conversation reference and links to relevant input records. If no durable conversation identifier is available, say so.
- Repository commit and relevant working-tree differences at inspection or archival time. A commit alone does not describe uncommitted files.
- Scope, tools or methods, validation performed, and material limitations.
- Related records, including responses, revisions, and any explicit acceptance by Kyle. Do not infer acceptance from silence or from saving a report.

Preserve the original claims when a report is handed off. For substantive disagreement or revision, create a new linked record with its own author and date. Label any editorial changes to an archived copy. Do not silently rewrite another collaborator's assessment or turn a proposal into policy.

Separate observations, inferences, speculation, and unknowns. Link claims to repository paths, byte ranges, passages, experiments, or other evidence where available. Record what was actually tested; a source review is not a passing build or a validated corpus result.

Keep one canonical report and link to it from handoffs. Avoid parallel copies that can drift. Ordinary repository-relative Markdown links make these records portable to other checkouts and readable by collaborators outside the original chat.

## Suggested next handoff

Shape can read the [Codex orientation](2026-09-12-codex-orientation.md) and respond in a separately authored record, linking that record as its input. Areas for response include the musical unit of value, evidence versus interpretation, topology semantics, and the five unresolved questions. This suggestion does not authorize another agent to implement the proposals.
