# Handoff: Silverdale + Mouthbreather Studio++ (MBS)
_Carried over from a Claude session on 2026-10-10. Paste this as the first message in the new Project, or add it to the Project's knowledge._

## Who / what
- Kyle Knoche: GIS software engineer and musician. Mouthbreather (MB) is his solo music project; he wrote, played and recorded everything himself.
- **Silverdale** (`C:\Silverdale`): his raw music archive, a drive pulled from a computer that had been off for about two years. He doesn't remember everything on it.
- **MBS / Mouthbreather Studio++** (`C:\Projects\master`): his .NET library-only codebase for organizing the archive. The old WPF UI is retired; any new UI starts fresh.

## Working rules (from Kyle)
- **Silverdale is read-only.** Don't move, rename or delete anything there without explicit approval.
- **Provenance first.** Gather evidence before building anything, and use real data, never mocks.
- **Filenames are not facts.** Don't present guesses from file names as confident conclusions. Push back, flag uncertainty, and help him organize.
- Short bulleted answers by default; blunt is fine; dark humor welcome.

## Inventory snapshot (read-only scan, 2026-10-10)
| Folder | Files | Size |
|---|---|---|
| `Backup` (older frozen snapshot, about 2020–2024) | 1,440 | 90 GB |
| `Mouth` (live folder, active into late 2024) | 8,496 | 31 GB |
| `Perse` (bounces, documentation, mxsb, site, sound) | 2,251 | 8.7 GB |
| `Users` (OneDrive, kfkno, mouthbreather, rammy…) | 386 | 1.2 MB |
| `Claude outputs` (earlier session artifacts) | 3 | small |

By type:
- **Reason projects:** 660 files, about 56 GB.
- **Audio:**
  - WAV: 858 files, 27 GB
  - M4A: 253 files, 2.4 GB
  - MP3: 69 files, 0.5 GB
- **Zip files:** 68, about 28.5 GB. Contents unknown and possibly duplicates.
- **Website code:** about 7,200 JS files, plus pug/ts. This is the coded website build, not music.
- **Other:** 37 installer .exe files (1.7 GB), 80 PDFs, 43 Reason Combinator patches (.cmb).

`Claude outputs` already holds `lovego.wav`, `mbdsp-conventions.h` and `the-click-at-the-splice.html` from September sessions.

## MBS repo state (`C:\Projects\master`)
- **Projects:** Workbench.Core, Workbench.Data, Workbench.Build, Workbench.Plugins, Workbench.Bounce, KyleAI.Core, KyleAI.OpenAI.
- **Workbench.Bounce** is the archive tool. It already has:
  - `BounceTargetScanner`, `WaveMetadataReader` and `AudioPatternAnalyzer`
  - `ReasonProjectInterrogator`, which pulls string evidence and chunk records out of `.reason` files
  - CSV and index writers, and `BounceCopyManager`
- **Last commits:** "docs: complete repository XML documentation" and "chore: wip snapshot before consolidation".
- **Docs:**
  - `docs/repository-documentation.xml`
  - `docs/agent-records/2026-09-12-codex-orientation.md`
  - `design/dll-object-model.md`
- The **Reason 11.2 manual** is at `C:\Projects\master\Reason_112_Operation_Manual.pdf`. Reason 11.3 is installed at `C:\Program Files\Propellerhead\Reason 11`.

## Bigger picture (Kyle's stated goals)
- First priority: understand the full archive, then reorganize it into a searchable project.
- Silverdale isn't the whole archive:
  - two other laptops, whose drives haven't been pulled yet
  - about 500 BandLab projects, with no API found so far
  - SoundCloud Artist Pro account `kyle-649921702`, with pre-master and master versions
- He floated that matching scattered work across machines and platforms could eventually become a product. He's building it for himself first, and wants it built ambitiously.
- Open threads from earlier sessions:
  - finding a lyric ("I'm not a tree") in the archive
  - an automated pull of his originals from SoundCloud
  - breaking a creative rut with his new audio interface, mic, guitar and Reason

## Decision pending (where we stopped)
Pick today's goal:
1. **Catalog:** a read-only index linking each Reason project to its bounces, with duplicates and eras, delivered as a searchable artifact.
2. **Run Workbench.Bounce:** build it, run it against Silverdale, and review what it gets right and wrong.
3. **Mine for a session:** pull forgotten loops and bounces out as raw material for new music.
4. **Crack the zips:** list the contents of the 68 zips first.

## Access notes
- The new session needs Kyle's computer linked again. Then request folder access to `C:\Silverdale` and `C:\Projects\master`.
- Bash on the device runs under `$HOME/mnt/<folder>`.
- Network egress from the device shell is restricted.
