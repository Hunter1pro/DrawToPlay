# Changelog

## 0.6.52 - 2026-12-18
- A side trip a step sends her into is begun once that step is done, before she steps in: a Level task that is an
  `IStateTreeSideTripEntry` answers `SentIn(episode)`, and `HeldBy` counts it begun as it would a cursor — the lift up to
  the roof done, the roof holds the visits after it while she is still on the floor below. `LevelVisits.SentIn`.

## 0.6.51 - 2026-12-18
- A begun side trip holds the visits after it until it is over: `Reached(visit)` is false while a side trip before the
  visit in tree order, at any depth and not one the visit stands inside, has a cursor and is not finished (over, or a
  later visit of its level begun). One never begun holds nothing; finishing one still ends no visit.
  `LevelVisits.SideTripsBefore`, `StateTreeContextHost.HeldBy`.

## 0.6.50 - 2026-12-18
- A derived Bool parameter is written as its number: a context's `bool` field derives `1`/`0`, which is what a Bool binds
  from, beside its text. `StateTreeSchemaRules.DerivedNumber`.

## 0.6.49 - 2026-12-17
- `LevelPresetTests`: an owned setting is drawn by any of the row's sections, not only the first, so a project's own
  section on every row leaves the test intact.

## 0.6.48 - 2026-12-11
- `StateTreeExecutor.Leaves` injects nothing: the copy has no owner and runs nothing, so a leaver wanting a scope at run
  time is asked with no `[InjectHost]` error.
- `StateTreeMissionPath.Before(assumed)`: a question the way does not answer goes to the assumed branch for its route
  key; the way's own answers still win.

## 0.6.47 - 2026-12-11
- `IStateTreeLeaves` / `IStateTreeLeft`: a task or transition condition says what it leaves once its state is passed — a
  fact on a scope's board, or on the tree's own. `SetContextValueTask` and `SetBlackboardTask` say their write;
  `RunSubTreeTask` says what its tree leaves.
- `StateTreeExecutor.Leaves(tree, overrides, left)`: what a run of a tree leaves, nothing run. The tree is prepared as a
  start prepares it (a deep copy, the call's values in their bound fields, keys and rows resolved), and every leaver of
  every state a run may reach, and of every way it may take, is asked. A way the call's parameters decide (a
  `BlackboardCompareCondition` on a parameter) is taken or not as it would be; a value read off the board on entry is
  the sink's `Assumed` answer, and unsaid its reader says nothing.
- `IStateTreeMissionReadout`: a game's read-only lines on a mission node, drawn under its buttons in the Mission
  inspector (`StateTreeMissionActions.Register` / `Readouts`).

## 0.6.46 - 2026-12-04
- A row's parameters drawer (`GraphTaskParametersDrawer`) picks a String parameter its tree binds into a key field
  (`StateTreeKeyField`) as a key — the tree's declared keys, its fact catalog — as the step inspector and the Level
  Manifest's settings already did, instead of a text box. The pick writes the key's name and its id.

## 0.6.45 - 2026-12-02
- `IStateTreeSideTrip`: a Level marked a side trip (a photo she steps into from another visit) is off the story's line.
  `LevelVisits.LevelBefore` / `LevelsAfter` pass it, so it neither holds back the visit after it in the tree nor, once
  finished, makes the visit it was stepped into from rest at its last step. Where it stands in the tree no longer
  matters. `LevelVisits.IsSideTrip` asks a node.

## 0.6.44 - 2026-11-30
- `StateTreeContextHost.episodeResumedAt`: the step a join resumed still going, as she left it, until the run moves on;
  empty on a fresh start. A step waiting on something done just before she left (a portal pressed) tells its resume from
  a fresh start by it.

