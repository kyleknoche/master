# Spec 001: Studio shell (menu bar, commands, undo/redo, help, tooltips, context menus, splitters, docking)

Status: ready for Claude Code, phase 1. Phase 2 (docking) waits on one decision (below).
Owner: Kyle. Written: 2026-12-05. Builder: Claude Code (single builder). Reviewer: Claude (project thread).
Target: `MouthbreatherStudio.Wpf` (net10.0-windows). Keep the existing Oml* theme brushes and look.

## Before you start (builder)
- `git status` is NOT clean (Directory.Build.props, Workbench.Bounce WIP). Do not commit, revert or touch those files. Ask Kyle to commit or stash first, or work only in the files this spec names.
- Do not touch Silverdale (`C:\Silverdale`). Read-only by standing rule.
- Standing rule: one class set owns all file I/O. The shell does not open files itself; File menu commands call a service (stub it in phase 1).

## The core idea: one command registry
Every action exists ONCE as a command object. Menu items, context menu items, toolbar buttons, keyboard shortcuts, tooltips and help text all come from it. Same single-source-of-truth rule as file I/O, applied to commands.

```
StudioCommand            (Id, Text, Gesture, Tooltip, HelpTopicId, CanExecute, Execute, Category)
StudioCommandRegistry    (Register, Get(id), ForCategory, ForTarget(objectType))
IStudioCommandProvider   (plugins contribute commands: IEnumerable<StudioCommand> GetCommands())
ContextMenuFactory       (builds a ContextMenu for any selected object from registry.ForTarget(type))
HelpService              (F1 -> topic for focused element / command; topics are .md files under Help/)
```
- Tooltip text = command Tooltip + gesture, e.g. "Extract the selected device as a single-device Combinator (Ctrl+E)".
- Disabled commands still show, greyed, with a tooltip saying WHY ("Select a device first").
- Plugins (IMBSPlugin DLLs) may implement IStudioCommandProvider; the shell merges their commands into menus and context menus. Put IStudioCommandProvider in Workbench.Core/Plugins.

## Menu bar (phase 1). Reason items come from the Reason Codec object model.
Reason-backed commands are stubs in phase 1 (show "Not built yet: Reason Codec phase N" in the run log). The menus exist so the codec slots in later.

File
- Open Combinator (.cmb)...            Ctrl+O    -> ReasonCodec.load_cmb
- Open Song for metadata (.reason)...            -> ReasonCodec.read_song_meta
- Open Folder...                       Ctrl+Shift+O
- Recent >
- Save Voice As...                     Ctrl+S    (enabled when a Voice/Device is selected)
- Settings (codec.toml)...                       -> paths, read-only roots, library location
- Exit                                 Alt+F4

Edit
- Undo <action name>                 Ctrl+Z
- Redo <action name>                 Ctrl+Y / Ctrl+Shift+Z
- History... (opens History pane)
- Copy                                 Ctrl+C    (context-aware: row, id, path)
- Copy ID / Copy Path / Copy Settings as JSON
- Find...                              Ctrl+F
- Preferences...

View
- Explorer pane / Inspector pane / Output (Run log) pane / Cable Graph pane (toggles)
- Workspaces > Matchmaker | Catalog | Instrumentation | OML
- Reset Layout

Reason  (from the Codec OM)
- Scan Folder for Combinators...       -> VoiceExtractor / CmbDocument
- Show Devices                          -> CmbDocument.devices
- Show Cable Graph                      -> CableGraph
- Extract Device as Patch               Ctrl+E   -> ReasonCodec.extract_device
- Extract Voice (instrument + arp + inserts)  Ctrl+Shift+E -> ReasonCodec.extract_voice
- Validate Round Trip                    -> RoundTripValidator
- Run Census on Folder...                -> CensusReport
- Build Song Catalog...                  -> CatalogExporter / X15Reader

Library
- Browse Voices                          -> LibraryStore.find
- Edit Keepers (keepers.toml)...         -> LibraryStore.keepers
- Rebuild Manifest                       -> LibraryStore
- Open Library Folder

Tools
- Plugins... (loaded DLLs + load report from Workbench.Plugins)
- Validate Catalog
- Run Log

Help
- Help Contents                         F1
- Concepts: Patch, Voice, Signature, Song rack
- Keyboard Shortcuts                    (generated from the registry)
- What is safe (read-only folders, backups)
- About Mouthbreather Studio++

## Context menus everywhere (phase 1)
Right-click works on every tree row, grid row, pane header, log entry and empty space. Built by ContextMenuFactory from the selected object's type.

