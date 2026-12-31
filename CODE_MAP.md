# CODE_MAP — RD_Transport

Purpose: index of project code and assets. See `AGENTS.md` for working rules, `docs/GDD.md` for design, and
`docs/Tasks.md` for tasks. Paths are relative to `Assets/_Project`.

## Runtime

### Core (`Runtime/Core`, `RDTransport.Core`): Unity-free data and rules
- `Region.cs`
  - `Town`, `Road`, `TruckType`, `Contract` — authored catalog records.
  - `CargoClass` — dry or chilled freight.
  - `Route` — stops, time, and cost of a path.
  - `Region` — towns, roads, vehicles, contracts, and deterministic route search.
- `RegionCatalog.cs` ? `RegionCatalog` and its authoring records, stable keys, legacy indices, and road connectivity validation.
- `TownStock.cs` — `Production`, `TownStock`, whole pallets a town makes, up to a cap.
- `TownDemand.cs` — `Consumption`, `TownDemand`, `PriceStep`, price steps, floor, sales, and recovery.
- `CargoHold.cs` — `LoadResult`, `CargoLot`, `CargoHold`, mixed loads, stops, and unsold goods on board.
- `TradeCatalog.cs` — `Good`, `Supply`, `Demand`, `TradeCatalog`, goods, producers, and buyers of Alder Coast.
- `DayClock.cs` — `DayPhase`, `DayClock`, time of day, phases, and the light blend.
- `IsExternalInit.cs` — `IsExternalInit`, compiler support for records.

### Application (`Runtime/Application`, `RDTransport.Application`): simulation and use cases
- `CompanySnapshot.cs`
  - `OrderStatus`, `LineStatus` — order and line states.
  - `StockSnapshot`, `DemandSnapshot`, `CargoSnapshot` — saved town stock, demand, and traded pallets.
  - `CompanySnapshot`, `TruckSnapshot`, `LineSnapshot` — serializable company state, save format 6.
- `DispatchSession.cs`
  - `DispatchQuote` — route, arrival, cost, and payout of a trip.
  - `DispatchSession` — contracts, trade, purchases, upgrades, depots, dispatch, lines, and arrivals.
- `TownMarkets.cs` — `TownMarkets`, live stock and demand of all towns and their saved form.
- `TradePlan.cs` — `TradePlan`, `TradeStop`, `StopPlan`, `TradeSale`, preview and result of a trade trip.
- `SimulationClock.cs` — `SimulationClock`, turns frame time into simulation ticks and drops long gaps.
- `UpgradeRules.cs`
  - `DepotUpgrade`, `TruckUpgrade`, `DepotLevels`, `TruckLevels`, `UpgradeOffer` — upgrade kinds, levels, and offers.
  - `UpgradeRules` — capacity, speed, cost, and storage formulas.
- `ContractBoard.cs` — deterministic renewable offers and their saved terms.
- `CompanySaveRules.cs` — `CompanySaveRules`, upgrades of formats 1–5 and snapshot validation.

### Infrastructure (`Runtime/Infrastructure`, `RDTransport.Infrastructure`)
- `CompanySave.cs` — `CompanySave`, loads, migrates, validates, and writes the company through `RD.Save`.
- `RegionCatalogAsset.cs` ? `RegionCatalogAsset`, loads the Alder Coast catalog from `Settings/Resources/AlderCoastCatalog.json`.

### UI (`Runtime/UI`, `RDTransport.UI`): UI Toolkit views
- `DispatchScreen.cs` — `DispatchScreen`, composes the screen and refreshes its parts.
- `DispatchTopBar.cs` — `DispatchTopBar`, cash, clock, speed, theme, and save status.
- `DispatchTheme.cs` — `ThemeChoice`, `DispatchTheme`, light, dark, and automatic color sets.
- `DispatchMap.cs` — `DispatchMap`, the map picture per day phase, routes, town tags, and moving vehicles.
- `MapViewport.cs` — `MapViewport`, pan, zoom, inertia, and limits without UI elements.
- `MapGestures.cs` — `MapGestures`, drag, pinch, wheel, tap, and double tap on the map.
- `RoadMap.cs` — `RoadMap`, road center lines and headings of a territory.
- `DispatchContractPanel.cs` — `DispatchContractPanel`, contract list, details, and dispatch.
- `DispatchTradePanel.cs` — `DispatchTradePanel`, the loading page: goods, slots, stops, and trip result.
- `DispatchNetworkPanel.cs` — `DispatchNetworkPanel`, depots and regular lines.
- `DispatchUpgradePanel.cs` — `DispatchUpgradePanel`, depot and vehicle upgrades.
- `DispatchFleetStrip.cs` — `DispatchFleetStrip`, owned vehicle cards.
- `TruckShop.cs` — `TruckShop`, all truck models with pictures and figures.
- `DispatchArt.cs` — `DispatchArt`, picks sprites for vehicles and goods.
- `SpriteCell.cs` — `SpriteCell`, one frame of a sprite sheet.
- `DispatchUi.cs` — `Ui`, `ProgressBar`, `DispatchToasts`, shared element helpers.

