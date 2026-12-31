# Tasks — RD_Transport

<!-- stage-order: stage 0 = T32–T35 → phase 1 = T02–T06, T27–T30, T50–T83 → phase 2 = T07–T11, T84–T110 → phase 3 = T12–T15, T111–T124 → phase 4 = T16–T20, T125–T145 → phase 5 = T21–T23, T146–T171 → phase 6 = T24–T26, T172–T234 → release = T31, T235–T257 -->

Single task list for RD_Transport. This file owns task order, dependencies, statuses, and acceptance criteria; game
design, scope, and implementation status live in [GDD.md](GDD.md). Take the first open task in the [queue](#queue)
whose dependencies are satisfied. Mark a task done only when its acceptance criterion holds under checks that were
actually run.

## Navigation and sources

- [GDD](GDD.md) — product and game rules, current build state (section 2), art direction (section 9), interface and
  languages (section 10), simulation and saves (section 11), phase exit conditions (section 12).
- [AGENTS.md](../AGENTS.md) — repository rules: layout, assemblies, UnityTemplates linking, verification, commit policy.
- [CODE_MAP](../CODE_MAP.md) — code and asset index.
- [UnityTemplates catalog](../../UnityTemplates/Assets/UnityTemplates/Documentation/ModulesCatalog.md) — check before
  writing reusable code; `UnityTemplates.txt` lists the linked units. Linked modules are read-only from this project.
- [Strings.csv](../Assets/_Project/Localization/Strings.csv) — interface text, one column per locale (13 languages).
- Prototype: scene `Assets/_Project/Scenes/Dispatch.unity`, simulation under `Assets/_Project/Runtime`, tests under
  `Assets/_Project/Tests`. Save format 6 (reads 1–5) is implemented in `Infrastructure/CompanySave.cs`.

Statuses, dependencies, and acceptance are maintained only here. The GDD sets design and limits; when they disagree,
record the decision in the GDD, never resolve the conflict by silently changing data or code.

## Execution rules

- First check `AGENTS.md`, Git status, the current code, GDD section 2, and the actual tests. One task per pass; do not
  implement later phases in advance.
- Take the first open, unblocked task in the queue. A label never overrides the phase order or dependencies. If the
  next task is blocked by unmet dependencies or unavailable human/external input, leave it open and continue with the
  earliest open task whose dependencies are satisfied; return to blocked tasks when their blockers clear.
- Mark DONE only from repository evidence and checks that actually ran. An unknown status is NOT VERIFIED, not DONE.
  Record BLOCKED/DEFERRED separately with the blocker named. Do not waive acceptance criteria or gates.
- Check UnityTemplates before writing reusable code (AGENTS.md). Reuse or adapt a fitting module; never copy or fork
  module sources into this project. Link new units through `UnityTemplates.txt` with Unity closed.
- Update the GDD when a change alters player-facing rules. Keep authored catalog assets separate from mutable save
  data, and keep simulation results independent of frame rate and offline catch-up.
- Report task results in the chat reply only; never create report, summary, or status files (AGENTS.md).
- Commit directly to `master` only when the user asks. Do not change the Unity version, packages, or save schema
  beyond the task's scope without confirmation.
- When acceptance needs a physical phone, native speakers, or playtesters, the agent does everything it can locally,
  leaves the task open, and writes "Remaining: …". Never present an editor check as a device run or as human feedback.
- When Unity cannot run, leave the task open and name exactly which check did not run.

## Who takes which task

Every open task carries a label after its checkbox. Search for `` - [ ] `Junie Lite / Luna` `` to list one level.

| Label | For | Fits |
|---|---|---|
| `Junie Lite / Luna` | JetBrains Junie, the free Lite model | A complete card: named files, exact steps, what not to touch, and a console check. No decisions, no Unity Editor work, up to 5 files |
| `Sonnet / Sol` | Medium model | A feature on an existing pattern across several files, with tests; content with clear criteria |
| `Opus / Astra` | Strong model | Architecture, saves and migrations, simulation and economy, balance, large refactoring, visual design, gates |
| `Owner` | Person | Only what no agent may do: money, accounts and secrets, the final publish button, inviting live testers and native reviewers |

A label names the Claude or Junie model first and its GPT counterpart second; either may take the task. The
counterparts follow the Codex model list of 23 December 2026: Astra is the strongest, Sol is the main coding model,
Luna is for easier tasks. GPT Terra (pictures and computer use) suits `Sonnet / Sol` tasks that mostly check screens.

- Take the first open, unblocked task with your label. Junie Lite takes only `Junie Lite / Luna`. Sonnet takes
  `Sonnet / Sol`, then `Junie Lite / Luna`. Opus takes `Opus / Astra` and anything that got stuck.
- Junie Lite follows the card literally. A card without files, steps, or a check is not for it and gets `Sonnet / Sol`.
- When acceptance needs Unity and it cannot run, Junie Lite leaves `[ ]`, sets the label to `Sonnet / Sol`, and adds
  "Edit done, remaining: …".
- Sonnet and Opus split ready cards for Junie Lite out of their own tasks: one card is one mechanical edit.
- Opus decides product, design, code, and document questions and records it as "Decision:". Do not wait for the owner.
- After two failed checks, or when a decision or an unnamed file is needed, a weaker model stops, reverts its own
  edits, raises the label by one level, and records why in the task.
- A new task gets its label at once; when unsure, use the stronger one. Split mixed tasks: the decision is
  `Opus / Astra`, the repetitive part is `Junie Lite / Luna`.

| Label | Tasks |
|---|---|
| `Junie Lite / Luna` | None |
| `Sonnet / Sol` | T02, T06, T10, T11, T12, T15, T17, T19, T24, T25, T26, T27, T29, T30, T37–T38, T41, T44–T56, T58, T68–T74, T76–T83, T86, T88–T104, T106–T107, T109–T116, T118–T128, T130–T133, T135–T144, T147–T148, T150, T152–T165, T169–T170, T173–T186, T190–T191, T194–T207, T211–T212, T215–T228, T232–T233, T235–T246, T248–T250, T252–T255 |
| `Opus / Astra` | T13, T14, T18, T20, T21, T22, T23, T36, T75, T84, T105, T108, T117, T134, T145–T146, T149, T151, T166–T168, T171–T172, T187–T189, T192–T193, T208–T210, T213–T214, T229–T231, T234, T247, T251 |
| `Owner` | T31, T256, T257 |

<a id="queue"></a>

## Queue

Take the first open task from the top. Audit follow-up tasks from T32 are taken between phases when the current phase
is blocked.

0. **Baseline:** T32 → T33 → T34 → T35, then the audit cards T36–T49 as their dependencies allow.
1. **Phone foundation:** T02 → T03 → T04 → T27 → T28 → T05 → T06 → T29 → T30, with parts T50–T83.
2. **Goods and loading:** T07 → T08 → T09 → T10 → T11, with parts T84–T110.
3. **Living world:** T12 → T13 → T14 → T15, with parts T111–T124.
4. **Fleet and towns:** T16 → T17 → T18 → T19 → T20, with parts T125–T145.
5. **Territories:** T21 → T22 → T23, with parts T146–T171.
6. **More territories:** T24 → T25 → T26, with parts T172–T234.
7. **Release:** T31, with parts T235–T257.

## Stage 0: Baseline

- [x] **T32 — Audit and test baseline.** Run the full EditMode and PlayMode suites under
  `Assets/_Project/Tests`, record passed/failed/skipped counts and Console warnings, verify a format-4 save round-trip
  with active trips, and list the gaps between GDD section 2 and the code.
  - Depends on: nothing.
  - Accept: every suite actually ran and its results are quoted in the reply; each finding becomes a new labeled task
    in this file or is explicitly closed as no-action; no status is guessed.
- [x] **T33 — Fill CODE_MAP.md.** File: `CODE_MAP.md` (currently a three-line stub). Read every
  `.cs` file under `Assets/_Project/Runtime` and `Assets/_Project/Tests`. Rewrite `CODE_MAP.md`: one section per
  assembly (`Core`, `Application`, `Infrastructure`, `UI`, `Bootstrap`, EditMode tests, PlayMode tests) with one line
  per type and its purpose, then the scenes under `Assets/_Project/Scenes`, UI assets (`UI/Dispatch.uss`, fonts), art
  sets with their licenses, and `Localization/Strings.csv`. Do not change any code file.
  - Depends on: nothing.
  - Accept: every `.cs` file under `Assets/_Project` appears exactly once; `git status` shows only `CODE_MAP.md`
    changed.
- [x] **T34 — Remove `partial` from the dispatch session.** `DispatchSession` is one partial type across
  `DispatchSession.cs`, `DispatchLines.cs`, `DispatchUpgrades.cs`, and `DispatchSaveRules.cs`, which AGENTS.md forbids.
  Decision: move save upgrades and validation to a static `CompanySaveRules`, and capacity, speed, cost, and storage
  formulas to a static `UpgradeRules`; keep state changes, including lines, in `DispatchSession`.
  - Depends on: T32.
  - Accept: no `partial` type remains under `Assets/_Project`, behavior and save format are unchanged, and both suites
    pass.
- [x] **T35 — Safe pause and resume on Android.** `DispatchBootstrap.QueueSave` only marks a pending write
  when another write is running, and that second write needs the main loop, which stops on pause. `Update` also applies
  all elapsed real time after a long frame. Finish the latest save before the app is suspended, and drop background
  time until T14 adds offline progress.
  - Depends on: T34.
  - Accept: tests show that a pause during a running write keeps the latest state on disk, and that a long
    frame does not skip the simulation ahead.

## Phase 1: Phone foundation

- [ ] `Sonnet / Sol` **T02 Android landscape build.** Set landscape-only orientation, safe area handling, and an Android
  build profile.
  - Depends on: nothing.
  - Accept: a build runs on an Android phone in both landscape rotations with no control under a cutout. The agent
    builds the APK and checks layout at phone resolutions in the editor; the on-device check needs the owner's phone.
  - Progress: landscape-only settings, package ID `com.rd.transport`, safe area padding, `AndroidBuild`, and an Android
    build profile are in place. The project settings test passed (1/1). An APK is present, and editor screenshots at
    2400 × 1080, 1920 × 1080, and 1024 × 768 were reviewed; the interface fits all three layouts.
  - Remaining: run the APK on the owner's Android phone in both landscape rotations and verify controls clear the
    display cutout.
- [x] **T03 Pan and zoom.** Add drag, inertia, pinch zoom, limits, and double tap to center. Check
  UnityTemplates `RD.MapCamera` first.
  - Depends on: nothing.
  - Accept: PlayMode tests cover limits and zoom, and a drag never triggers a town tap.
  - Done: own code, because `RD.MapCamera` is a perspective camera without zoom limits for a flat map. PlayMode tests
    cover limits, zoom, glide, taps, and drags that start on a town.
- [x] **T04 Sprite pipeline.** Define the 45° angle, scale, pivot, shadow, and atlas rules, and import
  one test set.
  - Depends on: T01.
  - Accept: one tree, one building, one good, and one eight-direction truck share scale and light in a scene.
  - Done: the rules are in GDD section 9, and `Tools/MapRenderer` renders every sprite with one angle and light.
- [x] **T05 Alder Coast art.** Replace the vector chart with terrain, trees, six towns, roads with
  roundabouts, and landmarks.
  - Depends on: T03, T04.
  - Accept: every road joins a roundabout, depot, or port, all towns are identifiable at the farthest zoom, and the
    scene holds 60 fps on the test phone. The frame check on a device needs the owner's phone.
  - Done: one rendered picture per day phase with exported road lines. The frame check moved to T257.
- [ ] `Sonnet / Sol` **T06 Phone interface.** Rebuild the map screen for 915 × 412 dp with thumb-reach actions.
  - Depends on: T02, T27, T28.
  - Accept: every target is at least 48 dp and screenshots at 20:9, 16:9, and 4:3 show no clipping.
- [ ] `Sonnet / Sol` **T27 Localization service.** Link `Modules/Framework/Localization` and `RD.Csv` from
  UnityTemplates, read `Assets/_Project/Localization/Strings.csv` through a project provider, and move the text in code
  to keys.
  - Depends on: nothing. Unity must be closed to link the modules.
  - Accept: all 13 languages can be selected and survive a restart, a test finds no missing key or placeholder, and no
    player-facing text remains in code.
  - Blocked: the RD_Transport Unity Editor is currently running; linking the required modules needs it closed. Do not
    close the live Editor without the owner's confirmation.
- [x] **T28 Light and dark themes.** Move colors to USS variables and add the light, dark, and automatic
  choice.
  - Depends on: nothing.
  - Accept: switching at runtime recolors every open screen, and body text has at least 4.5:1 contrast in both themes.
  - Done: themes, the automatic mode, and the saved choice work; a PlayMode test measures 4.5:1 on every page.
- [ ] `Sonnet / Sol` **T29 Fonts for all languages.** Add interface fonts for Latin, Cyrillic, Chinese, Japanese, and
  Korean, with license files.
  - Depends on: T27. Needs the owner's approval to download the fonts.
  - Accept: no missing glyph appears in any language on an Android phone, and the added build size is recorded. The
    on-device check needs the owner's phone.
- [ ] `Sonnet / Sol` **T30 Settings screen.** Add theme, language, music, and sound.
  - Depends on: T06, T27, T28.
  - Accept: every option applies at once and is restored after a restart.

## Phase 2: Goods and loading

- [x] **T07 Town stock and demand.** Add production, caps, demand, and price steps to `Core`.
  - Depends on: nothing.
  - Accept: EditMode tests cover caps, price floor, and pallet conservation.
  - Done: own `Core` code, because UnityTemplates has no stock or demand module. EditMode tests cover the cap, price floor,
    recovery, and pallet conservation. Rates per town come in T85.
- [x] **T08 Partial and mixed loads.** Load any amount of several goods, with several stops and unsold
  remainder.
  - Depends on: T07.
  - Accept: tests cover the 18, 14, and 4 pallet example and leave state unchanged after a rejected load.
  - Done: rules in `Core` (`CargoHold`). EditMode tests cover the 18, 14, and 4 example, ten rejected loads, stops, and
    unsold goods. The game uses them after T09 and T10.
- [x] **T09 Save format 5.** Store stock, demand, and mixed cargo. Migrate formats 1–4.
  - Depends on: T08.
  - Accept: tests load each old format with active trips and keep cash, cargo, and lines.
  - Done: PlayMode tests load written files of formats 1–4 with an active trip and line and finish the trip, and
    round-trip format 5 with a mixed load on the road.
- [ ] `Sonnet / Sol` **T10 Loading screen and goods sprites.** Show left in town, loaded, free, and remainder.
  - Depends on: T01, T06, T08.
  - Accept: the numbers match the simulation and all eight Alder Coast goods are recognizable at 40 dp.
  - Progress: the Trade page shows the stock left, loaded, free, sold, and staying pallets with the goods pictures. A
    PlayMode test compares it with the simulation, and T101–T104 checked the goods at 40 dp.
  - Remaining: T06 is open. Move the page to the T06 layout, then close.
- [ ] `Sonnet / Sol` **T11 Contracts on stock.** Let several trips fill one contract.
  - Depends on: T08.
  - Accept: a contract filled by two trips pays its bonus once, including after a reload.

## Phase 3: Living world

- [ ] `Sonnet / Sol` **T12 Day phases in the simulation.** Add phase effects and lock road speed at departure.
  - Depends on: T07.
  - Accept: tests cover each boundary, and a quoted arrival never changes.
- [ ] `Opus / Astra` **T13 Day and night visuals.** Add color grades, 2D lights, windows, lamps, and headlights.
  - Depends on: T05, T12.
  - Accept: labels stay readable in all four phases and the frame target holds.
- [ ] `Opus / Astra` **T14 Offline progress.** Save UTC time and catch up on return, with the cap and clock checks.
  - Depends on: T09, T12.
  - Accept: tests show equal results for live and offline time, and cover a clock moved backward.
- [ ] `Sonnet / Sol` **T15 Return summary and notifications.** Report results and stopped lines. Notifications are
  opt-in.
  - Depends on: T06, T14.
  - Accept: totals match the ledger, and declining permission does not affect play.

## Phase 4: Fleet and towns

- [x] **T16 Vehicle catalog.** Add the electric truck and semi trailer with their sprites.
  - Depends on: T04, T08.
  - Accept: both can be bought, loaded, driven in eight directions, and restored from a save.
  - Done: the shop sells seven models, including the Express Van, Flatbed Truck, and Reefer Semi added at the
    owner's request. An EditMode test buys, loads, drives, and restores each one in turn.
- [ ] `Sonnet / Sol` **T17 Truck shop, upgrades, and paint.** Build the Trucks screen.
  - Depends on: T06, T16.
  - Accept: a purchase shows slots, cost, and allowed goods before payment, and paint survives a reload.
  - Progress: the shop with pictures, slots, speed, and road cost is built. Remaining: goods list, upgrades, and paint.
- [ ] `Opus / Astra` **T18 Town growth.** Add three stages, goals, and stage art.
  - Depends on: T05, T07.
  - Accept: a delivery that completes a goal changes stock, demand, and outline once.
- [ ] `Sonnet / Sol` **T19 Founding towns.** Add four sites, road cost, and the starter delivery.
  - Depends on: T18.
  - Accept: a founded town can trade, joins routes, and is restored from a save.
- [ ] `Opus / Astra` **T20 Balance pass.** Playtest the first hour.
  - Depends on: T10, T15, T17, T19. Needs playtesters; the owner invites them.
  - Accept: start values in the GDD are replaced with measured ones.

## Phase 5: Territories

- [ ] `Opus / Astra` **T21 Several territories.** Run separate maps in one company, with passage and milestones.
  - Depends on: T14, T19.
  - Accept: Alder Coast earns the same whether or not it is on screen.
- [ ] `Opus / Astra` **T22 Frostfjord and rail.** Add the map in four day phases, eight goods, snow rule, snowcat,
  logging truck, container truck, and trains.
  - Depends on: T16, T21, T151–T171.
  - Accept: rail wins on some routes and trucks on others in a balance test.
- [ ] `Opus / Astra` **T23 Exports.** Add the export office and schedule.
  - Depends on: T21.
  - Accept: goods are conserved across territories after a reload and after offline time.

## Phase 6: More territories

- [ ] `Sonnet / Sol` **T24 Sunstone Canyon.** Add the map in four day phases, eight goods, heat rule, pickup, tanker,
  mining truck, and road train. Follow the T22 pattern.
  - Depends on: T22, T23, T172–T192.
  - Accept: the territory can be completed and its rule changes route choices in a playtest.
- [ ] `Sonnet / Sol` **T25 Emerald Delta.** Add the map in four day phases, eight goods, ferries, ports, tuk-tuk, barge,
  seaplane, and ship. Follow the T22 pattern.
  - Depends on: T24, T193–T213.
  - Accept: the territory can be completed and its rule changes route choices in a playtest.
- [ ] `Sonnet / Sol` **T26 Metro Bay.** Add the map in four day phases, eight goods, rush hours, airfields, pod, drone,
  tram, and plane. Follow the T22 pattern.
  - Depends on: T25, T214–T234.
  - Accept: the territory can be completed and its rule changes route choices in a playtest.

## Release

- [ ] `Owner` **T31 Native review of translations.** Check all 13 languages in the running game.
  - Depends on: T27, T29. Needs native speakers; the owner invites them.
  - Accept: each language is signed off, and screenshots of every screen show no clipped text.

## Audit of 29 December 2026: defects and missing rules

Found by reading the code against the GDD; no test was run. Reproduce a defect with a failing test before fixing it.

- [x] `Opus / Astra` **T36 Remove the clock limit.** `DispatchSession.MaxTick` is 1,000,000: about 23 days of play at
  1×, or about 70 full offline returns after T14. Then `Advance` does nothing and every dispatch is refused for ever.
  Decision: use 64-bit ticks and drop the limit, `PastClockLimit` and `LineStatus.ClockLimit`.
  - Depends on: T09.
  - Accept: a test advances a company far past the old limit, dispatches, saves and loads; old saves still load.
- [x] `Sonnet / Sol` **T37 Recover from a damaged save.** When loading fails, the splash says "Reopen the dispatch
  scene to retry", which a phone player cannot do. Add Retry and a confirmed "Start a new company" that moves the
  damaged file aside; nothing is deleted.
  - Depends on: T35.
  - Accept: PlayMode tests damage the file, retry, start again and find the old file.
- [x] `Sonnet / Sol` **T38 Let the player leave when saving fails.** `OnWantsToQuit` returns false until a save
  succeeds, so with a full disk the game cannot be closed. After a failed save on exit, ask whether to retry or leave
  without the latest changes.
  - Depends on: T35.
  - Accept: a PlayMode test with a storage that always fails reaches quit after one confirmation.
- [x] **T39 Prepaid local delivery.** GDD section 8 promises that a company can always recover, but
  nothing implements it: with less cash than the cheapest trip and no vehicle on the road the game is stuck. Offer one
  local delivery with its road cost prepaid.
  - Depends on: T07.
  - Accept: a property test plays random losing companies and always finds a legal move; the offer appears only in the
    described state and pays once.
- [x] **T40 Contracts that never run out.** `Region.Contracts` holds 16 fixed contracts, so the game
  ends after them. Generate offers from town demand with a stored seed, a cap per town, a refresh time and a bonus
  range. Record the rules in the GDD first.
  - Depends on: T07, T09.
  - Accept: the same seed gives the same offers live, offline and after a reload; a 100-day simulation never has an
    empty board.
  - Done: one seed-based offer per origin, refreshed at midnight and replaced on acceptance. Save format 6 preserves
    issued terms and reads formats 1 through 5. EditMode checks every minute for 100 game days and compares live ticks,
    catch-up batches, and reloads. PlayMode covers the board and an active renewable delivery through a saved file.
- [ ] `Sonnet / Sol` **T41 Give up an accepted contract.** An accepted contract stays until delivery, even when no
  owned vehicle can carry it. Allow giving it up before loading. Decision: no penalty except the lost offer.
  - Depends on: T11.
  - Accept: tests cover offered, accepted, at a depot, on board and after a reload.
- [x] **T42 Settle the fleet size.** The GDD says each vehicle is bought once, 21 in total, and also
  sets the budget to 40 moving vehicles. Decision to record: allow several vehicles of one model with a rising price
  and a cap per territory, because one truck per model cannot feed ten towns. Remove `HasTruckType` limits and the
  "unique type" save rule.
  - Depends on: T09.
  - Accept: the GDD has one rule, two vans can be bought and saved, and old saves load.
- [x] **T43 Move the world out of code.** Towns, roads, vehicles and contracts are static lists in
  `Core/Region.cs`, and the save rules assume one region. Create catalog assets with stable string IDs per territory,
  a validator and a mapping for old numeric IDs.
  - Depends on: T34.
  - Accept: Core stays free of Unity, an EditMode test rejects duplicate IDs and unreachable towns, and format 4
    loads.
- [x] `Sonnet / Sol` **T44 Name the company and the package.** `companyName` is `DefaultCompany`, the product is
  `RD_Transport` and the only identifier is `com.DefaultCompany.2D-URP`. The save folder uses these names. Decision:
  product name "RD Transport", identifier `com.rd.transport`.
  - Depends on: nothing.
  - Accept: a fresh start writes to the new folder, and the Android identifier is set before the first build of T02.
- [x] `Sonnet / Sol` **T45 Stop allowing portrait.** All four autorotation flags are on, although the game is
  landscape only. Turn both portrait flags off and check the splash as well.
  - Depends on: nothing.
  - Accept: the project settings test reads the flags.
- [ ] `Sonnet / Sol` **T46 Report why a line did nothing.** A regular line that finds no freight only stores a status.
  Show the reason and the last departure on the map and in the Lines screen, and group repeated reasons.
  - Depends on: T27.
  - Accept: every `LineStatus` has a text key, an icon and a test.
- [ ] `Sonnet / Sol` **T47 Confirm large purchases once.** Buying a truck, a depot or cold storage happens on one
  press beside the scrolling list. Add a price sheet with the result before payment, and keep upgrades to one press.
  - Depends on: T06.
  - Accept: a drag that starts on a button never buys anything; the sheet closes with Back.
- [x] `Sonnet / Sol` **T48 Test route ties and money rounding.** Speed and cost use `RoundUp` per road, so a route of
  short roads differs from one long road. Cover ties, upgrade levels and the total shown against the total charged.
  - Depends on: nothing.
  - Accept: property tests compare the quote with the ledger for all town pairs and levels.
  - Done: an EditMode oracle enumerates simple paths for every ordered town pair, truck type, speed and economy
    level; dedicated tests cover time ties, per-road rounding, and quote-versus-cash reconciliation across dispatchable
    contracts, supported trucks and starting towns.
- [ ] `Sonnet / Sol` **T49 Test random command sequences.** Replay thousands of random legal and illegal commands with
  a seed.
  - Depends on: T07.
  - Accept: no pallet appears or disappears, cash never goes negative, and each snapshot passes `IsValid`.

## Phase 1 parts: phone foundation

- [ ] `Sonnet / Sol` **T50 Android build profile and signing setup.** Split from T02. IL2CPP, ARM64, target API of the
  current store rule, a local keystore path read from the environment and never stored in Git.
  - Depends on: nothing.
  - Accept: a debug APK builds from the command line and its manifest has no unused permission.
  - Blocked: the working tree has existing uncommitted changes, so the required clean restore point is unavailable;
    do not commit or discard those changes without the owner's request.
- [x] `Sonnet / Sol` **T51 Safe area container.** Split from T02. One root container follows the display cutout in
  both landscape rotations.
  - Depends on: nothing.
  - Accept: PlayMode tests simulate four cutouts and two rotations.
  - Done: the bootstrap applies `RD.Foundation.SafeAreaPadding` to the root UI; a PlayMode test verifies all four
    corner insets in both landscape rotations.
- [ ] `Sonnet / Sol` **T52 Back gesture.** GDD section 10: Back closes the top panel, then asks before leaving.
  Nothing handles it now.
  - Depends on: T06.
  - Accept: PlayMode tests cover each panel, the confirmation and a second Back.
- [ ] `Sonnet / Sol` **T53 Screen stack.** Check `RD.ScreenNavigation` first. Map, Loading, Trucks, Lines, Town,
  Territories, Settings and Return summary open over the map with one owner of focus.
  - Depends on: T06.
  - Accept: opening, closing and rotating keeps the selection; no screen is created twice.
- [x] `Sonnet / Sol` **T54 Map gestures against panels.** Split from T03. A drag that starts on a panel never moves
  the map; a drag on the map never presses a town.
  - Depends on: T03.
  - Accept: tests cover 8 dp slop, two fingers and a lost pointer.
  - Done: `MapGestures` uses 8 dp slop; PlayMode tests cover sub- and over-threshold drags, panel-originated drags,
    two-finger pinch and a canceled pointer's late release.
- [x] `Sonnet / Sol` **T55 Follow a vehicle.** Split from T03. A follow button keeps the camera on a vehicle until the
  player drags.
  - Depends on: T03.
  - Accept: the camera never leaves the bounds and does not jitter at 2×.
- Done: `DispatchMap` follows the selected truck's interpolated position through the clamped `MapViewport`; dragging
  stops following. A PlayMode test covers fractional movement, zoom, map bounds, and drag cancellation.
- [x] `Sonnet / Sol` **T56 Label priorities by zoom.** GDD section 6: small labels hide before they overlap. Order:
  selected town, alerts, vehicles, other towns.
  - Depends on: T03.
  - Accept: no two labels overlap at five zoom levels in a layout test.
- Done: `DispatchMap` keeps the selected town visible, then prioritizes alert badges and vehicles before other town
  names. A PlayMode layout test verifies no label overlaps at five zoom levels and confirms lower-priority labels hide.
- [x] **T57 Render the map with sprites instead of a panel.** `DispatchMap` draws terrain, roads and
  trucks with `Painter2D` in UI Toolkit, which the sprite art of T05 cannot use. Build a world map view in the
  `Gameplay` layer with sorting rules, and keep UI Toolkit for panels.
  - Depends on: T03, T04.
  - Accept: the old map class is gone, results do not depend on the view, and 40 test vehicles move in one scene.
  - Done: closed without action. Decision: the map stays in UI Toolkit as a rendered picture (T05), so it needs no
    separate sprites or world view.
- [x] `Sonnet / Sol` **T58 Vehicle movement along roads.** Eight directions, a turn inside each roundabout and spacing
  when vehicles share a road.
  - Depends on: T05.
  - Accept: a vehicle always reaches its town at the quoted minute.
- Done: `RoadMap` bends routes through roundabouts within their existing tick windows; `DispatchMap` spaces same-road
  traffic and separates opposing vehicles. PlayMode tests cover departure and mid-road spacing, roundabout movement,
  and arrival at the quote minute; the existing 16-direction sprites include all eight required headings.
- [x] **T59 Alder Coast terrain tiles.** Split from T05: cliffs, shore, foam, sea and grass pieces for
  one chunked map.
  - Depends on: T04.
  - Accept: no seam at three zoom levels and no pure white area.
  - Done: closed without action. Decision: the map stays in UI Toolkit as a rendered picture (T05), so it needs no
    separate sprites or world view.
- [x] **T60 Alder Coast trees and rocks.** Split from T05: two fir species and one leaf tree, three
  sizes and tints each, with rocks and bushes.
  - Depends on: T04.
  - Accept: one atlas; placement comes from a seed and never covers a road.
  - Done: closed without action. Decision: the map stays in UI Toolkit as a rendered picture (T05), so it needs no
    separate sprites or world view.
- [x] **T61 Alder Coast roads and roundabouts.** Split from T05: flared entries, bridges and depot
  roads.
  - Depends on: T04.
  - Accept: a script finds no road end outside a roundabout, depot or port.
  - Done: closed without action. Decision: the map stays in UI Toolkit as a rendered picture (T05), so it needs no
    separate sprites or world view.
- [x] **T62 Town art: Alder Quay.** Split from T05. Landmark: harbor crane. Village outline with paved
  ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] **T63 Town art: North Weir.** Split from T05. Landmark: weir and grain silo. Village outline with
  paved ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] **T64 Town art: Ridge Junction.** Split from T05. Landmark: rail water tower and depot. Village
  outline with paved ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] **T65 Town art: Foxbridge.** Split from T05. Landmark: bridge and paper mill. Village outline
  with paved ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] **T66 Town art: Slateford.** Split from T05. Landmark: quarry and slate roofs. Village outline
  with paved ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] **T67 Town art: Saltmere.** Split from T05. Landmark: salt piles and pans. Village outline with
  paved ground, roofs, roundabout and separate window glow sprites.
  - Depends on: T04.
  - Accept: the town is recognizable without its label at the farthest zoom.
  - Done: covered by the T05 render. The landmark tells the town apart at zoom 1.