## 0.6.43 - 2026-11-30
- 0.6.42 narrowed: a visit left from its last step rests only once a Level after it is finished — the story went on past
  that step (the lobby's "out the back door" while the hall's second part runs, before the lobby's next visit). With a
  later Level only begun — she walked out mid-step — the step plays again, as before 0.6.42.

## 0.6.42 - 2026-11-30
- A visit left from its last step, the story running in a Level after it, rests when joined again before the level's
  next visit: that step is done, so no task shows (the lobby's "out the back door" while the hall's second part runs).
  A quit mid-step with nothing after it begun still plays the step again.

## 0.6.41 - 2026-11-30
- `LevelVisits.LevelOfManifest` finds a level by a copy of its manifest: on a device the episode tree in the built-in
  scene and a level's scene served by address each hold their own copy, so the same-asset match never held there. A
  level's scene then knew no level: its visit's manifest went unapplied and the other levels' saved cursors were not put
  back, so a level with a later visit stayed on its first. The same asset is still matched first, then one of the same name.

## 0.6.40 - 2026-11-29
- The 0.6.39 rule only picks the visit: a visit left from its last step gives way to the level's next visit once the
  story has reached it. Joined again before that, or with no later visit, she is back on the step she left, still going,
  as before.

## 0.6.39 - 2026-11-29
- A visit left from its last step is finished once the story runs in a Level after it. A last step that ends by leaving
  (out through a door) is never done on its own board, so its cursor was saved still going: back in that level, its
  exit step ran again instead of the next visit. A visit left before its last step is still resumed where she left it.
  `LevelVisits.LevelsAfter`.

## 0.6.38 - 2026-11-27
- A level's later visit begins only once the story has reached it: the Level node before it in the tree is finished
  (`StateTreeContextHost.Reached`, `LevelVisits.LevelBefore`). Back in the hall before the third floor — a relaunch, or
  walking up from the lobby — the hall rests on its first part over instead of starting its second visit's steps early.
  A game puts every level's saved cursor back before its first level is born, so the rule knows where the story is.

## 0.6.37 - 2026-11-24
- Tests: the folds' reload stand-in clears only the window's own fields; the row guard's test uses rows no project has.

## 0.6.36 - 2026-11-24
- Removing a row asks about its uses as they stand, unsaved edits included: a step given another task and not saved yet
  no longer reads "Still in use" (`StateTreeRowGuard.Uses` scans again; the cache moved only on a file change). Deleting a
  file asks the same way (`StateTreeAssetDeleteGuard`).

## 0.6.35 - 2026-11-24
- The State Tree window keeps its folded rows through a recompile: it reloads them after a domain reload instead of
  showing every row open and saving that open state on the next arrow (`StateTreeEditorWindow.m_FoldsTree` not kept).

## 0.6.34 - 2026-11-20
- A row's placement setting in the Level Manifest (a close look's bag, the object it opens) is found in the manifest the
  window shows, not in the preset's shared tree, which holds none: it no longer reads "✕ not found" when the row is
  there, and its picker offers that manifest's rows (`StateTreeStepParameterInputs`, its `placements`).

## 0.6.32 - 2026-11-18
- A Mesh ghost draws only what its prefab has switched on, as the game does; a row may name one switched-off variant
  to draw all the same (`ILevelRowGhost.VariantOf`, `LevelGhostMeshes.Of(prefab, shown)`) — an object with several
  looks ghosts the one its row picks, not all of them at once.

## 0.6.31 - 2026-11-18
- The Level Manifest's Mesh ghost looks like the thing itself: each part in its own materials, lit by the Scene view,
  with a rim in the kind's colour around it (wider on the selected row) instead of the whole object tinted. A part
  with no material keeps the tinted hologram; a renderer the prefab switches off (an outline hull) is left out.

## 0.6.30 - 2026-11-18
- A row's own ghost: `ILevelRowGhost` (registered with `LevelRowGhosts.Register`) answers what a manifest row looks
  like when its kind's prefab is not the whole answer — a row that picks its model from its kind's definitions table.
  The Level Manifest's Mesh ghost draws that model in the kind's colour; a row nobody answers keeps its kind's prefab,
  and a model that draws nothing falls back to the kind's body before the capsule.
- A visit's dimmed rows from the first visit stand at their own height, as the first visit draws them.

## 0.6.29 - 2026-11-18
- The one-tile-per-kind test filters the palette directly; a search field's change event does not reach an unshown window.

