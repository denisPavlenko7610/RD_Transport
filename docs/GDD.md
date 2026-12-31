# RD_Transport — Game Design Document

**Product:** a 2D logistics tycoon for Android phones, played in landscape, offline, single player.
**Status:** the design below is the target. Section 2 lists what the current build does. Prices, capacities, and timings
marked *start value* are tuning inputs that need a playtest. Work is ordered in [Tasks.md](Tasks.md).

## 1. Vision

Start with one van in a small harbor. Load goods in towns, fill every truck well, deliver, and reinvest in vehicles,
depots, lines, and new towns. When a territory runs smoothly, buy passage to the next one, which looks and plays
differently. The company keeps working while the app is closed.

The genre reference is *Logis Tycoon Evolution*: collecting freight from towns, working out what still fits, buying
better trucks, and expanding across a map. The reference page this document used to cite no longer exists, so claims
about that game come from the project owner's description. All names, maps, art, text, and balance here are original.

### What makes this game its own

1. **Towns grow from what you bring.** Each town wants specific goods for its next stage. Deliver them and it visibly
   grows from village to town to city, with new buildings, more stock, and new goods.
2. **The time of day matters.** Dawn, day, dusk, and night change demand and road conditions as well as the light.
   Seafood sells best at dawn, and night roads are faster and quieter.
3. **Loading is the puzzle.** Mixed loads share a limited number of pallet slots, and one trip can serve several stops.
   The player always sees what is left in town, what is on board, and what still fits.
4. **Territories stay connected.** An earlier territory keeps earning and exports goods that the next one needs.

## 2. Current build

The playable prototype is `Assets/_Project/Scenes/Dispatch.unity`. It has:

- One fixed map with six towns, nine roads, sixteen authored contracts, renewable offers, and eight truck models in a shop.
- A rendered Alder Coast map with pan, zoom, moving trucks in 16 directions, and four blended day phases.
- Light, dark, and automatic interface themes.
- Manual dispatch, a return-leg preview, two depots, transfers, cold storage, regular lines, and six upgrade tracks.
- A 64-bit simulation clock at one game minute per two real seconds, with pause, 1×, and 2×.
- A versioned local save (format 6, reads 1–5) that restores active trips, lines, reservations, upgrades, town stock, demand,
  and traded cargo.
- Free trade on the Trade page: town stock, partial and mixed loads, demand prices, and unsold goods on board.
- English text only, written in code.
- A landscape layout that still follows desktop proportions. The clock stops when the game closes.

An authored offer's acceptance window closes at its deadline. A late delivery of an accepted order pays half. Road cost is charged at dispatch and payout settles once at arrival. Each
order travels as one unit. A depot processes one order every three game minutes for a $20 fee. The first depot upgrade
levels are defined in `UpgradeRules`, and prices in `DispatchSession`.

Each origin town has one renewable offer alongside its authored contracts. Renewable freight comes from the
origin's dry goods that another town buys. Each shipment is one pallet of dedicated contract cargo and pays the
destination's full market price plus a $40–$60 bonus. Offers refresh at midnight and accepting one immediately
opens a replacement. Each order pays in full for delivery within 24 game hours of issue. Accepted orders retain
their cargo, destination, payout and deadline until delivery.
The company seed, simulation tick and order ID determine the offer. Save format 6 stores the seed and when each
offer was issued so that reloading and advancing the same simulation ticks produce the same board.

Not built yet: free trade on lines, gameplay effects of the day phases, offline progress, territories,
founding towns, paint, and vehicles of the other territories.

## 3. Player loop

1. Look over the map. Badges show towns with stock waiting, idle vehicles, and growth goals that are close.
2. Tap a town, choose a vehicle, and load goods until the truck is full or the stock runs out.
3. Set one or more stops. The preview shows arrival, cost, income, and unsold remainder.
4. Send the truck. Watch it drive on the map, or start another load.
5. Turn a good trip into a regular line.
6. Spend earnings on a vehicle, an upgrade, a depot, a town, or the next territory.
7. Leave. On return, a summary shows what the company did.