- [x] `Sonnet / Sol` **T68 Theme variables check.** Split from T28. A tool lists every fixed color in USS and C# that
  is not a variable.
  - Depends on: T28.
  - Accept: the list is empty except for the documented allowlist.
  - Done: added the Editor menu audit for all project USS and C#; string fixtures are ignored, and the audit reports no
    unapproved fixed colors. The allowlist is empty.
- [x] `Sonnet / Sol` **T69 Contrast check for both themes.** Compute contrast from the variables for text, icons and
  disabled states.
  - Depends on: T28.
  - Accept: every body text pair reaches 4.5:1 in a test.
  - Done: the PlayMode contrast test checks all visible body text at 4.5:1 and icons at 3:1 across both themes and
    measures disabled text in each theme. Updated low-contrast tab, route-arrow and destination icon colors to use
    theme variables; the targeted test passed and the full PlayMode suite passed 36/36.
- [ ] `Sonnet / Sol` **T70 Text keys for the prototype screens.** Split from T27. `Strings.csv` has 103 rows, but the
  contract, network, upgrade, fleet and top bar text and every message of `DispatchBlock` are English in code. Return
  reason codes from Application and add the keys.
  - Depends on: T27.
  - Accept: no player-facing literal remains in `Runtime`, checked by a script.