## 0.6.28 - 2026-11-18
- Level Manifest palette: one tile per kind. The preset that speaks for its kind (`forItsKind`) no longer draws a second
  tile under it: the kind's tile places from that preset (its tree, core values, settings and tags), its tooltip is the
  preset's description, and searching the preset's name finds the kind. A kind's other presets (variants, a designer's
  copies) keep their own tiles. A kind with no such preset places bare, as before.

## 0.6.27 - 2026-11-13
- A preset row's settings and core values that a game's section owns (`ILevelRowSection.Owns`) are no longer drawn
  under "Preset: <name>" in the Level Manifest — the section draws them, so each appears once. Before, only the
  Parameters list of a row without a preset left them out.

## 0.6.26 - 2026-11-11
- A placement picked in another level (`GraphTaskParameter.placementInLevelOf` — a portal's Arrival, any preset setting
  or step parameter that names a place in a picked level) offers the rows of that level's visits too, each visit's own
  rows grouped under its name ("Hall_2 ▸ find ▸ hall.find.3"). A visit's copy of a level row (its own start look) is the
  same place and is offered once; a level row a visit hides still stands on the level, so it stays. A picked visit row
  is no longer "missing", its tooltip names the visit and ◎ shows the visit's manifest.
  `GraphTaskParameterPicks.Placements(level)` and `PlacementOf(level, id, out visit)` answer the same.

## 0.6.25 - 2026-11-09
- A game's own "+ New" for a registry's rows: `IStateTreeRowMaker` (registered with `StateTreeRowMakers.Register`).
  Every picker that offers "+ New" in that registry offers the maker's line instead of the name prompt; the maker asks
  what it needs and calls `StateTreeRowRequest.Make`, which makes the row and picks it in one undo step. A step's
  parameter tells it the tree and the state (`StateTreeRowContext`). `StateTreePickMenu.Ask` is the menu item.
- A game's own lines under a step's parameter: `IStateTreeStepParameterSection` (registered with
  `StateTreeStepParameterSections.Register`), told the step, its template, the parameter and the row it names — drawn
  under the picker in Mission mode and under the override row in Dev mode.
- `StateTreeRowCreate.Add(registry, name, group, id)`: a new row with the game's own id; null when the id is taken.

## 0.6.24 - 2026-11-06
- Level Manifest: a game's own section on a selected row (`ILevelRowSection`, registered with
  `LevelRowSections.Register`) — a plain choice in place of the raw arguments it stands for. The arguments it owns
  leave the row's Parameters list, and its warnings join the manifest's.

## 0.6.23 - 2026-11-06
- Level Manifest, on a visit: "Replace in this visit" on a row under "From <level>" — the row is hidden on the visit
  and a copy of it pasted into the visit's manifest at the same pose with a fresh id, in one undo step, the copy
  picked to change there. The level's rows are picked like the visit's own (click, Shift-click a range, Ctrl/Cmd-click
  one more), so Replace and Copy take several at once. A visit with no manifest of its own lists the level's rows it
  stands as, with Replace offered disabled: "Make <visit>'s manifest first" — which the palette now says too, in place
  of "No kinds".
- Scene view "Level Visit" overlay: checks the open scene and its level's pick on each Scene view layout instead of
  trusting the edit-mode scene events, which a scene loaded in Play mode, a scene restored after it and a new scene
  saved under a level's path never raise — it could go on showing the level open before (another level's visit) until
  something else rebuilt it.