### Bootstrap (`Runtime/Bootstrap`, `RDTransport.Bootstrap`)
- `DispatchBootstrap.cs` — `DispatchBootstrap`, startup, composition, clock, and save queue.

### Editor (`Editor`, `RDTransport.Editor`)
- `AndroidBuild.cs` — `AndroidBuild`, builds the APK from the menu or in batch mode.
- `ThemeColorAudit.cs` — `ThemeColorAudit`, finds interface colors outside the theme variables.

## Tests

### EditMode (`Tests/EditMode`)
- `DispatchTests.cs` — `DispatchTests`, build scene, routes, settlement, deadlines, and rejected actions.
- `NetworkDispatchTests.cs` — `NetworkDispatchTests`, depots, transfers, reservations, and lines.
- `ColdFreightTests.cs` — `ColdFreightTests`, chilled freight and cold storage.
- `SimulationClockTests.cs` — `SimulationClockTests`, speed, frame rate, and long frames.
- `DayClockTests.cs` — `DayClockTests`, phase boundaries and the light blend.
- `ProjectIdentityTests.cs` — `ProjectIdentityTests`, company name, package, and orientation settings.
- `ThemeColorAuditTests.cs` — `ThemeColorAuditTests`, the color audit and its findings.
- `TradeTests.cs` — `TradeTests`, trade trips, forecasts, unsold goods, and damaged trade data.
- `BalanceTests.cs` — `BalanceTests`, profit report of every truck on every route, and its limits.
- `TownMarketTests.cs` — `TownMarketTests`, stock cap, pallet conservation, price floor, and recovery.
- `CargoHoldTests.cs` — `CargoHoldTests`, partial loads, rejected loads, stops, and conservation.
- `TruckTypeTests.cs` — `TruckTypeTests`, model figures, fleet limit, and trips of every model.
- `UpgradeTests.cs` — `UpgradeTests`, upgrade prices, limits, and effects.

### PlayMode (`Tests/PlayMode`)
- `DispatchQuitTests.cs` — `DispatchQuitTests`, leaving the game when saving fails.
- `SafeAreaPaddingTests.cs` — `SafeAreaPaddingTests`, padding for display cutouts.
- `SaveFormatTests.cs` — `SaveFormatTests`, formats 1–4 with an active trip, format 5 migration, and format 6 round trips.
- `CompanySaveTests.cs` — `CompanySaveTests`, round trips, writes on suspend, and format 1.
- `ColdFreightSaveTests.cs` — `ColdFreightSaveTests`, cold lines after reload and format 2.
- `UpgradeSaveTests.cs` — `UpgradeSaveTests`, upgrades after reload and format 3.
- `DispatchArtTests.cs` — `DispatchArtTests`, art textures resolve on the screen.
- `DispatchViewTests.cs` — `DispatchViewTests`, town taps, map drags, themes, contrast, and the shop.
- `MapViewportTests.cs` — `MapViewportTests`, limits, zoom, focus, inertia, and resize.
- `DispatchScreenshotTests.cs` — `DispatchScreenshotTests`, screenshots for visual review. Local only, excluded from Git.

## Assets
- `Scenes/Dispatch.unity` — the playable prototype.
- `UI/Dispatch.uss` — all interface styles.
- `UI/Resources/DispatchTheme.tss` — runtime theme.
- `UI/Fonts` — Barlow and Barlow Condensed, SIL Open Font License.
- `Art/Icons/Lucide` — interface icons, ISC license.
- `Art/Maps`, `Art/Vehicles`, `Art/Goods`, `Art/Icons/Project` — own renders and icons, made with `Tools/MapRenderer`.
- `UI/Resources/Maps` — road center lines exported with each map.
- `Art/Kenney/PixelVehicles`, `Art/Kenney/TinyCity`, `Art/Kenney/TinyFactory` — earlier pixel art, CC0. No longer used.
- `Localization/Strings.csv` — interface text in 13 languages. The game does not read it yet (T27).

## Outside `_Project`
- `Tools/MapRenderer` — three.js source of the map, vehicle, and goods renders. See its README.
- `Assets/UnityTemplates`, `Assets/RD` — linked read-only modules, listed in `UnityTemplates.txt`.
- `Assets/Settings`, `Packages`, `ProjectSettings` — render pipeline, packages, and project settings.