- [ ] `Sonnet / Sol` **T71 String table validator.** Check missing cells, placeholders, unused keys, duplicate keys
  and texts over 1.4 times the English length.
  - Depends on: nothing.
  - Accept: one bad fixture of each kind fails.
  - Blocked: the validator should reuse `RD.Csv`, which is not linked; linking it requires closing the currently running
    Unity Editor.
- [ ] `Sonnet / Sol` **T72 Pseudo-language run.** A development-only locale with 40% longer text and accents.
  - Depends on: T06, T27.
  - Accept: no clipped text on any screen at 20:9, 16:9 and 4:3.
- [ ] `Sonnet / Sol` **T73 Numbers, money and time by language.** Group digits and write day and time by locale; keep
  the currency symbol fixed.
  - Depends on: T27.
  - Accept: tests cover German, Polish, Japanese and Indonesian.
- [ ] `Sonnet / Sol` **T74 Interface sounds.** There is no sound in the project. Add a sound bank for press, purchase,
  refusal, departure, arrival and new contract from freely licensed files with records.
  - Depends on: nothing.
  - Accept: each event plays once and never more than three at once.
  - Blocked: the fitting `RD.Audio` module is not linked, and linking it requires closing the currently running Unity
    Editor.
- [ ] `Opus / Astra` **T75 Music.** One calm track per territory phase group with cross-fade, from a source that
  permits commercial use.
  - Depends on: nothing.
  - Accept: no gap at the loop; music stops on pause and in a call.
  - Blocked: "territory phase group" does not define whether tracks vary by territory, day phase, or both; an Opus
    design decision is needed before implementation and licensed asset selection.