| Target | Items |
|---|---|
| Song (.cmb) | Open, Show Devices, Show Cable Graph, Extract All Keepers, Census This Song, Reveal in Explorer, Copy Path |
| Song (.reason) | Show Metadata, Add to Catalog, Reveal in Explorer, Copy Path |
| Device | Inspect Settings, Extract as Patch, Extract as Voice, Mark as Keeper..., Show Chain, Compare With..., Copy Settings as JSON |
| Cable | Go to Source Device, Go to Destination Device |
| Voice (library) | Open in Reason, Show Sidecar, Rename..., Go to Source Song, Compare With... |
| Module DLL (catalog) | Run, Show Load Report, Disable/Enable, Copy ID |
| Run / Output (catalog) | Open Output, Show Run Log, Copy ID |
| Log entry | Copy Message, Go to Source |
| Pane header | Hide, Reset Layout, (phase 2: Float, Dock Left/Right/Bottom) |
| Empty space | Refresh, Paste (if valid), Help on This Area |

Existing Catalog workspace: replace its RUN / ADD TO OML / COPY ID buttons' handlers with registry commands so the buttons and the context menu share one command.

## Undo / redo (phase 1)
Every change a user makes is an undoable action, recorded in one place. Same pattern as the command registry.

```
IUndoableAction   (Description, Do(), Undo(), CanMergeWith(next) for drags/typing)
UndoStack         (Push/Execute, Undo, Redo, CanUndo, CanRedo, Changed event, Clear on doc close)
CompositeAction   (groups several actions into one undo step, e.g. Seed Demo, Clear)
```
- Scope: one UndoStack per open document/workspace (OML canvas, Catalog, Instrumentation), not one global stack. Edit > Undo acts on the focused workspace.
- Menu text and tooltips name the action: "Undo Add Rack", "Redo Move 'Night Drive / Verse 2'". Disabled tooltip: "Nothing to undo".
- Undoable from day one (OML Lab canvas): Add Object, Add Rack, Seed Demo, Clear, move node, connect/disconnect route, rename, delete. Catalog: rename, add to OML, enable/disable module.
- Dragging a node or typing in a field merges into ONE undo step (CanMergeWith), not one per pixel or keystroke.
- Workspaces mutate their model ONLY through UndoStack.Execute(action). A view-model that changes model state directly is a bug (same spirit as the file I/O rule).
- File writes: undoing a library write restores the previous file from Workbench.Data's backup copy. Source files (songs, Silverdale) are never written, so never need undo.
- Undo history is in-memory only in phase 1 (lost on close). Saving it is a later spec.
- Optional History pane (View menu): list of actions, click one to undo back to it.

## Help and tooltips (phase 1)
- Every interactive control has a tooltip. No exceptions; a unit test walks the visual tree of each workspace and fails on any Button/MenuItem/TreeViewItem template without one.
- F1 opens the help pane at the topic for the focused control/command (HelpTopicId). Fallback: the workspace's topic.
- Help topics are Markdown files in `MouthbreatherStudio.Wpf/Help/` rendered as plain text blocks (no web view). Seed: index, concepts, shortcuts (generated), safety, each workspace.

## Splitters (phase 1, no new dependencies)
Shell layout: Explorer (left) | Workspace (center) | Inspector (right), Output pane (bottom).
- GridSplitter between each; min widths; panes collapsible from View menu and pane-header context menu.
- Layout (sizes, visibility) saved/loaded through Workbench.Data's file store (NOT direct File.* calls in the shell), file `shell-layout.json`.
- The existing 156px workspace rail stays as-is.

## Docking (phase 2, decision pending)
Real docking = drag a pane to dock left/right/bottom, tab panes together, float them. WPF has none built in.
- Option A (recommended): Dirkster.AvalonDock NuGet. Proven, free, VS-style docking; ~1 day to integrate. Only the shell references it.
- Option B: hand-rolled. Splitters + "Dock Left/Right/Bottom" commands, no drag, no floating. No dependency, weeks to match A.
Phase 1 panes must be built as self-contained UserControls (ExplorerPane, InspectorPane, OutputPane, CableGraphPane) so either option can host them unchanged.

## Done when (phase 1)
1. Menu bar shows every menu above; every item has a tooltip with its shortcut; disabled ones say why.
2. Right-click on any row in Catalog shows the right menu for its type; Catalog buttons and context items call the same command.
3. F1 anywhere opens a relevant help topic; Help > Keyboard Shortcuts lists every registered gesture.
4. Three panes + bottom output pane resize with splitters, hide/show from View, and the layout survives restart.
5. No new File.* / Directory.* calls outside Workbench.Data. `dotnet build` clean, tests pass.
6. On the OML Lab canvas: Add Object, Add Rack, Seed Demo, Clear, move, connect each undo and redo with Ctrl+Z / Ctrl+Y; a node drag is one step; Undo/Redo menu text names the action.
7. Reason items exist as stubs that log "Not built yet" (the Reason DLL lands in a later spec).