A useful action should take under 30 seconds. A session should feel complete in 3–10 minutes.

**First 10 minutes:** load the van in Alder Quay, sell in North Weir, and bring grain back. Hit the van's limit on a
larger stock, buy the reefer or box truck, and set up the first line. See the first dusk and night. Close the app and
return to earnings.

## 4. Goods, stock, and loading

Every town has a stock of the goods it produces and a demand for goods it consumes. Both are whole pallets.

- **Stock** grows at a fixed rate up to a cap. Taking goods lowers it at once. When stock is full, production waits.
- **Demand** is how many pallets a town still buys at full price. After it is met, the price steps down for each extra
  pallet, to a floor of 40% (*start value*). Demand recovers with time. Each pallet's price rounds down. Sales at the
  floor price do not delay the recovery further.
- **Capacity** is the vehicle's pallet slots. One pallet uses one slot, except heavy goods.
- **Amount to load** is limited by the smallest of stock left, free slots, and the player's choice. Fill takes the
  largest amount allowed. The stepper changes it by one.
- **Several stops** are allowed. The player adds, orders, and removes stops and assigns pallets to each one. The page
  shows the free slots after each stop. A town can be a stop once per trip, and the start town cannot. The whole trip is paid
  at departure, with one fixed cost. The vehicle sells at each stop and drives on at once. Goods that waited on board go to
  the first stop that buys them.
- **Remainder** is always explicit: left in town, loaded, free, and unsold at the destination.

Loading reserves the goods in one transaction, before the vehicle leaves. If any check fails, stock, cash, and cargo
stay unchanged. Goods that do not sell stay on board and can go to another town.
Before loading, each good shows how many pallets sell at the best price, what the next ones pay, and the lowest price
for a full vehicle.
The price shown before departure counts vehicles that arrive earlier. A vehicle sent later can still change it.

**Example.** Alder Quay holds 18 pallets of imports. A box truck has 14 slots and already carries 4 pallets of tools.
Filling with imports loads 10, leaves 8 in town, and leaves no free slot.

Each territory produces eight goods that no other territory makes. That gives 40 goods in total.

| Territory | Unique goods | Handling |
|---|---|---|
| Alder Coast | Packaged imports, grain, tools, paper, salt, seafood, dairy, fresh produce | Seafood, dairy, produce: chilled |
| Frostfjord | Lumber, wool, berries, skis, iron ore, ice blocks, herring barrels, stoves | Berries, ice, herring: chilled; ore: heavy |
| Sunstone Canyon | Ceramics, copper ingots, oil, spices, dates, crystals, carpets, solar panels | Oil: liquid; copper: heavy; ceramics, crystals, solar panels: fragile |
| Emerald Delta | Rice, bananas, coconuts, tea, silk, bamboo, pearls, lanterns | Bananas: chilled; lanterns: fragile |
| Metro Bay | Glass, machine parts, electronics, medicine, robots, sofas, batteries, clothing | Medicine: chilled; glass, electronics: fragile; machine parts: heavy |

Alder Coast towns make these goods. Every pair of towns has dry goods to carry both ways. The amounts are *start values*:
large is a pallet every 2 minutes up to 40, medium every 4 up to 24, and small every 6 up to 16.

| Town | Makes |
|---|---|
| Alder Quay | Imports and seafood (large) |
| North Weir | Grain (large), paper and dairy (small) |
| Ridge Junction | Produce (large), grain and tools (medium) |
| Foxbridge | Paper (large), tools (medium), produce (small) |
| Slateford | Tools and salt (large), dairy (small) |
| Saltmere | Salt (large), grain and seafood (small) |

A town buys the goods it does not make, with one of three demands (*start values*). Bulk pays full price for 20 pallets and
then 2% less for each more. Regular does so for 10 pallets and 4%, niche for 5 pallets and 8%.