- [ ] `Sonnet / Sol` **T76 Volumes and mute.** GDD section 10 asks for separate sound and music volumes.
  - Depends on: T30.
  - Accept: both apply at once and survive a restart.
- [ ] `Sonnet / Sol` **T77 Reduced motion.** Turns off camera inertia, floating money, the map pulse and parallax.
  - Depends on: T30.
  - Accept: a test finds no running animation in this mode.
- [ ] `Sonnet / Sol` **T78 Battery option.** 30 fps, and a lower update rate when nothing moves.
  - Depends on: T30.
  - Accept: the option survives a restart and simulation results are equal.
- [ ] `Sonnet / Sol` **T79 Text size option.** 100%, 115% and 130% on top of the system scale.
  - Depends on: T06, T30.
  - Accept: all screens pass the overflow check at 130%.
- [ ] `Sonnet / Sol` **T80 About and licenses screen.** Kenney, Lucide, Barlow and later assets with their notices,
  reachable from Settings.
  - Depends on: T30.
  - Accept: a script compares the list with the license files in the project.
- [ ] `Sonnet / Sol` **T81 Hint for each first event.** First full stock, first late delivery, first night, first
  depot and first stopped line, one sentence each.
  - Depends on: T27.
  - Accept: each hint appears once per company.
- [ ] `Sonnet / Sol` **T82 Development panel.** A development-build panel with cash, time jump, stock fill, territory
  unlock and save tools, using `RD.Cheats`.
  - Depends on: nothing.
  - Accept: the panel is absent from a release build.
  - Blocked: `RD.Cheats` is not linked, and linking it requires closing the currently running Unity Editor.
