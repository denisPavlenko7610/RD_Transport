# RD_Transport repository instructions

## Task sequencing

- If the next queued task is blocked by unmet documented dependencies or unavailable human/external input, leave it open and continue with the earliest open task whose documented dependencies are satisfied. Do not waive acceptance criteria or gates; return to blocked tasks when their blockers are cleared.

## Design and language

- Use [docs/GDD.md](docs/GDD.md) as the source of truth for game design, scope, and implementation status. Update the
  relevant design section when a change alters player-facing rules.
- Write repository docs, code identifiers, and test names in English. Put player-facing translations in localization
  data. Reply in the user's language.
- Use concise English Git commit titles only, with no body, trailers, sign-offs, or attribution. Commit when requested.

## Project layout

- Use the Unity editor version in `ProjectSettings/ProjectVersion.txt`. Review dependency compatibility before changing
  it.
- Put new first-party assets in `Assets/_Project` and organize them by purpose: `Scenes`, `Prefabs`, `Art`, `Audio`,
  `ScriptableObjects`, `Settings`, `Localization`, `UI`, `Editor`, `Runtime`, and `Tests`. Create each folder as it
  becomes necessary.
- Organize `Runtime` into `Core`, `Application`, `Gameplay`, `Infrastructure`, `UI`, and `Bootstrap`. Use
  `RDTransport.<Layer>` namespaces and explicit asmdef references as assemblies are introduced.
- `Core` owns Unity-free simulation and rules. `Application` owns use cases, state transitions, and ports. `Gameplay`
  and `UI` adapt inputs and display the simulation. `Infrastructure` implements storage and engine integrations. Wire
  dependencies at `Bootstrap` through explicit composition. Dependencies flow toward `Core` and `Application`; keep
  views and infrastructure independent from each other.
- Put Unity test assemblies under `Tests/EditMode` and `Tests/PlayMode`. Preserve asset GUIDs and track `.meta` files,
  package manifests, lockfiles, and project settings.

## Shared UnityTemplates modules

- Follow Planet_IO's selected-source approach. Run
  `../UnityTemplates/Tools/Link-UnityTemplates.ps1` from the repository root before opening a fresh checkout on Windows.
  The units are listed in `UnityTemplates.txt`; the script links their `Runtime` and `Editor` directories under
  `Assets/UnityTemplates`. Track the folder metadata and keep junction contents ignored. Treat linked files as read-only from this project.
- The initial modules are `RD.Foundation`, `RD.Startup`, `RD.SceneFlow` (and its editor assembly), `RD.Settings`, and
  `RD.Save`. Use them for shared primitives, boot orchestration, scene loading, preferences, and snapshot storage when
  those features are implemented. Keep cargo, routing, the economy, and save schema and migrations in RD_Transport.
- Before implementing an engine-facing utility, consult UnityTemplates' `MODULES.md`, the module README, and the asmdefs
  at the pinned revision. Check transitive references and native Unity package requirements. Bring in only modules with
  an identified use. Keep gameplay integration in the project and reusable fixes in UnityTemplates.
- When updating the pin or module list, update the linker, matching ignore entries, and folder metadata as applicable.
  Close Unity before changing the checkout, verify the local worktree is clean, then detach it at the new pin or
  recreate it via Git. Validate links and compile in the editor version declared by RD_Transport. Keep demos and library
  tests outside the imported source tree.

## Implementation and verification

- Use tabs (width 4), Allman braces, explicit local types, and blank lines between logical blocks in C#. Keep UI event
  handlers thin and bind scene dependencies at startup.
- Keep simulation time explicit. Make simulation updates independent of render frame rate and use stable IDs and
  deterministic tie-breaking. Keep authored catalog assets separate from mutable save data.
- Cover routing, event ordering, cargo conservation, settlement idempotency, and reload behavior in focused EditMode
  tests. Use PlayMode tests for bootstrap, UI, or scene behavior where appropriate. Verify affected assemblies and
  changed scenes and report which checks ran.

## Asset selection

- First search the project for existing assets and use suitable ones. Only if none fits should you download free assets that match the project's needs and visual direction; verify from the authoritative source that the license permits commercial use, and retain required attribution and license records.

## Check UnityTemplates first

- Before writing reusable code (parsing, saves, settings, audio, input, navigation, UI helpers, timers, localization, startup, state machines, stats, wallet, inventory, quests, cameras and so on), look in the sibling `../UnityTemplates` for an existing module or kit. Scan `../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md` (every package in one line with its dependencies), then read the module `README.md`.
- Reuse or adapt a fitting module. Write own code only when nothing fits, and say why in the task report. Never copy or fork module sources into this project.
- Link a module by adding its unit to `UnityTemplates.txt` and running `../UnityTemplates/Tools/Link-UnityTemplates.ps1` with Unity closed.

## Tasks come from Tasks.md

- Always take the next task from `Docs/Tasks.md` first. It is the single task list: keep new tasks there, not in other docs, and mark a task done there only after its acceptance criterion holds.
- When a small, clear fix is quicker to make than to describe as a task (for example, a formatting fix), make it directly instead of adding a task.

## Task reports

- Report task results in the chat reply only. Never create report, summary or status files for a task (for example `*_Report.md`, `*_SUMMARY.md`, `TASK_RESULT.md`).

## Partial types

- Do not use `partial` types. Allow `partial` only when a framework or source generator requires it (for example attributes or Unity/source-generated code); otherwise keep each type in one file.

## No side branches

- Commit directly to `master`. Do not create feature or task branches unless the user asks for one.
- Do not create git worktrees either, unless the user asks for one.