Towns in a territory buy local goods from the start. Goods from other territories arrive through exports (section 6), sell
for more, and are needed for the last growth stage of a town. A heavy pallet uses two slots, except in a vehicle built
for heavy loads.

Chilled goods need a refrigerated vehicle and cold storage at a depot. Fragile goods lose part of their price on rough
roads unless the vehicle has the suspension upgrade. Liquids need a tanker.

**Contracts** sit on top of free trade. They ask for an amount of one good by a deadline and pay a bonus. Several trips
may fill one contract.

## 5. Vehicles

A vehicle belongs to one territory and carries one trip at a time. The player may own several of one model, up to 12
vehicles per territory (*start value*). The first Coastal Van is granted at the start. Buying another vehicle of
a model costs its base price plus 25% of that price for every previous purchase of the same model, rounded up
to a whole dollar. The shop shows the next purchase price, a large sprite,
slots, speed, running cost, and which goods it can carry. Each territory sells its own models. There are 24 in total.
All prices, slots, and roles are *start values*.

| Territory | Vehicle | Slots | Price | Role |
|---|---|---:|---:|---|
| Alder Coast | Coastal Van | 6 | $250 | Small, quick loads |
| | Reefer | 12 | $560 | Chilled goods |
| | Box Truck | 14 | $850 | First bulk vehicle |
| | Electric Truck | 10 | $1,400 | Low cost, quiet at night |
| | Semi Trailer | 26 | $3,200 | Long dry routes |
| | Express Van | 5 | $420 | The fastest truck, for tight deadlines |
| | Flatbed Truck | 18 | $1,250 | Heavy dry loads, slow |
| | Reefer Semi | 22 | $2,600 | Large chilled loads |
| Frostfjord | Snowcat | 8 | $2,900 | Ignores snowfall; chilled |
| | Logging Truck | 22 | $3,900 | Lumber and ore, heavy |
| | Container Truck | 32 | $4,800 | Feeds stations and ports |
| | Freight Train | 80 | $18,000 | Fixed line between stations |
| Sunstone Canyon | Desert Pickup | 5 | $4,200 | Leaves the road for shortcuts; chilled |
| | Tanker | 18 | $7,600 | Oil only |
| | Mining Truck | 40 | $14,000 | Copper and ore, heavy, slow |
| | Road Train | 72 | $26,000 | Three trailers, main roads only |
| Emerald Delta | Cargo Tuk-tuk | 4 | $6,000 | Fast inside towns; chilled |
| | River Barge | 60 | $24,000 | Cheap and slow on channels |
| | Seaplane | 12 | $38,000 | Lands on any open water |
| | Cargo Ship | 120 | $75,000 | Slow bulk between ports |
| Metro Bay | Autonomous Pod | 10 | $30,000 | No running cost at night; chilled |
| | Cargo Drone | 2 | $36,000 | Straight line, ignores roads |
| | Cargo Tram | 48 | $90,000 | Ignores rush hour on its track |
| | Cargo Plane | 30 | $160,000 | Between airfields and territories |

Alder Coast models differ in speed and road cost, measured against the Coastal Van (*start values*). No model is better
than another in every figure.

| Vehicle | Speed | Road cost | Fixed cost per trip |
|---|---:|---:|---:|
| Coastal Van | 100% | 100% | — |
| Express Van | 180% | 70% | — |
| Electric Truck | 105% | 50% | — |
| Reefer | 95% | 100% | $20 |
| Box Truck | 90% | 115% | — |
| Flatbed Truck | 80% | 105% | — |
| Semi Trailer | 80% | 150% | — |
| Reefer Semi | 80% | 140% | $45 |

- A trip keeps the speed it had at departure. Trips from saves made before these figures keep their arrival.
- Upgrades keep the current tracks: capacity, speed, and running cost. Suspension joins them for fragile goods.
- Paint is cosmetic and free to change between six company colors.
- Trains, ships, and planes need a station, port, or airfield at both ends. Trucks still do the first and last leg.
- There is no fuel or repair chore. Wear and fuel are part of the running cost shown before departure.