- [ ] `Sonnet / Sol` **T83 Screenshot run for every screen.** Extend `DispatchScreenshotTests` to all screens, two
  themes, three aspect ratios and one long language.
  - Depends on: T06.
  - Accept: one command writes the images with stable names.

## Phase 2 parts: goods and loading

- [ ] `Opus / Astra` **T84 Goods catalog.** All 40 goods of GDD section 4 with ID, territory, handling, base price,
  color and string key; heavy goods use two slots.
  - Depends on: T07.
  - Accept: a test compares the catalog with the GDD table and `Strings.csv`.
- [x] **T85 Production and demand of the six towns.** Assign producers and consumers of the eight Alder
  Coast goods with rates and caps, so that every town has a useful return load.
  - Depends on: T07.
  - Accept: a report shows profit per slot and minute for every pair; no single route wins everywhere.
  - Done: `BalanceTests` drives all 8 trucks on all 15 routes for 16 game hours in the real simulation and prints profit
    per minute and per slot. The van earns on every route, every other truck beats all cheaper ones on some route, and
    no route or truck wins everywhere. Express Van is now 5 slots, 180% speed, and 70% road cost. Contracts and several
    trucks on one route are not part of the report; T108 covers long play.
- [ ] `Sonnet / Sol` **T86 Price steps shown before loading.** Show how many pallets sell at full price and what the
  next ones pay.
  - Depends on: T07, T10.
  - Accept: the preview equals the settlement in tests.
  - Progress: `DispatchSession.PriceSteps` lists the prices, the loading page shows them, and `TradeTests` compares them
    with the quote and the sale.
  - Remaining: only the dependency on T10 is open.
- [x] **T87 Several stops.** Split from T08: add, order and remove stops and assign pallets to each.
  - Depends on: T08.
  - Accept: a rejected order leaves the state unchanged; free slots after each stop are correct.
  - Done: `DispatchSession.PlanTrip` and `SendTrip` run trips with up to five stops, and the Trade page edits them. EditMode
    tests cover ten rejected trips, the free slots after each stop, the sales, and reloads between stops. PlayMode tests
    cover the page and the save.
- [ ] `Sonnet / Sol` **T88 Suggest a stop order.** Order chosen stops by total road time with a stable tie.
  - Depends on: T08.
  - Accept: the suggestion is never slower than the entered order for up to six stops.
- [ ] `Sonnet / Sol` **T89 Unsold goods on board.** Goods that do not sell stay on the vehicle and can go on.
  - Depends on: T08.
  - Accept: no pallet is lost through reload, a line or a full depot.
- [ ] `Sonnet / Sol` **T90 Heavy pallets.** Two slots, except in a vehicle built for heavy loads.
  - Depends on: T08.
  - Accept: mixed loads never exceed the slots.
- [ ] `Sonnet / Sol` **T91 Fragile goods.** Price loss by road type, removed by the suspension upgrade.
  - Depends on: T08.
  - Accept: the loss is shown before departure and is deterministic.
- [ ] `Sonnet / Sol` **T92 Liquids.** Only a tanker carries liquids, and a tanker carries nothing else.
  - Depends on: T08.
  - Accept: every refused mix has its own reason.
- [ ] `Sonnet / Sol` **T93 Suspension upgrade.** The fourth upgrade track of GDD section 5.
  - Depends on: T08, T09.
  - Accept: it exists for road vehicles only and loads from a save.
- [ ] `Sonnet / Sol` **T94 Fill, stepper and hold to repeat.** Loading controls with 48 dp targets, keyboard and a
  clear maximum.
  - Depends on: T10.
  - Accept: the stepper never passes the limit under fast taps.
- [ ] `Sonnet / Sol` **T95 Slot picture.** The truck shows its slots with pallets of each good, two-slot goods and
  free places.
  - Depends on: T10.
  - Accept: readable at 40 dp and with more than 40 slots.
- [ ] `Sonnet / Sol` **T96 Repeat the last load.** One press repeats a town, load and stops when stock and cash allow
  it.
  - Depends on: T10.
  - Accept: missing goods are named instead of being replaced silently.
- [ ] `Sonnet / Sol` **T97 Load rules for lines.** A line can prefer goods, keep a minimum load or wait for full, as
  the Lines screen of GDD section 10 needs.
  - Depends on: T08, T11.
  - Accept: each rule has a stop reason and equal live and offline results.
- [ ] `Sonnet / Sol` **T98 Lines screen.** Stops, load rule, interval, next departure and stop reason of every line in
  one list.
  - Depends on: T06, T27.
  - Accept: a line can be changed, paused and restarted without losing its vehicle.
- [ ] `Sonnet / Sol` **T99 Town screen.** Growth goal, demand, stock, depot and upgrades of one town.
  - Depends on: T06, T07.
  - Accept: all numbers match the simulation at 1×, 2× and pause.
- [ ] `Sonnet / Sol` **T100 Contract board.** Offers by town with good, amount, deadline, bonus and progress over
  several trips; sort by deadline and bonus.
  - Depends on: T11.
  - Accept: a finished contract leaves the board once.
- [x] `Sonnet / Sol` **T101 Goods art: packaged imports and grain.** Split from T10. Crates with labels; open sacks,
  on the shared pallet with the light and angle of T04.
  - Depends on: T04.
  - Accept: each is told apart at 40 dp without text and has a license record.
  - Done: imports and grain remain distinguishable in a 42×42 render; labeled crates and two open, filled grain sacks
    were added to the authored asset sheet, with a provenance and license notice beside it.
- [x] `Sonnet / Sol` **T102 Goods art: tools and paper.** Split from T10. Tool chests; large rolls, on the shared
  pallet with the light and angle of T04.
  - Depends on: T04.
  - Accept: each is told apart at 40 dp without text and has a license record.
  - Done: the tool chest and paper rolls render distinctly in separate 42×42 cells from the shared goods sheet; the
    adjacent license record covers their authored source and rendering dependency.
- [x] `Sonnet / Sol` **T103 Goods art: salt and seafood.** Split from T10. White sacks tinted warm; ice boxes with
  fish, on the shared pallet with the light and angle of T04.
  - Depends on: T04.
  - Accept: each is told apart at 40 dp without text and has a license record.
  - Done: warm off-white salt sacks and crystals, plus fish in an ice-filled blue crate, are recognizable in 40×40
    renders on the shared pallet; the license record lists both goods.
- [x] `Sonnet / Sol` **T104 Goods art: dairy and fresh produce.** Split from T10. Milk cans; vegetable crates, on the
  shared pallet with the light and angle of T04.
  - Depends on: T04.
  - Accept: each is told apart at 40 dp without text and has a license record.
  - Done: milk cans and bottles, plus a mixed vegetable crate, remain distinct at 40×40; their authored source and
    rendering dependency are recorded in the adjacent license notice.
- [ ] `Opus / Astra` **T105 First ten minutes.** Design the guidance for the path in GDD section 3: load, sell, return
  load, limit, second vehicle, line, first dusk. Short hints beside the control, never a blocking overlay; check
  `RD.Tutorials` first.
  - Depends on: T10.
  - Accept: each step reacts to the real state, can be skipped and is not repeated after a reload.
- [ ] `Sonnet / Sol` **T106 Ledger.** Record income and costs by trip, line, vehicle, good and day with a bounded
  history.
  - Depends on: T09.
  - Accept: the sum equals the cash change after a year of simulation.
- [ ] `Sonnet / Sol` **T107 Trip and day results.** A sheet for the last trips and a day chart from the ledger.
  - Depends on: T06.
  - Accept: totals match and the sheet opens from an arrival message.
- [ ] `Opus / Astra` **T108 Economy simulator.** A command-line player with three simple strategies that runs 100 days
  per territory and prints cash, waiting time, unsold goods and idle vehicles.
  - Depends on: T08.
  - Accept: the run is deterministic, takes under a minute and its first report is quoted in the task.
- [ ] `Sonnet / Sol` **T109 Damaged and future save tests.** Truncated file, wrong type, unknown ID, newer format and
  a full disk.
  - Depends on: T09.
  - Accept: the original file survives every case.
- [ ] `Sonnet / Sol` **T110 Freeze sample saves.** Keep one save of each format 1–5 with active trips and lines as
  fixtures.
  - Depends on: T09.
  - Accept: every later format change loads all of them.

## Phase 3 parts: living world