## 0.6.22 - 2026-11-06
- Level Manifest: Copy / Paste / Duplicate of rows. Several rows are picked (click, Shift-click a range, Ctrl/Cmd-click
  one more; the Scene view's handles too), then Ctrl/Cmd+C, V, D — the Editor's own commands, in the window or the
  Scene view while no GameObject is selected — or the row's right-click; a level's row shown on a visit copies from its
  right-click. The copy is the rows' data on the system clipboard (`LevelManifestClipboard`), so it survives a scene
  switch. A paste lands in the manifest or visit picked: a fresh id after the palette's numbering
  (`hall.looks.pink-bed` → `hall.looks.pink-bed.1`, another level's key swapped in, never shadowing the level's row
  on a visit), the name following it; kind, preset, entry, attributes, arguments, tags, height, facing and group
  kept; offset a little in its own manifest, the exact pose elsewhere; one undo step; the new rows picked. A
  one-per-level kind the target holds, or a kind its catalog does not know, is refused with an inline note. Duplicate
  pastes the picked rows beside themselves without touching the clipboard.

## 0.6.21 - 2026-11-06
- The State Tree window remembers, per user and per tree asset, which States rows are folded and which row is
  selected — through a domain reload, a reopened window and an Editor restart, in Mission and Dev mode alike. Kept in
  EditorPrefs under the tree's GUID (`StateTreeFolds`), never in the asset. A row never folded opens as before; a row
  selected on purpose (added, opened from elsewhere) opens the rows holding it.

## 0.6.20 - 2026-11-06
- Level visits: several Level nodes of an episode may name the same level. A level joins its first visit not
  finished, in tree order (`StateTreeContextHost.VisitToJoin`, `episodeVisit`, `CursorOfVisit`); where the run stood
  is kept per visit; `CursorOf` / `RestoreCursor` still carry one cursor per level — the latest visit's — so a save
  from before visits loads as the first visit. `LevelVisits.IsOver`: a visit that left, or rests at its end; a visit
  not begun with nothing switched on in it is passed (`LevelVisits.RunsNothing`).
- A visit's manifest: `LevelObjectRegistry.visitOf` and `hidden` — the visit's own rows on top of the level's, less
  the hidden ones (`CollectRows`, `Row`, `OwnerOf`). `IStateTreeLevelVisit` carries it on a Level context.
  `ManifestSpawner.Visit()` builds that set; `StateTreeContextHost.VisitManifest(level, restoring)` answers it.
- Steps under a visit pick from its set; a visit with no manifest is the plain level; a step about a row its visit
  hides is a problem. The Level Manifest picks the visit (beside the level's name, and the Scene view's Level Visit
  overlay): the level's rows dimmed, the hidden crossed out, right-click hides or shows one (undo), the palette adds
  to the visit, "+ New visit" makes its manifest and asks `ILevelSetup.AddVisit` for its Level node.

## 0.6.19 - 2026-11-06
- The switch-off test compares the tree's problems before and after instead of asking for none (its unset walk is one).

## 0.6.18 - 2026-11-06
- A state can be switched off: `StateTreeNodeAsset.disabled` (default off, existing assets unchanged). The executor
  enters it done, runs none of its tasks or children (a move or resume into a child lands on it), skips its own
  transitions and goes on as completed (next sibling; a branch ends its question; Hold does not hold).
- Mission mode: the row ⋮ menu has **Disable** / **Enable** for every kind but the schema's top kinds, with undo; the
  row is greyed with an *off* tag, the inspector says so (and offers Enable), the overview lists them, the status line
  counts them. Dev mode's inspector has a Disabled toggle. `StateTreeSchemaRules.MayDisable`, `SetDisabled`,
  `SwitchedOff` for games' ship checks.

## 0.6.17 - 2026-11-05
- `LevelObjectPresetDef.forItsKind`: a preset that speaks for its kind. A row of that kind naming no preset offers
  its facts and steps to the mission tools — "Use in mission…", a row dropped on the tree, the fact picker and its
  validation (`LevelObjectRegistry.OffersOf`) — and still runs as its own row (`Resolve` is unchanged).

## 0.6.16 - 2026-11-05
- A manifest row's parameter pickers read the catalogs of the row's tree (and its kind's def), not only the manifest's:
  a row-typed value such as a portal's destination lists its catalog's rows and resolves (no "not a row"); a pick
  writes the name and the id, and "+ New" is offered in the one catalog the type names. `GraphTaskParameterPicks`.
- `GraphTaskParameter.placementInLevelOf`: a String parameter that is a placement in the level a sibling level-row
  parameter names (a portal's arrival). Its picker lists that level's placements (the row's own kind first), writes
  the id, follows the sibling, and says to pick the level first when it is empty. The tree's parameter type menu
  offers "placement in the level of"; a preset's setting and Dev mode pick it too.

## 0.6.15 - 2026-11-04
- The one-per-level test names its row's entry through `entry` (0.6.14's tests did not compile).

## 0.6.14 - 2026-11-04
- One per level: `LevelObjectKindDef.onePerLevel`. The Level Manifest's tile for such a kind moves the level's one row
  of it to the drop point (or the view's centre) instead of adding a second — one undo, its entry and tree kept — and
  says so in its tooltip. `ManifestSpawner` builds only the first such row and warns about the rest.
- `LevelObjectKindDef.onWalkableArea` and `LevelWalkable` (the open scene's NavMesh, a metre across): the Level
  Manifest warns above the list about a second row of a one-per-level kind (naming the one Play builds), a row off the
  walkable area, or no NavMesh to check it against. The package now depends on `com.unity.modules.ai`.

## 0.6.13 - 2026-11-04
- A guide can keep its progress per thing worked on: `EditorGuide.scope` (a level, say). The run keeps one state per
  scope in the same per-user file and follows the scope as it changes; a file from before is the unscoped state.
  A scope met for the first time catches up (`GuideRun.CatchUp`): every task that already passes is ✓, the notes
  ahead of a chapter's first unmet task are passed, and the run opens at the first unmet task. Start over clears
  only the scope the run is in.
- `GuideChapter.checklist`: while the chapter is open every task is asked again and reads ✓ or ○ as things stand
  now — a ✓ goes back to ○ when its check stops passing.

## 0.6.11 - 2026-10-31
- Every pick in the searchable dropdown works again: Unity 6000.5 re-numbers an `AdvancedDropdownItem`'s id when it is
  added to its parent, and the dropdown found its items by the ids it had given them — choosing a line did
  nothing (a Film step's video stayed "(none)"). A line now carries its item, command or "+ New" itself.
- The Level Manifest finds a level's tree its scene does not run (made, then the scene closed unsaved):
  "not run by its scene: <tree>" and **+ Run it in the scene**, which wires it and makes nothing new.
  `ILevelSetup.SessionMadeOf` (defaults to `SessionOf`), `LevelLinks.sessionMade`.
- `EditorGuide.words`: a guide puts the run's own names into its texts (the level the designer named) — every
  title, card, tip and check line the Guide window shows.

## 0.6.10 - 2026-10-31
- The Level Manifest shows the open scene's level, always: it is checked against the open scene on every
  redraw, on a new, saved or switched scene and before anything is placed. Before, a level once found was
  kept until a sceneOpened, which a New level (NewScene, then saved under its path) never raises — the
  window went on showing the previous level and a drop wrote into its manifest. No level owns the scene:
  none, and + New level…. `LevelSetups.LevelOfScene`.
- **+ Add to episode** and **+ Create session tree** beside a missing Episode / Session: the first object's
  connect, now, in one undo step. None for a level in no episode.

## 0.6.9 - 2026-10-30
- An interactive guide for designers: a game registers an `EditorGuide` (`EditorGuides.Register`) — chapters of
  step cards, each with a few plain sentences, a "Why" fold, Show me / Do it for me, and a check that turns it ✓
  by itself — and the Guide window plays it (`EditorGuideWindow`). Next opens once a step is ✓; Skip moves on.
  Checks are asked when the Editor reports a change, never per repaint. Progress is per user, in
  `UserSettings/Guides/<id>.json`. `GuideShow` points at the package's windows, a node, an asset, or a control
  (Unity's `Highlighter`, with a fallback).
- The Level Manifest's header and the State Tree toolbar show a "?" that opens the guide while one is registered.
- `LevelLinks.RemoveLevelNode`: a level's node out of its episode, with its zones and steps — the first half of
  removing a level.

## 0.6.8 - 2026-10-30
- New level through the game: `ILevelSetup` (registered with `LevelSetups.Register`) makes a level from a
  name and a place, and connects it to its story. The level catalogue's creator panel, the Level Manifest
  with no level open (**+ New level…**) and a game's mission button show its box; the open scene may be
  saved first, then the new scene opens.
- The Level Manifest shows the level's connections: its Level node in the episode (◎) and its own tree
  (◎ ▶), or that they are missing (`LevelLinks`). The first object placed makes what is missing, once, in
  its undo step (`LevelSetups.ConnectIfMissing`).
- Mission mode's Scene view draws only the open levels' zones and lines (`StateTreeSchemaGizmos.Visible`).

## 0.6.7 - 2026-10-30
- Level object presets: `LevelObjectPresetDef` rows in one `LevelObjectPresetRegistry` per game, listed by
  each manifest (`LevelObjectRegistry.presets`). A preset is a core (kind, tree, arguments, tags, the facts
  its object writes, the steps that fit it) and a few settings; a row names it (`LevelObjectDef.preset`)
  and runs as `LevelObjectRegistry.Resolve(row)` — the core, then its own settings. Rows without a preset
  are unchanged. The palette lists presets under their kinds; a linked row shows its core read-only, its
  settings, and "New preset from this…".
- A new row's name: `level.kind.` fixed, the last part typed; the full name under More.
- Fact pickers (Mission and Dev mode) offer only the facts the target's preset declares, by meaning;
  validation flags another. "Use in mission…" and a row dragged onto the State Tree window add a fitting
  step about the object, filled in (`StateTreeObjectSteps`).

## 0.6.6 - 2026-10-30
- Dev mode: a sub-tree task's parameter rows pick, as Mission mode does — the picker comes from the
  template field the parameter binds into (row with ◎/▶, placement, key, tag, enum), through the shared
  `StateTreeStepParameterInputs`. A derived parameter says where it comes from and stays overridable; a
  declared row type picks its catalog. Only words, a literal, or a parameter bound into nothing are typed.

## 0.6.3 - 2026-10-30
- Level Manifest: a palette of the level's kinds on the side (the prefab's preview or the kind's
  initial on its colour, searchable past a handful). Drag a kind into the Scene view and a row of it
  stands where it lands — on the surface under the pointer, else on the ground plane; drop it on the
  list or click it and it stands at the view's centre. A new row is named and id'd `level.kind.N`,
  filed in the group the level already uses for that kind, selected with its name ready to type, one
  undo. The list groups rows by kind (icon, name, count), sorted by name, each group folding and
  remembering it; a search hides rows in place. `LevelManifestEdits` holds the edits apart from the window.

## 0.6.2 - 2026-10-30
- Dev mode's inspector in Mission mode's look (`StateTreeInspectorLook`, shared by both): a header,
  sections, a card per task and condition (readable name, its category line, quiet fields under
  "More", ⋮ to move or remove — `StateTreeEditorOps.MoveTask` carries bindings and routes), a
  transition as its sentence with a searchable target picker and its condition as a card. The
  tree's parameters, keys, data and users follow under "This tree". Nothing the raw view edited is gone.
- "+ New" in the pickers: a row in the registry a field narrows to or declares (`StateTreeRowCreate`,
  `StateTreePickMenu.Create`), picked and revealed, one undo; a manifest's placement at the Scene
  view's centre; a key declared on the tree. The Dev view's entry ⛃ and a placement's definition entry
  open the searchable picker too.

## 0.6.0 - 2026-10-29
- Episode trees: a context host of kind `Episode` holds a tree above the levels. A level joins it
  once put back (`JoinEpisodeTask`); its `IStateTreeLevel` node runs on the level's board and
  spine, may not leave that node (`StateTreeExecutor.boundaryNodeId`), and keeps where it stood per
  level (`StateTreeEpisodeCursor`: `CursorOf` / `RestoreCursor`, for the game's save) through
  travel. `episode:step` on the level's board names the step running.
- The executor: a group's data (`IStateTreeNodeContext`; `IStateTreeArea` is one) never runs, and
  a state holding only data is entered through its first child — a zone runs its steps in order.
  `StartTree(node, complete)` resumes at a state, without re-running a finished one.
- Schema kinds: `rests` (a level, a branch hold where their run ends) and `routeBy` (a question goes
  to the branch its answer names; `ApplyDerived` writes the routes). `StateTreeDomainKeep.MoveTo`
  carries mission nodes into another tree.
- One picker: every reference field (`[RowName]`, `[KeyName]`, `[ScopeId]`, `[SubTreeState]`,
  `[PlacementId]`, `[WorldTag]`, entry refs, key fields, keys-of, the mission inspector's steps) opens the same
  searchable dropdown — this tree's picks first, the catalogue grouped (keys by prefix), a meaning
  per item (a `[KeyCatalog]` constant's from its summary), narrowed by the field.

## 0.5.10 - 2026-10-06
- A placement can stand at its own height: `LevelObjectDef.overrideHeight` + `height`, along
  the manifest plane's up axis. Off (every existing row) keeps the kind's `body.height`; the
  spawner reads `row.HeightOr(kindHeight)`.
- Level Manifest: handles and ghosts draw at the row's real height (they used to sit on the
  ground plane whatever the kind said); the move handle writes the plan axes to `position` and
  the up axis to `height`, turning the override on only for a vertical drag
  (`LevelObjectRegistry.Place`, `HeightOf`). A raised row draws a ring on the ground under it.
  The selected row shows Height under Position with an Own toggle.
- From main: the def-named tint part is looked up once per name (misses included), the Scopes
  window reads the live tree once per pass, and two graph tools stop walking every window.

## 0.5.9 - 2026-09-25
- `LevelContent.data`: a list of per-level ScriptableObjects the game reads by type through
  `Data<T>()` (first of the type, or null). The runtime never reads it - a level's own data
  (a look, a tuning table) rides the level instead of a path constant in game code.

## 0.5.8 - 2026-09-14
- The wire map counts a `[PlacementId]` string (and each element of a `[PlacementId]`
  list) as a use of the manifest row it names - a set, a door, a mark reached only by
  placement id no longer shows "unused" in the registry inspector.

## 0.5.7 - 2026-09-02
- Auto-update: on load and on regaining focus (right after a pull), the editor asks the
  remote where the pinned ref stands (`git ls-remote`, background, 60s cooldown); a moved
  ref runs the same one-click update. Off-switch: Tools/Draw To Play/Auto-Update on Focus.
  Never during play mode; an unreachable remote does nothing.

## 0.5.6 - 2026-09-02
- Tools/Draw To Play/Update Draw To Play: one click re-fetches the pinned git tag (re-Add
  of the manifest's own URL - the official UPM way; the lock rewrites itself). For the
  designers: no terminal, no lockfile surgery.

## 0.5.5 - 2026-09-02
- Level Manifest: a MISSING kind catalog is cached like a found one - a level whose
  registry does not wire `LevelRegistry.kinds` no longer re-scans the project per row per
  repaint (ghosts fell back to stand-ins AND the scene lagged; now it only says "nothing
  to add" once, and notices when the catalog appears via projectChanged).

## 0.5.4 - 2026-09-02
- Level Manifest window no longer drags the scene down: dragging a handle re-used the
  bound fields instead of rebuilding the whole panel per frame, the scene repaints only
  when a drawn property (position/facing/kind/name) actually changes, the ghost style is
  read from EditorPrefs once instead of per row per repaint, and off-screen ghosts are
  frustum-culled before their meshes are drawn.

## 0.5.3 - 2026-09-02
- A tree SEES the keys of the registries it lists: the picker offers them and the runtime
  resolves wired ids through them - one declaration (on the registry) serves the rows that
  gate on a key and the tree tasks that write it.

## 0.5.2 - 2026-09-02
- Registries declare KEYS the way trees do (`StateTreeRegistryAsset.keys`), and a
  StateTreeKeyField on a registry row resolves its picker from them - the registry's own
  and its dependsOn's (`StateTreeOffers.KeysFor`). No more dead picker on rows that live
  in assets.

## 0.5.1 - 2026-09-02
- The row params are typed, never plain text: fact and gate keys are StateTreeKeyFields,
  the fact value is a picked placement id, the gate value is a number (the board's flag
  domain), the completion request is a declared key plus a row picked through dependsOn.

## 0.5.0 - 2026-09-02
- Row gates (`gateKey/gateValue`): unset = the row is PENDING (current but inert - the
  ledger waits for the answer); equal = it runs; different = it is passed over silently
  (no completion, no announcement). How a choice forks a linear stack.
- `completeRequestKey/Value`: a row's completion writes a declared request on the root
  board - a completion film plays with no film state in any tree.


## 0.4.0 - 2026-09-02
- Fact-completed rows: `ObjectiveDef.factKey/factValue` - a row completes when the scope
  board says so. The flow writes facts; the ledger hears them; no completing task in any
  tree.
- Every completion is ANNOUNCED (`objective.completed`, payload = row name) - a film or a
  flow keys off the serial with `AnnouncementCondition`, once per completion, nothing to
  consume.
- `RunZoneTask` releases only on completion: pre-empted, the ask - and the watching -
  stands, so a film over the zone loses nothing.

## 0.3.2 - 2026-09-01
- `StateTreeContextKind.Character`: a non-player actor's host kind, so `Resolve(Player)` -
  what the objective watchers and the zone orchestrator ask - stays unique when a level
  holds more than one actor.

## 0.3.1 - 2026-09-01
- `CompleteRow(name)` / the `objective-complete` verb with a name also advances a RELEASED
  zone whose cursor is that row - a film state that pre-empted the zone can still say "that
  step is done", and re-asking resumes past it.
- An interrupt whose target resolves to the state already running is skipped instead of
  re-entered every tick - a film state can consume the fact that called it without racing
  its own condition.

## 0.3.0 — 2026-08-31
- `RunZoneTask`: a tree state runs a zone's objective stack — the ordered `ZoneAsset` list
  is the sequence, so a tree carries one state per zone instead of one per objective, and a
  side quest is an ancestor interrupt that releases the ask and resumes the cursor on
  re-entry. While an ask stands the distance orchestrator stands down; no volume needed.
- `objective-complete` action on `ObjectiveService`: a flow completes the current row (named
  as a guard) through a declared request — the step no watcher can see.

## 0.2.0 — 2026-08-31
- Interrupts are heard along the whole active chain: a `checkWhileRunning` transition on
  any ancestor of the current state is evaluated every tick — current state first, then up
  the parents — so "a film pre-empts everything" is one row on the root instead of one per
  leaf. A pre-empted task still exits `Cancelled`, never completed.
- Entry resolution descends through a node whose only transitions are interrupts:
  listening from the chain does not make an organizational node a resident state.

## 0.1.2 — 2026-08-27
- Constructor injection for subsystems: after `(scope, def)`, further constructor parameters
  are resolved from the scope at install. A missing required one fails the install, naming
  the parameter. `[InjectService]` on a service stays for late and cross-scope collaborators.

## 0.1.1 — 2026-08-27
- `ManifestSpawner` holds the level's OWN host the way it holds spawned bodies: a level host
  with `autoStart` off on the spawner's object starts on frame two, after its rows are
  citizens. Consumers no longer need a spawner subclass for a level tree.
- `[PlacementId]`: a manifest row id, picked from the manifests the asset declares — the
  `[WorldTag]` rule for placements. `StateTreeOffers.PlacementsFor` is the offer.

## 0.1.0 — 2026-08-24
First cut as a package, extracted from the PhysicsExamples2D sandbox with its history
(M0–M43). Promoted from the examples: `InputService`, `LevelBootstrap` (press play on a
level and the session comes in behind you), `ManifestSpawner` (rows → bodies, frame-two
tree start; derive for progress/gained), `LevelAuthoring` (placement + subsystems
authoring helpers), `GraphAuthoring` (task-graph authoring by picking). All output
folders now route through `DrawToPlayFolders` (a host project sets `project`,
`projectGenerated`, and registers its task assemblies).