## 6. Map, towns, and territories

### Map

The map is larger than the screen. A one-finger drag pans after an 8 dp movement slop; a drag that starts on a panel
does not move the map, and a map drag does not select a town. Two fingers zoom between a territory view and a town view,
and a double tap centers on a town or vehicle. Panning has inertia and stops at the territory edge. A follow button
keeps the camera on a chosen vehicle until the player drags the map. Zoom hides town labels before they overlap, in this
priority order: selected town, alerts, vehicles, then other towns.
Vehicles follow road center lines through roundabouts and keep visual spacing when sharing a road. This rendering does not
change trip timing: vehicles still reach each town at its quoted minute.

### Growing and founding towns

- A town has three stages: village, town, city. A stage needs a listed set of delivered goods. Growth raises stock caps
  and demand and adds one good.
- The player founds towns on prepared sites. A site shows its terrain bonus, price, and road cost before purchase.
  Alder Coast starts with six towns and four sites (*start value*).
- Founding costs cash and a starter delivery of lumber, tools, and produce. The town appears when that delivery arrives.
- A founded town can be renamed. It cannot be removed.

### Territories

Each territory is its own map with its own art, goods, rule, and set of towns. Passage is a one-time purchase that opens
after a milestone. Nothing is reset, and earlier territories keep running.

| # | Territory | Look | New rule | Passage (*start value*) | Milestone |
|---|---|---|---|---:|---|
| 1 | Alder Coast | Green coast, cliffs, firs, turquoise sea | Learn loading, lines, and depots | Start | — |
| 2 | Frostfjord | Snow, dark fjord, red timber houses, long bridge | Snowfall slows roads; rail unlocks | $15,000 | One city on Alder Coast |
| 3 | Sunstone Canyon | Red mesas, cacti, pale stone towns | Heat doubles chilled running cost by day; liquids | $60,000 | 2 active rail lines |
| 4 | Emerald Delta | Jungle islands, lagoons, palms | Bridges and ferries limit roads; ships unlock | $180,000 | 3 cities in total |
| 5 | Metro Bay | Glass towers and islands around a bay | Rush hours at dawn and dusk; air freight | $500,000 | 1 ship line and 5 cities |

Goods move between territories through one export office per territory, on a fixed schedule. This keeps each map a
separate simulation with a single, ordered exchange point.

## 7. Time, day and night, and offline progress

The simulation runs on whole game minutes. At 1×, one game minute takes two real seconds, so a full day takes 48 real
minutes. Speeds are pause, 1×, and 2×. A new company starts on day 1 at 08:00.

| Phase | Hours | Effect (*start values*) |
|---|---|---|
| Dawn | 05:00–08:00 | Seafood and dairy pay 20% more |
| Day | 08:00–18:00 | Normal rules |
| Dusk | 18:00–21:00 | Town demand recovers twice as fast |
| Night | 21:00–05:00 | Roads are 15% faster; towns do not restock |

Light and color blend over 30 game minutes. A trip uses the road speed that applied at its departure, so its quoted
arrival never changes.

**While the app is closed** Android may stop it at any time, so the game does not depend on a background process:

1. On pause or exit, save the snapshot and the UTC time.
2. On return, advance the same simulation by the elapsed time at 1×, up to 8 real hours (*start value*).
3. Trips in progress finish, lines keep running, and towns restock. The game never accepts contracts, buys anything, or
   founds towns for the player.
4. Contract deadlines pause while the app is closed, so leaving never causes a penalty.
5. Show a summary with income, costs, deliveries, and anything that stopped, with its reason.

If the device clock moved backward, credit zero time. If it moved far forward, the cap limits the gain. Optional local
notifications report a finished long trip or a stopped line. Ask for notification permission only when the player turns
them on.

## 8. Economy