- [ ] `Sonnet / Sol` **T111 Phase clock on the map.** Current phase, time to the next one and its effect in one line.
  - Depends on: T12.
  - Accept: readable in both themes; the effect text comes from the rule data.
- [ ] `Sonnet / Sol` **T112 Dawn prices.** Seafood and dairy pay 20% more from 05:00 to 08:00 by arrival time.
  - Depends on: T12.
  - Accept: tests cover arrival one minute before and after both edges.
- [ ] `Sonnet / Sol` **T113 Night roads and restock.** 15% faster roads and no restock from 21:00 to 05:00.
  - Depends on: T12.
  - Accept: a trip across dusk keeps its quoted arrival.
- [ ] `Sonnet / Sol` **T114 Dusk demand.** Demand recovers twice as fast from 18:00 to 21:00.
  - Depends on: T12.
  - Accept: live and offline results are equal.
- [ ] `Sonnet / Sol` **T115 Color grades for four phases.** Split from T13. One grade per phase and a blend of 30 game
  minutes.
  - Depends on: T05, T12.
  - Accept: no jump at 2× or after a time skip.
- [ ] `Sonnet / Sol` **T116 Window, lamp and headlight glow.** Split from T13. Separate glow sprites with a small
  random delay per building.
  - Depends on: T05.
  - Accept: night adds at most the agreed light count from the T13 budget.
- [ ] `Opus / Astra` **T117 Fast offline catch-up.** Eight hours are 14,400 ticks. Advance from event to event instead
  of minute by minute.
  - Depends on: T14.
  - Accept: a property test shows equal state, and eight hours take under two seconds on the development PC.
- [ ] `Sonnet / Sol` **T118 Clock checks.** Split from T14: moved back, moved years ahead, time zone change, daylight
  saving and first start.
  - Depends on: T14.
  - Accept: each case credits the documented time.
- [ ] `Sonnet / Sol` **T119 Deadlines pause while closed.** GDD section 7: leaving never causes a penalty.
  - Depends on: T14.
  - Accept: a contract keeps its remaining time after 1 and 100 hours.
- [ ] `Sonnet / Sol` **T120 Notification adapter.** Android local notifications for a finished long trip and a stopped
  line, asked for only when the player turns them on.
  - Depends on: T14.
  - Accept: refusal, later revocation, restart and cancel are covered by a fake adapter.
- [ ] `Sonnet / Sol` **T121 Notification texts.** Two texts with placeholders in 13 languages.
  - Depends on: T27.
  - Accept: the string validator passes.
- [ ] `Sonnet / Sol` **T122 Return summary details.** Group by line and town, show what stopped with the reason and a
  button that opens it.
  - Depends on: T06, T14.
  - Accept: an empty absence shows no summary.
- [ ] `Sonnet / Sol` **T123 Ambient life.** Gulls, boats, smoke and people as cheap decorations that carry no
  information.
  - Depends on: T05.
  - Accept: hidden with reduced motion and in the battery option; no allocation per frame.
- [ ] `Sonnet / Sol` **T124 Ambient sound by phase.** Sea, wind, town and night sounds that follow zoom.
  - Depends on: nothing.
  - Accept: fades with the music volume and stops on pause.

## Phase 4 parts: fleet and towns

- [ ] `Sonnet / Sol` **T125 Vehicle catalog data.** All 21 vehicles of GDD section 5 with slots, price, speed, running
  cost, handling, surface and string key.
  - Depends on: T16.
  - Accept: a test compares the catalog with the GDD table.
- [ ] `Sonnet / Sol` **T126 Vehicle art template.** Eight map directions, a shop picture, a tint mask and headlight
  points.
  - Depends on: T04.
  - Accept: the three current vehicles follow it.
- [ ] `Sonnet / Sol` **T127 Vehicle: Electric Truck.** Split from T16. Art (cab-over with a quiet blue line), data,
  sound and shop text.
  - Depends on: T04, T16.
  - Accept: bought, loaded, driven in eight directions and restored.
  - Progress: art and data are done in T16. Remaining: sound.
- [ ] `Sonnet / Sol` **T128 Vehicle: Semi Trailer.** Split from T16. Art (tractor and trailer that bend in turns),
  data, sound and shop text.
  - Depends on: T04, T16.
  - Accept: bought, loaded, driven in eight directions and restored.
  - Progress: art and data are done in T16. Remaining: bending trailer and sound.
- [x] **T129 Replace the first three vehicles.** New art for the Coastal Van, Box Truck and Reefer in
  the T04 style instead of the Kenney pixel sprites.
  - Depends on: T04.
  - Accept: no pixel vehicle remains on the map or in the shop.
  - Done: 16 directions on the map and a large picture in the shop.
- [ ] `Sonnet / Sol` **T130 Compare vehicles.** Two vehicles side by side: slots, speed, running cost per slot and
  handling.
  - Depends on: T17.
  - Accept: fits 45% of the width in every language.
- [ ] `Sonnet / Sol` **T131 Sell a vehicle.** Decision: a parked, empty vehicle without a line sells for half of its
  price and half of its upgrades.
  - Depends on: T17.
  - Accept: the last vehicle cannot be sold; the ledger shows the sale.
- [ ] `Sonnet / Sol` **T132 Name and number of vehicles.** An editable short name; default is the model and a number.
  - Depends on: T17.
  - Accept: unsafe characters and long names are handled and saved.
- [ ] `Sonnet / Sol` **T133 Six company colors.** Split from T17: paint by tint mask for one vehicle or the fleet.
  - Depends on: T17.
  - Accept: all colors differ in both themes and at night; the choice survives a reload.
- [ ] `Opus / Astra` **T134 Growth goals of ten Alder towns.** Needed goods, stock and demand changes and the added
  good for each stage.
  - Depends on: T18.
  - Accept: the economy simulator reaches the first city in the target time.
- [ ] `Sonnet / Sol` **T135 Town and city stage art: Alder Quay and North Weir.** Split from T18. Two more outlines
  per town with windows and the same landmark.
  - Depends on: T18.
  - Accept: the stage is visible at the farthest zoom.
- [ ] `Sonnet / Sol` **T136 Town and city stage art: Ridge Junction and Foxbridge.** Split from T18. Two more outlines
  per town with windows and the same landmark.
  - Depends on: T18.
  - Accept: the stage is visible at the farthest zoom.
- [ ] `Sonnet / Sol` **T137 Town and city stage art: Slateford and Saltmere.** Split from T18. Two more outlines per
  town with windows and the same landmark.
  - Depends on: T18.
  - Accept: the stage is visible at the farthest zoom.
- [ ] `Sonnet / Sol` **T138 Growth moment.** A short scene, sound and message when a town grows.
  - Depends on: T18.
  - Accept: it appears once, never blocks input and is listed in the return summary.
- [ ] `Sonnet / Sol` **T139 Four building sites.** Split from T19: two coast sites, one forest and one hill site, each
  with a terrain bonus, price and road cost.
  - Depends on: T19.
  - Accept: the whole cost is shown before payment.
- [ ] `Sonnet / Sol` **T140 Founded town art.** A shared set of small houses with four landmarks.
  - Depends on: T19.
  - Accept: it grows through the same three stages.
- [ ] `Sonnet / Sol` **T141 Rename a town.** Split from T19. Only founded towns.
  - Depends on: T19.
  - Accept: the new name appears on the map, in lines and in contracts after a reload.
- [ ] `Sonnet / Sol` **T142 Road building.** A new road joins an existing roundabout; the preview shows the length and
  cost.
  - Depends on: T19.
  - Accept: routes, trips on the way and lines stay valid.
- [ ] `Sonnet / Sol` **T143 Build depots in other towns.** Only Ridge Junction can get a depot today. Allow one per
  town from the town stage on, with its own levels.
  - Depends on: T18.
  - Accept: transfers and lines use the nearest allowed depot; old saves keep both depots.
- [ ] `Sonnet / Sol` **T144 Milestones.** A list of company milestones that explains the way to the next territory,
  without rewards that must be collected.
  - Depends on: T18.
  - Accept: each one is reached once, also offline.
- [ ] `Opus / Astra` **T145 Automated balance report before T20.** Run the economy simulator for the first hour with
  three strategies and correct obvious problems.
  - Depends on: T18.
  - Accept: time to each purchase is written in the GDD beside the start values, marked as simulated.

## Phase 5 and 6 parts: territories

T22, T24, T25 and T26 close when all parts of their territory are done and the territory can be completed from passage to its milestone. Art follows the rules of T04 and GDD section 9.

- [ ] `Opus / Astra` **T146 Territory frame.** Split from T21. One simulation block per territory, one loaded art set,
  and a stable order of exchange between them.
  - Depends on: T21.
  - Accept: two territories give the same result in any view order.
- [ ] `Sonnet / Sol` **T147 Territories screen.** Locked and open maps, milestone, price and what is new there.
  - Depends on: T06, T21.
  - Accept: the milestone progress equals the simulation; a purchase opens the map once.
- [ ] `Sonnet / Sol` **T148 Memory of one territory.** Load and release art when the view changes.
  - Depends on: T21.
  - Accept: no reference to the old set remains after three switches.
- [ ] `Opus / Astra` **T149 Export office rules.** Split from T23. Schedule, cost, capacity and missing goods.
  - Depends on: T21.
  - Accept: tests cover a full office, a missed slot and both territories offline.
- [ ] `Sonnet / Sol` **T150 Export screen.** Choose good, amount and target territory; see the next departure and the
  price there.
  - Depends on: T23.
  - Accept: the preview equals the settlement.

### Frostfjord

- [ ] `Opus / Astra` **T151 Frostfjord: map and economy plan.** Six towns with names, roles, roads, sites, producers
  and consumers of its eight goods, growth goals and the milestone. Names are original.
  - Depends on: T21.
  - Accept: the economy simulator finds at least three profitable route types and no dead town.
- [ ] `Sonnet / Sol` **T152 Frostfjord: catalog data.** Towns, roads, goods, sites, vehicles and strings in 13
  languages from the plan.
  - Depends on: T151.
  - Accept: the catalog and string validators pass.
- [ ] `Sonnet / Sol` **T153 Frostfjord: terrain.** Fjord, snow slopes, dark water, long bridge and two fir species.
  - Depends on: T151.
  - Accept: no seams, no pure white, one light direction; four phases checked.
- [ ] `Sonnet / Sol` **T154 Frostfjord: roads and roundabouts.** Road set with bridges and entries in the local
  material.
  - Depends on: T151.
  - Accept: the road-end script passes.
- [ ] `Sonnet / Sol` **T155 Frostfjord: towns 1 and 2.** Red timber houses, one landmark each, three stages and window
  glow.
  - Depends on: T151.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T156 Frostfjord: towns 3 and 4.** Red timber houses, one landmark each, three stages and window
  glow.
  - Depends on: T151.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T157 Frostfjord: towns 5 and 6.** Red timber houses, one landmark each, three stages and window
  glow.
  - Depends on: T151.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T158 Frostfjord: goods art, lumber and iron ore.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T159 Frostfjord: goods art, wool and berries.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T160 Frostfjord: goods art, skis and ice blocks.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T161 Frostfjord: goods art, herring barrels and stoves.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T162 Frostfjord: Snowcat.** Art in eight directions or the needed headings, shop picture, tint
  mask, sound, data and its special rule from GDD section 5.
  - Depends on: T151.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T163 Frostfjord: Logging Truck.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T151.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T164 Frostfjord: Container Truck.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T151.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T165 Frostfjord: Freight Train.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T151.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Opus / Astra` **T166 Frostfjord: territory rule.** Snowfall that slows roads, with a forecast one phase ahead.
  It is shown before departure and never changes a quoted trip.
  - Depends on: T151.
  - Accept: tests cover both edges, a reload and offline time.
- [ ] `Opus / Astra` **T167 Frostfjord: rail stations and fixed tracks.** Rules, routes, drawing and refusal reasons.
  - Depends on: T151.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Opus / Astra` **T168 Frostfjord: train loading, couplings and an 80-slot picture.** Rules, routes, drawing and
  refusal reasons.
  - Depends on: T151.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Sonnet / Sol` **T169 Frostfjord: day phases and sound.** Color grades, lights, ambience and music in all four
  phases.
  - Depends on: T151.
  - Accept: labels stay readable; the light count is inside the budget.
- [ ] `Sonnet / Sol` **T170 Frostfjord: guidance.** Two or three hints for the new rule and transport.
  - Depends on: T151.
  - Accept: each appears once and only when it applies.
- [ ] `Opus / Astra` **T171 Frostfjord: balance.** Run the economy simulator and tune prices, slots and passage.
  - Depends on: T151–T170.
  - Accept: passage is reached in the target time and every vehicle is the best choice somewhere.

### Sunstone Canyon

- [ ] `Opus / Astra` **T172 Sunstone Canyon: map and economy plan.** Six towns with names, roles, roads, sites,
  producers and consumers of its eight goods, growth goals and the milestone. Names are original.
  - Depends on: T22.
  - Accept: the economy simulator finds at least three profitable route types and no dead town.
- [ ] `Sonnet / Sol` **T173 Sunstone Canyon: catalog data.** Towns, roads, goods, sites, vehicles and strings in 13
  languages from the plan.
  - Depends on: T172.
  - Accept: the catalog and string validators pass.
- [ ] `Sonnet / Sol` **T174 Sunstone Canyon: terrain.** Red mesas, sand, cacti, dry river and palms.
  - Depends on: T172.
  - Accept: no seams, no pure white, one light direction; four phases checked.
- [ ] `Sonnet / Sol` **T175 Sunstone Canyon: roads and roundabouts.** Road set with bridges and entries in the local
  material.
  - Depends on: T172.
  - Accept: the road-end script passes.
- [ ] `Sonnet / Sol` **T176 Sunstone Canyon: towns 1 and 2.** Pale stone houses with awnings, one landmark each, three
  stages and window glow.
  - Depends on: T172.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T177 Sunstone Canyon: towns 3 and 4.** Pale stone houses with awnings, one landmark each, three
  stages and window glow.
  - Depends on: T172.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T178 Sunstone Canyon: towns 5 and 6.** Pale stone houses with awnings, one landmark each, three
  stages and window glow.
  - Depends on: T172.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T179 Sunstone Canyon: goods art, ceramics and copper ingots.** Real objects on the shared
  pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T180 Sunstone Canyon: goods art, oil and spices.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T181 Sunstone Canyon: goods art, dates and crystals.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T182 Sunstone Canyon: goods art, carpets and solar panels.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T183 Sunstone Canyon: Desert Pickup.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T172.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T184 Sunstone Canyon: Tanker.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T172.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T185 Sunstone Canyon: Mining Truck.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T172.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T186 Sunstone Canyon: Road Train.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T172.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Opus / Astra` **T187 Sunstone Canyon: territory rule.** Heat that doubles the chilled running cost by day. It
  is shown before departure and never changes a quoted trip.
  - Depends on: T172.
  - Accept: tests cover both edges, a reload and offline time.
- [ ] `Opus / Astra` **T188 Sunstone Canyon: off-road shortcuts for the pickup only.** Rules, routes, drawing and
  refusal reasons.
  - Depends on: T172.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Opus / Astra` **T189 Sunstone Canyon: main-road limit and three trailers of the road train.** Rules, routes,
  drawing and refusal reasons.
  - Depends on: T172.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Sonnet / Sol` **T190 Sunstone Canyon: day phases and sound.** Color grades, lights, ambience and music in all
  four phases.
  - Depends on: T172.
  - Accept: labels stay readable; the light count is inside the budget.
- [ ] `Sonnet / Sol` **T191 Sunstone Canyon: guidance.** Two or three hints for the new rule and transport.
  - Depends on: T172.
  - Accept: each appears once and only when it applies.
- [ ] `Opus / Astra` **T192 Sunstone Canyon: balance.** Run the economy simulator and tune prices, slots and passage.
  - Depends on: T172–T191.
  - Accept: passage is reached in the target time and every vehicle is the best choice somewhere.

### Emerald Delta

- [ ] `Opus / Astra` **T193 Emerald Delta: map and economy plan.** Six towns with names, roles, roads, sites,
  producers and consumers of its eight goods, growth goals and the milestone. Names are original.
  - Depends on: T24.
  - Accept: the economy simulator finds at least three profitable route types and no dead town.
- [ ] `Sonnet / Sol` **T194 Emerald Delta: catalog data.** Towns, roads, goods, sites, vehicles and strings in 13
  languages from the plan.
  - Depends on: T193.
  - Accept: the catalog and string validators pass.
- [ ] `Sonnet / Sol` **T195 Emerald Delta: terrain.** Jungle islands, lagoons, reefs and palms.
  - Depends on: T193.
  - Accept: no seams, no pure white, one light direction; four phases checked.
- [ ] `Sonnet / Sol` **T196 Emerald Delta: roads and roundabouts.** Road set with bridges and entries in the local
  material.
  - Depends on: T193.
  - Accept: the road-end script passes.