- One currency, whole amounts. Income comes from selling goods, contract bonuses, and exports.
- Costs are road legs, depot handling, and vehicle running cost. All appear before departure, including empty legs.
- Early purchases should arrive every few minutes, then every session. A territory's passage should cost roughly three
  times its most expensive ordinary purchase.
- If the player owns a vehicle, has less cash than the cheapest trip, and has nothing in transit, one local
  delivery is offered with the road cost and trip premium prepaid. The cheapest trip compatible with the idle fleet's assigned lines is
  selected, with ties resolved by fleet order and then destination ID. It pays $100 once on arrival. The delivery
  leaves existing cargo aboard without selling it.
- On Alder Coast, back-and-forth trade earns money for every truck on every route. Every other truck beats all cheaper
  trucks on at least one route, and no truck or route is best everywhere. `BalanceTests` checks this.
- Keep the round-trip lesson from the prototype: an outward load alone earns a little, and a good return load earns
  clearly more.

There are no ads or purchases in the current scope.

## 9. Art direction

The game is **2D**. The camera is orthographic and the world consists of sprites. There is no 3D scene at runtime.

- **Look:** a hand-built miniature with rich natural color, layered cliffs, foam at the shore, soft shadows, and
  believable materials. It keeps the cheerful shapes of the approved first concept and moves closer to real objects.
- **View:** one fixed angle, looking down at 45°. Sprites may be painted or pre-rendered from 3D sources. All use that
  angle and light from the upper left.
- **Terrain:** one pre-rendered picture per territory and day phase, with terrain, roads, trees, and towns. Roads are
  exported as center lines with it. Vehicles, routes, and labels are drawn above.
- **Scale:** 32 px of the map picture equal one world unit, about 4 m. Trucks are drawn about twice as large as houses to
  stay readable. Sprite cells are square, the pivot is the cell center, and the shadow is part of the sprite.
- **Trees:** each territory has at least two species with several sizes and tints. Alder Coast keeps the firs.
- **Towns:** paved ground, clear roof colors, mid-rise blocks in the center, houses at the edge, and one landmark that
  tells towns apart (crane, silos, water tower, church, factory, salt piles). Each growth stage changes the outline.
- **Vehicles:** 16 directions on the map, plus a large three-quarter sprite for the shop. Paint is a tint mask.
- **Goods:** every good is one sprite of real objects on a wooden pallet. A pallet equals one slot, so the picture explains
  the rule. It must be recognizable at 40 dp without text.
- **Roads:** every town has a paved roundabout with a planted island, and all its roads join it through a flared entry.
  Harbors and depots connect with their own short road. No road ends at a sharp corner or in open ground.
- **Whites:** no large area is pure white. Snow, foam, roofs, and panels use tinted off-whites, so labels stay the brightest
  element.
- **Day and night:** every territory has all four phases. Each phase is a render of the same scene, and the pictures
  cross-fade. Night is dark blue, and towns and headlights are the main light sources. Windows and lamps
  belong to the render, so the map needs no 2D lights at runtime.