- [ ] `Sonnet / Sol` **T197 Emerald Delta: towns 1 and 2.** Stilt houses and pagoda roofs, one landmark each, three
  stages and window glow.
  - Depends on: T193.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T198 Emerald Delta: towns 3 and 4.** Stilt houses and pagoda roofs, one landmark each, three
  stages and window glow.
  - Depends on: T193.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T199 Emerald Delta: towns 5 and 6.** Stilt houses and pagoda roofs, one landmark each, three
  stages and window glow.
  - Depends on: T193.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T200 Emerald Delta: goods art, rice and bananas.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T201 Emerald Delta: goods art, coconuts and tea.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T202 Emerald Delta: goods art, silk and bamboo.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T203 Emerald Delta: goods art, pearls and lanterns.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T204 Emerald Delta: Cargo Tuk-tuk.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T193.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T205 Emerald Delta: River Barge.** Art in eight directions or the needed headings, shop
  picture, tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T193.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T206 Emerald Delta: Seaplane.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T193.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T207 Emerald Delta: Cargo Ship.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T193.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Opus / Astra` **T208 Emerald Delta: territory rule.** Ferries with a timetable and limited bridges. It is shown
  before departure and never changes a quoted trip.
  - Depends on: T193.
  - Accept: tests cover both edges, a reload and offline time.
- [ ] `Opus / Astra` **T209 Emerald Delta: channels and ports with water routes.** Rules, routes, drawing and refusal
  reasons.
  - Depends on: T193.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Opus / Astra` **T210 Emerald Delta: seaplane landing on open water.** Rules, routes, drawing and refusal
  reasons.
  - Depends on: T193.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Sonnet / Sol` **T211 Emerald Delta: day phases and sound.** Color grades, lights, ambience and music in all
  four phases.
  - Depends on: T193.
  - Accept: labels stay readable; the light count is inside the budget.
- [ ] `Sonnet / Sol` **T212 Emerald Delta: guidance.** Two or three hints for the new rule and transport.
  - Depends on: T193.
  - Accept: each appears once and only when it applies.
- [ ] `Opus / Astra` **T213 Emerald Delta: balance.** Run the economy simulator and tune prices, slots and passage.
  - Depends on: T193–T212.
  - Accept: passage is reached in the target time and every vehicle is the best choice somewhere.

### Metro Bay

- [ ] `Opus / Astra` **T214 Metro Bay: map and economy plan.** Six towns with names, roles, roads, sites, producers
  and consumers of its eight goods, growth goals and the milestone. Names are original.
  - Depends on: T25.
  - Accept: the economy simulator finds at least three profitable route types and no dead town.
- [ ] `Sonnet / Sol` **T215 Metro Bay: catalog data.** Towns, roads, goods, sites, vehicles and strings in 13
  languages from the plan.
  - Depends on: T214.
  - Accept: the catalog and string validators pass.
- [ ] `Sonnet / Sol` **T216 Metro Bay: terrain.** Islands, bridges, parks and quays around the bay.
  - Depends on: T214.
  - Accept: no seams, no pure white, one light direction; four phases checked.
- [ ] `Sonnet / Sol` **T217 Metro Bay: roads and roundabouts.** Road set with bridges and entries in the local
  material.
  - Depends on: T214.
  - Accept: the road-end script passes.
- [ ] `Sonnet / Sol` **T218 Metro Bay: towns 1 and 2.** Glass towers with roof gardens, one landmark each, three
  stages and window glow.
  - Depends on: T214.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T219 Metro Bay: towns 3 and 4.** Glass towers with roof gardens, one landmark each, three
  stages and window glow.
  - Depends on: T214.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T220 Metro Bay: towns 5 and 6.** Glass towers with roof gardens, one landmark each, three
  stages and window glow.
  - Depends on: T214.
  - Accept: each town is known by its outline at the farthest zoom.
- [ ] `Sonnet / Sol` **T221 Metro Bay: goods art, glass and machine parts.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T222 Metro Bay: goods art, electronics and medicine.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T223 Metro Bay: goods art, robots and sofas.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T224 Metro Bay: goods art, batteries and clothing.** Real objects on the shared pallet.
  - Depends on: T04.
  - Accept: told apart at 40 dp; license or source recorded.
- [ ] `Sonnet / Sol` **T225 Metro Bay: Autonomous Pod.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T214.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T226 Metro Bay: Cargo Drone.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T214.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T227 Metro Bay: Cargo Tram.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T214.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Sonnet / Sol` **T228 Metro Bay: Cargo Plane.** Art in eight directions or the needed headings, shop picture,
  tint mask, sound, data and its special rule from GDD section 5.
  - Depends on: T214.
  - Accept: bought, loaded, moved and restored; the special rule has a test.
- [ ] `Opus / Astra` **T229 Metro Bay: territory rule.** Rush hours at dawn and dusk. It is shown before departure and
  never changes a quoted trip.
  - Depends on: T214.
  - Accept: tests cover both edges, a reload and offline time.
- [ ] `Opus / Astra` **T230 Metro Bay: tram tracks that ignore rush hour.** Rules, routes, drawing and refusal
  reasons.
  - Depends on: T214.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Opus / Astra` **T231 Metro Bay: airfields and flights between territories.** Rules, routes, drawing and refusal
  reasons.
  - Depends on: T214.
  - Accept: goods are conserved over the whole chain with trucks on both ends.
- [ ] `Sonnet / Sol` **T232 Metro Bay: day phases and sound.** Color grades, lights, ambience and music in all four
  phases.
  - Depends on: T214.
  - Accept: labels stay readable; the light count is inside the budget.
- [ ] `Sonnet / Sol` **T233 Metro Bay: guidance.** Two or three hints for the new rule and transport.
  - Depends on: T214.
  - Accept: each appears once and only when it applies.
- [ ] `Opus / Astra` **T234 Metro Bay: balance.** Run the economy simulator and tune prices, slots and passage.
  - Depends on: T214–T233.
  - Accept: passage is reached in the target time and every vehicle is the best choice somewhere.

## Release parts

- [ ] `Sonnet / Sol` **T235 Translation check: Simplified Chinese.** Read all rows beside English and the screen where
  they appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T236 Translation check: Spanish.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T237 Translation check: Brazilian Portuguese.** Read all rows beside English and the screen
  where they appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T238 Translation check: German.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T239 Translation check: French.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T240 Translation check: Italian.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T241 Translation check: Polish.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T242 Translation check: Russian.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T243 Translation check: Turkish.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T244 Translation check: Japanese.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T245 Translation check: Korean.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Sonnet / Sol` **T246 Translation check: Indonesian.** Read all rows beside English and the screen where they
  appear; fix terms, tone, wrong meaning and length. This is not a native review; that stays in T31.
  - Depends on: T26, T27.
  - Accept: the validator passes and captures of every screen show no clipped text.
- [ ] `Opus / Astra` **T247 Brand and icon.** Name, mark and adaptive icon that follow the art of GDD section 9.
  - Depends on: T05.
  - Accept: readable at 48 px, in a circle and a square, and as a one-color notification mark.
- [ ] `Sonnet / Sol` **T248 Store page.** Title, short and full text in 13 languages, feature graphic and eight
  captures. Only working features.
  - Depends on: T31.
  - Accept: files are in the repository; nothing is published.
- [ ] `Sonnet / Sol` **T249 Privacy text and data answers.** The game is offline without ads or accounts. State what
  the notification and backup settings do.
  - Depends on: nothing.
  - Accept: the text matches the merged manifest.
- [ ] `Sonnet / Sol` **T250 Cloud backup of saves.** Decide between Android auto backup and none, and write it in the
  privacy text.
  - Depends on: T09.
  - Accept: a restored save loads or is refused with the recovery screen.
- [ ] `Opus / Astra` **T251 Performance budget.** Measure frame time, draw calls, memory and allocation with 40
  vehicles in the editor and a development build.
  - Depends on: T05, T13.
  - Accept: numbers and limits are in the GDD; device numbers are marked as not measured until a phone run.
- [ ] `Sonnet / Sol` **T252 Download size.** Atlas sizes, compression, unused modules and fonts.
  - Depends on: T29.
  - Accept: a size report per category and a limit in the GDD.
- [ ] `Sonnet / Sol` **T253 Long play test.** Simulate one year with all territories, reloading every simulated day.
  - Depends on: T26.
  - Accept: state equals an uninterrupted run and the save stays under its size limit.
- [ ] `Sonnet / Sol` **T254 Crash and log review.** A release build writes no debug text and never shows an exception
  to the player.
  - Depends on: nothing.
  - Accept: a script checks for unguarded logs.
- [ ] `Sonnet / Sol` **T255 Release checklist.** Order of version, tests, content validators, bundle, captures and
  texts.
  - Depends on: T31.
  - Accept: one page in the GDD or a tool; every step is a command.
- [ ] `Owner` **T257 Phone check.** Decision of 29 December 2026: the owner skips phone checks for now, so tasks close on
  editor and test evidence, and their device checks collect here.
  - Depends on: T02, T05.
  - Accept: on an Android phone, both landscape rotations keep controls clear of the cutout (T02), the map holds 60 fps
    (T05), drag and pinch feel right (T03), and no glyph is missing (T29).
- [ ] `Owner` **T256 Publish on Google Play.** Developer account, signing key, console forms and the final button.
  - Depends on: T31.
  - Accept: the release is available to the chosen testers.