The concept canvas is [RD Transport design options](https://claude.ai/artifact/KNG5abe95z7feDoAuhD8vm). It is a visual
target, not a source of rules.

Map, vehicle, and goods art is our own, rendered with `Tools/MapRenderer`. Third-party art: [Lucide](https://lucide.dev) icons (ISC),
and [Barlow](https://fonts.google.com/specimen/Barlow) (SIL OFL 1.1). License notices sit beside each set.

## 10. Interface

Landscape only, in both landscape rotations. Design at 915 × 412 dp (20:9) and check 16:9 and tablets.

- The map fills the screen. Panels cover at most 45% of the width, so the selected town stays visible.
- Keep controls out of display cutouts and gesture areas. Put frequent actions near the left and right thumbs.
- Touch targets are at least 48 dp with 8 dp between them. Body text is at least 14 sp and nothing is below 12 sp.
- The Android back gesture closes the top panel, then asks before leaving the game.
- Offer light, dark, and automatic themes. Automatic uses the light theme at dawn and by day, and the dark theme at dusk
  and night. Both themes share layout and component names and differ only in color variables.
- Do not rely on color alone. Provide reduced motion, separate sound and music volume, and localizable text.

| Screen | Purpose |
|---|---|
| Map | Cash, clock with day phase, speed, vehicles, alerts, and town markers |
| Loading | Town stock, truck slots, remaining space, stops, and trip result |
| Trucks | Owned vehicles, shop, upgrades, and paint |
| Lines | Stops, load rule, interval, next departure, and stop reason |
| Town | Growth goal, demand, stock, depot, and upgrades |
| Territories | Locked and open maps, milestone, price, and what is new there |
| Settings | Theme, language, music, and sound |
| Return summary | Offline earnings, deliveries, and stopped lines |

### Languages

Ship 13 languages: English, Simplified Chinese, Spanish, Brazilian Portuguese, German, French, Italian, Polish, Russian,
Turkish, Japanese, Korean, and Indonesian.

- Text lives in `Assets/_Project/Localization/Strings.csv`, one row per key and one column per locale. The file holds the
  names of goods, vehicles, territories, and the main interface text. The first translations were machine written and need
  a native review before release.
- On first launch, use the device language when it is supported, otherwise English. The choice in Settings wins after that.
- Never build sentences from fragments. Use numbered placeholders, and phrase text so that it needs no plural forms.
- Leave 40% extra width for text. Long labels wrap or shrink to 12 sp, and are never cut.
- Chinese, Japanese, and Korean need fallback fonts. Interface fonts must cover Polish, Turkish, and Cyrillic letters.

## 11. Simulation and saves

- `Core` owns the rules and has no Unity dependency. Rendering, frame rate, and offline catch-up do not change results.
- The same command list and elapsed time must give the same state whether simulated live or in one catch-up.
- Order at one tick: arrivals, unloading and sales, restock, handling, loading, then departures. Ties use stable IDs.
- Every pallet is in exactly one place: town stock, depot, vehicle, or delivered. Reservations count as used space.
- Commands check everything first and then change state. Settlements are recorded by ID and apply once.
- Saves hold catalog IDs and mutable state, one block per territory. Save after purchases, departures, and arrivals, and
  on application pause.
- If saving fails while quitting, offer Retry or let the player exit without the latest changes.
- If a company save cannot be loaded, offer Retry or a confirmed new company; move damaged save files to an archive and
  keep them rather than deleting them.
- New save formats must read formats 1–5. Existing contracts, cash, vehicles, lines, and upgrades move to Alder Coast.
- `RD.Startup`, `RD.SceneFlow`, `RD.Settings`, and `RD.Save` provide boot, scenes, preferences, and storage. Assembly
  boundaries are defined in [AGENTS.md](../AGENTS.md).

**Android budget:** 60 fps with 40 moving vehicles on a mid-range phone, 30 fps as a battery option, under 700 MB of
memory, and an eight-hour catch-up in under two seconds. Load one territory's art at a time. These are targets to
measure on a device.

## 12. Phases and exit conditions

| Phase | Scope | Exit condition |
|---|---|---|
| 1. Phone foundation | Android landscape layout, pan and zoom, new Alder Coast art | A new player finds a town, loads, and sends a truck by touch without help |
| 2. Goods and loading | Stock, demand, partial loads, several stops, goods art | Players can say how much is left in town and in the truck before sending |
| 3. Living world | Day phases, offline progress, return summary | Live and offline runs of equal length give the same result |
| 4. Fleet and towns | New trucks, shop, paint, town growth, founding | Two playtesters choose different fleets and can explain why |
| 5. Territories | Passage, Frostfjord with rail, exports | Players keep Alder Coast running after moving on |
| 6. More territories | Canyon, Delta, Metro Bay, ships, planes | Each territory changes how players plan, not only how it looks |

Multiplayer, live services, and monetization are outside the current scope.