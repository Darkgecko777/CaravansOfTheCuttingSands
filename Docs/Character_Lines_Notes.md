# Caravans: character flavour lines

Pitch D, rivals dropped. 67 locals, one speaker per place and screen. Source of truth is `caravans_character_lines.json`; this file is the readable copy. Checked by `validate_character_lines.py` (all hard checks pass). Repo read at HEAD `93eac09`, read only.

Voice: casual counter talk. Practical, specific to the place and its trade, sometimes helpful (water, prices, weather, mounts). No zingers, aphorisms, clever twists or riddles. This overrides the Voice Guide's harsh and terse register for these lines only. The banned words, Earth-isms and no-dash rule still apply.

## Selection rule

When the player opens a speaker's screen (Market, Tavern, Gates, Stables, or the House hall at Kharûn):

1. **First visit.** If the character's seen flag is false, say the intro and set the flag. The intro never repeats.
2. **Candidates.** Later visits: gather the character's personal line, the character's own state lines whose `when` passes, and the lines of each pool in the character's `pools` list whose `when` passes (plain pool lines have no `when`).
3. **No repeat.** Drop the last 3 line ids this character showed (no-repeat memory). If that empties the set, drop only the last 1.
4. **Weights.** Personal line 2, character state line 3, pool state line 3, plain pool line 1. State lines are weighted up so the weather and the day part are noticed when they apply.
5. **Pick.** Weighted random from what's left. One line per visit to the screen. Do not re-roll while the player stays on the screen; re-roll when they leave and come back.
6. **Conditions.** Every key in `when` must pass (AND). A list value passes if the current value is any one of the list (OR). Min and Max keys are inclusive.

**Venue line.** Gesh's dusk line is a venue line (`venues` in the JSON): at dusk it joins the candidates of whichever Kharûn tavern panel is open, at the state weight, with Gesh as speaker. It is not a chart character, so it has no intro and no seen flag. The no-repeat memory is kept per panel.

Kharûn Tavern has two speakers (Tamsa at the leaf rack, Tolm at the hire board). Show the one whose panel is open. Each has its own seen flag and its own memory. Tavern keepers show the role only ("Tavern keeper") as speaker. Everyone else shows the chart name.

## Counts

| Kind | Lines | What it is |
|---|---|---|
| intro | 67 | One per character, first visit only |
| personal | 22 | One plain repeat for each canon local |
| state | 37 | Character-level lines gated on a hook (month, rank, map pieces, and so on) |
| pool | 81 | Plain repeats by role and place type |
| poolState | 75 | Pooled lines gated on weather, day part, kit, patron, rank, trades, mount, agents, coin, month |
| venue | 1 | Gesh's dusk line at the Kharûn tavern corner bench (not a chart character) |
| **Total** | **283** | |

Characters: 67 (22 canon locals with a personal line, 45 placeholders). By screen:

| Screen | Characters |
|---|---|
| house | 1 |
| market | 20 |
| tavern | 19 |
| leafrack | 1 |
| hireboard | 1 |
| gates | 20 |
| stables | 5 |

Pools:

| Pool | Used by | Lines |
|---|---|---|
| `market.city` | 5 | 8 |
| `market.village` | 9 | 8 |
| `market.post` | 6 | 8 |
| `market.state` | 20 | 20 |
| `tavern.city` | 4 | 7 |
| `tavern.village` | 9 | 7 |
| `tavern.post` | 6 | 7 |
| `tavern.state` | 19 | 26 |
| `gates.city` | 5 | 7 |
| `gates.village` | 7 | 7 |
| `gates.post` | 6 | 7 |
| `gates.state` | 20 | 18 |
| `stables.city` | 5 | 10 |
| `stables.state` | 5 | 11 |
| `gates.shore` | 2 | 5 |

Lines a player can meet at one screen (intro excluded), lowest and highest:
7 (`kharun.tavern-hire-board.tolm`) to 36 (`zamath.tavern.lothe`). Conditions cut that down on any one visit.

## New hooks needed

The first four are required to ship. The rest are small. Everything not listed here exists in the repo today (table below).

| # | Hook | Why | Suggested home |
|---|---|---|---|
| 1 | **Per-character seen flag** (new) | Intro plays once. Needs a set of character ids, saved with the run so a reload does not replay intros. | New `HashSet<string>` on `CaravanSession`, written and read in `CaravanSession.Save.cs` and `RunSave.cs` beside `stableId`. Cleared when a new run starts. |
| 2 | **Last-line memory** (new) | No-repeat rule: the last 3 line ids shown, per character. | New `Dictionary<string, Queue<string>>` on `CaravanSession`. Session only, no save change needed. |
| 3 | **Month name** (new) | `month` conditions (Thulor, Morvek, Dravun, Kalvorn). The `Months` array in `WorldClock` is private and only `Date(day)` returns text. | `WorldClock.MonthName(int day)` in `Assets/Scripts/Play/WorldClock.cs`, same `dayOfYear / 30` maths as `Date`. |
| 4 | **Line selector and loader** (new) | Reads this JSON, evaluates `when`, expands tokens, applies the selection rule. | New `CharacterLines` class, JSON copied to `data/config/character_lines.json` and loaded through `GameConfig` like the other configs. |
| 5 | **Mount token helper** (small) | The `{mount}` token. The thrask / duzhu / pincer beast expression is inline at `CaravanSession.TravelEvents.cs` line 49. | One public `MountName()` on `CaravanSession`, called from both places. |
| 6 | **Which speaker is on screen** (new) | Map (`place`, `screen`) to a character id. All 67 are in the JSON (`place` is the `PlaceId` name, `screen` is house, market, tavern, leafrack, hireboard, gates or stables). Kharûn Tavern needs a rule for rack versus board. The `venues` entry (Gesh's dusk line) is added to the candidates of both Kharûn tavern panels. | Lookup inside `CharacterLines`; the tavern rule is a UI choice. |
| 7 | **Speaker panel and portrait lookup** (new, outside this data) | Portrait file names do not follow the character id (for example `tamsa_v1_512.png`). Add a `portrait` field to each character once the art is final. | Left out of the JSON on purpose until the portrait job closes. |

Existing hooks, with file and symbol. Where a line depends on a new hook, its condition is tagged `[new hook]` in the content below.

| Condition key | Status | Symbol | File | Notes |
|---|---|---|---|---|
| `dayPart` | exists | `WorldClock.DayPart(float hour), fed by CaravanSession.Hour` | `Assets/Scripts/Play/WorldClock.cs` | Returns Dawn, Morning, Midday, Afternoon, Dusk, Night. Compare case-insensitively. Not the four-way WorldClock.TavernTime. |
| `weather` | exists | `CaravanSession.WeatherAt(CaravanPoint), enum WeatherKind` | `Assets/Scripts/Play/CaravanSession.cs` | While docked, CaravanPoint is RoadGraph.DockPoint(Dock), so this reads the weather over the town. |
| `month` | new | `WorldClock.MonthName(int day)` | `Assets/Scripts/Play/WorldClock.cs` | The Months array is private and only Date(day) returns text. Add a public MonthName(day) using the same dayOfYear / 30 maths, fed by CaravanSession.Day. |
| `rankMin` | exists | `CaravanSession.GetKharunRank()` | `Assets/Scripts/Play/CaravanSession.cs` | 0 to 10 (data/config/prices.json standingCap 10, 100 points a rank). |
| `rankMax` | exists | `CaravanSession.GetKharunRank()` | `Assets/Scripts/Play/CaravanSession.cs` |  |
| `patron` | exists | `CaravanSession.PatronOf(Dock) compared with CaravanSession.House` | `Assets/Scripts/Play/CaravanSession.cs` | none: PatronOf is null. own: it equals House. other: any other house (the 12% cut applies, see TariffPercent). |
| `tradesMin` | exists | `CaravanSession.RecentTradeCount()` | `Assets/Scripts/Play/CaravanSession.cs` | Counts the last trades kept, capped at 3, across all towns. |
| `tradesMax` | exists | `CaravanSession.RecentTradeCount()` | `Assets/Scripts/Play/CaravanSession.cs` |  |
| `waterLow` | exists | `CaravanSession.WaterSupplyHours < CaravanSession.LowHours` | `Assets/Scripts/Play/CaravanSession.Supplies.cs` |  |
| `foodLow` | exists | `CaravanSession.RationSupplyHours < CaravanSession.LowHours` | `Assets/Scripts/Play/CaravanSession.Supplies.cs` |  |
| `mountTier` | exists | `CaravanSession.MerchantMountTier` | `Assets/Scripts/Play/CaravanSession.Supplies.cs` | 1 thrask, 2 duzhu, 3 pincer beast (same mapping as CaravanSession.TravelEvents.cs line 49). |
| `guardHired` | exists | `CaravanSession.GuardHired` | `Assets/Scripts/Play/CaravanSession.Agents.cs` |  |
| `hagglerHired` | exists | `CaravanSession.HagglerHired` | `Assets/Scripts/Play/CaravanSession.Agents.cs` |  |
| `scoutHired` | exists | `CaravanSession.ScoutHired` | `Assets/Scripts/Play/CaravanSession.Agents.cs` | Declared for completeness; no line uses it yet. |
| `agentsMin` | exists | `CaravanSession.AgentCount` | `Assets/Scripts/Play/CaravanSession.Agents.cs` |  |
| `agentsMax` | exists | `CaravanSession.AgentCount` | `Assets/Scripts/Play/CaravanSession.Agents.cs` |  |
| `ownedMapPiecesMin` | exists | `CaravanSession.OwnedMapPieces` | `Assets/Scripts/Play/CaravanSession.MapPieces.cs` | 0 to 6. |
| `ownedMapPiecesMax` | exists | `CaravanSession.OwnedMapPieces` | `Assets/Scripts/Play/CaravanSession.MapPieces.cs` |  |
| `coinMin` | exists | `CaravanSession.Coin` | `Assets/Scripts/Play/CaravanSession.cs` |  |
| `coinMax` | exists | `CaravanSession.Coin` | `Assets/Scripts/Play/CaravanSession.cs` |  |

Tokens:

| Token | Status | Symbol | Notes |
|---|---|---|---|
| `{rank}` | exists | `CaravanSession.GetKharunRank()` |  |
| `{owned}` | exists | `CaravanSession.OwnedMapPieces` |  |
| `{house}` | exists | `CaravanSession.HouseName(PatronOf(Dock).Value)` | Only valid in lines whose condition has patron own or other. |
| `{mount}` | exists, needs a helper | `the thrask / duzhu / pincer beast expression inline at CaravanSession.TravelEvents.cs line 49` | Pull it into one public method, for example MountName(), and call it from both places. |

## Questions (all resolved)

Caravans Bot took all six recommendations on Dec 9.

1. **Storm price line: resolved.** Use the version with no price claim for launch. Derek's price-jump line is removed from the data.
2. **Hiring: resolved.** Hiring only at Kharûn, matching the code (`TryHireAgent` and `CanHireAgent` require `Dock == Kharun`). Taverns elsewhere send players to Kharûn.
3. **Seen flag: resolved.** Per run, so a new game replays the intros.
4. **Gesh: resolved.** Gesh at the tavern. His dusk line is now a venue line for the Kharûn tavern corner bench (see Venue below), not on the House screen.
5. **Rank gossip: resolved.** Rank gossip only at rank 2 and up. Checked: every line away from Kharûn that mentions the player's House rank starts at `rankMin` 3 or higher, so nothing needed changing.
6. **Weights: resolved.** 3 to 1 (state lines 3, plain pool lines 1).

One note, not a question: lines that quote game numbers (heat "about a quarter more" water, the 12% patron cut, the Compact terms) match the current data. If the heat water figure is retuned, two lines need a pass.

## Lines by location

Each character shows intro, personal repeat, state lines with their conditions, and the pools they draw from. Pool lines are listed once, in the Pools section at the end.

### Kharûn

#### House: Gesh

`kharun.house.gesh` · House Factor · city · screen house

- **Intro:** Gesh, House Factor. Your standing with House Kharûn is a line in my book, and it climbs when you sell at a profit. I write down the prices you've seen, so tell me what you found out there and I'll read it back.
- **Personal:** Tell me what you saw on the road and what it cost. I'll write it down and read it back, and you can correct one price.
- **State** (`rankMax=0`): No standing yet. It starts with a profitable sale. Sell something above what you paid and I'll note it.
- **State** (`rankMin=1; rankMax=3`): Rank {rank}. It's not much, but it's in the book.
- **State** (`rankMin=4; rankMax=7`): Rank {rank}. The mint clerks know your name now.
- **State** (`rankMin=8`): Rank {rank}. There aren't many with a line that long in the book.
- **State** (`tradesMax=0`): Nothing in the book from you yet. Sell something and I'll start the page.
- **State** (`tradesMin=3`): Your last few sales are in the book. I'd call them fair.
- **State** (`ownedMapPiecesMin=1`): Tamsa says you've bought a leaf. I reprice them on my word, so check the rack before you buy the next.

#### Market: Sadek

`kharun.market.sadek` · Market clerk · city · screen market

- **Intro:** Counting hides are open. I'm Sadek, market clerk. I say a price once. If you want it lower, put coin on the hide and wait, and I'll tell you yes or no. Buy and sell off the shelves as you like.
- **Pools:** `market.city`, `market.state`

#### Tavern (leaf rack): Tamsa

`kharun.tavern-leaf-rack.tamsa` · Rack-clerk of the mint · city · screen leafrack

- **Intro:** Map leaves are on the back wall. Ask before you handle them, they're older than me. I'm Tamsa. Six leaves of Sarn's map hang on the rack, and I sell them one at a time, in order.
- **Personal:** I read the year on every coin with my thumbnail before I take it. Don't take it personally.
- **State** (`ownedMapPiecesMax=0`): You haven't bought a leaf yet. They sell in order, first to sixth. The first one's the cheapest.
- **State** (`ownedMapPiecesMin=1; ownedMapPiecesMax=2`): You hold {owned} of six. The rest are still on the rack.
- **State** (`ownedMapPiecesMin=3; ownedMapPiecesMax=5`): You hold {owned} of six now. The rack's looking empty.
- **State** (`ownedMapPiecesMin=6`): That's all six, and the rack's empty. Thank you. I can go and see about my pension now.
- **State** (`coinMax=100`): Leaves aren't cheap. Come back with more coin, they won't go anywhere.
- **State** (`dayPart=night`): I unbar the rack at dawn. Come back then if you want to look closely.
- **State** (`rankMin=5`): The House speaks well of you, I hear. It doesn't change the price of a leaf.

#### Tavern (hire board): Tolm

`kharun.tavern-hire-board.tolm` · Guard for hire · city · screen hireboard

- **Intro:** Tolm. Guard for hire, eight coin a day, paid at dawn. The board here also has a scout and a haggler if you'd rather have one of them. A caravan carries two agents at most, so choose.
- **Personal:** Eight coin a day, paid at dawn. I've walked Dagh's shelves nine times and paid twice. I won't ride to Veythar.
- **State** (`dayPart=dawn`): Dawn. I get paid at first light, so if you're hiring, now's the best time.
- **State** (`dayPart=night`): If you're leaving at night, take me. Ridge crews work after dark.
- **State** (`guardHired=true`): You've got a Guard hired already, so I'm out. If they quit, I'm here.
- **State** (`agentsMin=2`): Two agents is the limit for a caravan. Come back if one leaves.
- **State** (`weather=sandstorm`): Storm's up, so nobody's leaving. Might as well decide who you're taking.
- **State** (`rankMax=0`): The board opens to you at rank one with the House. Sell something at a profit, then come back.

#### Gates: Navi

`kharun.gates.navi` · Gate warden · city · screen gates

- **Intro:** Gates. Fill your skins and your ration bag here before you leave. Water's sold at every gate, that's in the Compact. When you're ready, say so and I'll open up.
- **Pools:** `gates.city`, `gates.state`

#### Stables: Mazek

`kharun.stables.mazek` · Stable hand · city · screen stables

- **Intro:** Mazek. I do the mucking out, mostly, but I know the prices. Thrask for the plain road, duzhu if you've got coin, pincer beast if you've got more. Speed and load are on the board.
- **Pools:** `stables.city`, `stables.state`

### Zamath

#### Market: Zeva

`zamath.market.zeva` · Speaker of the Stand · city · screen market

- **Intro:** What do you want? Name after. Lumber, rods and pomegranates are on the shelf, and the price includes the hour it took to settle it. I'm Zeva, I speak for the Stand.
- **Personal:** Lumber on this shelf was argued out of the Stand, one beam at a time. If it looks dear, that's the argument you're paying for.
- **State** (`rankMin=2`): House Kharûn still hasn't answered my letter about a monthly beam. If you see Gesh, mention it.
- **State** (`weather=wind`): Wind's up. Heavy goods ride it out. Feathers, molt-skin and wick don't, so sell those first.
- **Pools:** `market.city`, `market.state`

#### Tavern: Lothe

`zamath.tavern.lothe` · Clerk of the Neth embassy · city · screen tavern

- **Intro:** Lothe, from the Neth embassy. Same corner since the awning went up, but there's a bench free. Rest here, or wait out the hour. Eyes of Arkhul and Reth's Blood I can sell, though I won't explain either.
- **Personal:** Eyes of Arkhul, Reth's Blood. That's the embassy's stock. If you want to know what they are, you'd have to ask in Neth.
- **State** (`weather=heat`): Heat's hard on the Eyes and on the Blood. Keep them in the shade or sell them quickly.
- **State** (`dayPart=midday`): Midday, so the corner's cool. Sit, there's room.
- **Pools:** `tavern.city`, `tavern.state`

#### Gates: Ruzak

`zamath.gates.ruzak` · Gate warden · city · screen gates

- **Intro:** Ruzak, at the gates. Skins and ration bag get filled here, then tell me when to open up. Salt gets onto everything this close to the pans, so shake out your packs before you go.
- **Pools:** `gates.city`, `gates.state`

#### Stables: Thuli

`zamath.stables.thuli` · Stable hand · city · screen stables

- **Intro:** I'm Thuli, stables. Thrask are cheap and sure on their feet. Duzhu cost more and carry more. A pincer beast eats enough for two. Everything's on the board, figures and all.
- **Pools:** `stables.city`, `stables.state`

### Thalor

#### Market: Sulak

`thalor.market.sulak` · Market clerk · city · screen market

- **Intro:** House and load first, name after. That's how it's done here. The board's shimmersteel bars, cookware, duzhu hide and Ishka music makers. Buy at the shelf, sell at the shelf. A written offer goes to the weighmaster on a slip.
- **Pools:** `market.city`, `market.state`

#### Tavern: Tavern keeper (Vekra)

`thalor.tavern.vekra` · Tavern keeper · city · screen tavern

- **Intro:** Tavern's open. Rest here, or wait out the hour. The slip box by the door is for written offers, so leave it alone unless you've got one.
- **Pools:** `tavern.city`, `tavern.state`

#### Gates: Kadmar

`thalor.gates.kadmar` · Weighmaster of the Ishka door · city · screen gates

- **Intro:** Kadmar, weighmaster at the Ishka door. Everything that comes through gets weighed on two beams and I write the lower figure. The gate's this way. Fill your skins and your food, then you can leave.
- **Personal:** I weigh every Ishka bundle on two beams and write down the lower figure. Both sides know the rule before they come in.
- **State** (`month=Kalvorn [new hook]`): It's Kalvorn. Mulk brings the hide to the door this month. Wait a day if you want duzhu hide.
- **State** (`dayPart=dusk`): That's the Ishka drums at dusk. Three beats and a rest. They're counting their camp.
- **Pools:** `gates.city`, `gates.state`

#### Stables: Sulena

`thalor.stables.sulena` · Stable hand · city · screen stables

- **Intro:** Sulena. We keep thrask and duzhu, and a pincer beast when one's for sale. Ore dust gets into the beasts' feet, so I check each one before it goes out. Prices and loads are on the board.
- **Pools:** `stables.city`, `stables.state`

### Veythar

#### Market: Holva

`veythar.market.holva` · Gate-shelf clerk (market) · city · screen market

- **Intro:** Open hands, please. You trade at the gate shelf and nowhere above it. One offer, one answer. Buy and sell here, and if you want to haggle, make the offer you mean.
- **Pools:** `market.city`, `market.state`

#### Tavern: Tavern keeper (Tharn)

`veythar.tavern.tharn` · Tavern keeper · city · screen tavern

- **Intro:** Welcome to the first terrace. The room's cut out of the rock, so it stays cool. Rest, or wait out the hour. The terraces work at night, so the quiet hours are midday.
- **Pools:** `tavern.city`, `tavern.state`

#### Gates: Velka

`veythar.gates.velka` · Warden of the first terrace · city · screen gates

- **Intro:** Velka, warden of the first terrace. You're standing on the first, and that's as far up as you go. Fill your skins here, it's cold spring water off the rock. I also buy raw shimmersteel for the smiths, if you're carrying any.
- **Personal:** I buy raw shimmersteel at the gate for the fineware smiths. If you've got bars from Thalor, show me before you take them anywhere else.
- **State** (`dayPart=midday`): City's asleep at midday. If you want anything but the gate shelf, come back at dusk.
- **State** (`dayPart=night`): Terraces are working. They pull the bulbs at night. Keep your voice down near the pools.
- **Pools:** `gates.city`, `gates.state`

#### Stables: Moluth

`veythar.stables.moluth` · Stable hand · city · screen stables

- **Intro:** Moluth, stables. Nothing up here is flat, so a beast needs good feet. Thrask are the safe pick. Duzhu if you're hauling heavy. What each one drinks is on the board.
- **Pools:** `stables.city`, `stables.state`

### Ghorath

#### Market: Thevra

`ghorath.market.thevra` · Market clerk · city · screen market

- **Intro:** Keep your voice down, people are doing sums in here. The board has Melon Juice, Mor Root and Numbspindle. Water's plentiful in Ghorath, so we don't buy yours.
- **Pools:** `market.city`, `market.state`

#### Tavern: Nashak

`ghorath.tavern.nashak` · Keeper of the wick hall (tavern local) · city · screen tavern

- **Intro:** Nashak. This is the wick hall. Every debt in Ghorath hangs here as a knot, and the wick gets burned once it's paid. Sit anywhere, rest, or wait out the hour. The Melon Juice on the shelf is the hall's own stock.
- **Personal:** Wicks hang by the door, and each one's somebody's debt. Look all you like, but don't touch.
- **Pools:** `tavern.city`, `tavern.state`

#### Gates: Morvi

`ghorath.gates.morvi` · Gate warden · city · screen gates

- **Intro:** Morvi, at the gate. Water and rations are filled here at the board price. One thing before you go in or out: people here say 'the pool' and leave it at that. Don't name the nectar inside the walls.
- **Pools:** `gates.city`, `gates.state`

#### Stables: Kratha

`ghorath.stables.kratha` · Stable hand · city · screen stables

- **Intro:** Kratha. The mountain road to Veythar is hard on feet, so I'd start with a duzhu if you can afford one. Thrask are cheaper. Loads and prices are on the board.
- **Pools:** `stables.city`, `stables.state`

### Ashar

#### Market: Torek

`ashar.market.torek` · Market clerk (talon trade) · village · screen market

- **Intro:** Torek. The board's palestone bricks and terrorshriek talons, mostly. Talons are sharp, so I wrap them. Food comes up from Ridgewatch, so the ration shelf is thin and dear.
- **Pools:** `market.village`, `market.state`

#### Tavern: Kesi

`ashar.tavern.kesi` · Nest-climber chief (tavern local) · village · screen tavern

- **Intro:** Kesi. I lead the climbers. Rest here, or wait out the hour. Mind the ropes on the beam, they're being checked. We try every one by feel before anyone trusts it.
- **Personal:** Every rope gets tried by hand before a climber puts weight on it. If a rope's bad, it goes in the fire.
- **State** (`month=Dravun [new hook]`): It's Dravun. The young have flown, so my climbers are on the cliffs after talons. Mind the ropes on the way in.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Sulvek

`ashar.gates.sulvek` · Gate warden · village · screen gates

- **Intro:** Gate. Fill up here, but remember the food's carried up from Ridgewatch, so the ration bag costs more than you're used to. Water first, then the bag, then tell me and I'll open up.
- **Pools:** `gates.village`, `gates.state`

### Moraq

#### Market: Vuthra

`moraq.market.vuthra` · Market clerk (water board) · village · screen market

- **Intro:** Vuthra, water board. The price of water is chalked up by the hour, so don't trust what you paid last time. Pearls and Sunburnt Brew are on the shelf. The brew comes sealed in its own husk.
- **Pools:** `market.village`, `market.state`

#### Tavern: Tavik

`moraq.tavern.tavik` · Speaker for the husk-cutters (tavern local) · village · screen tavern

- **Intro:** Tavik. I speak for the husk-cutters. Rest here, or wait out the hour. The brew you see on the shelf is sealed in the mollusk's own husk. It keeps best that way, so leave it sealed.
- **Personal:** I speak for the cutters, so the brew's price is mine to talk about. The water price is the boy with the chalk.
- **State** (`month=Thulor [new hook]`): Three caravans went out on the dune road last Thulor and none came back. Take more water this month.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Nekath

`moraq.gates.nekath` · Gate warden · village · screen gates

- **Intro:** Nekath, gate. Water here is chalked by the hour, so check the chalk before you fill the skins. The dune road starts just past me. Carry more than you think you need.
- **Pools:** `gates.village`, `gates.state`

### Torvern

#### Market: Khora

`torvern.market.khora` · Market clerk (pelts and feathers) · village · screen market

- **Intro:** Khora. Pincer beast fur and kelkris feathers are what we sell. The pelts come off beasts that died in the pens, never living ones. Feathers weigh almost nothing, so a bundle goes a long way.
- **Pools:** `market.village`, `market.state`

#### Tavern: Gorm

`torvern.tavern.gorm` · Keeper of the pens (tavern local) · village · screen tavern

- **Intro:** Gorm, keeper of the pens. Excuse the smell, it's the pens. Rest, or wait out the hour, same as anywhere. Every pincer beast that dies gets marked on my tally, and the fur on the market came from those.
- **Personal:** Pen tally's on the post outside. Every beast that dies in the pens gets a mark, and then it gets skinned.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Tori

`torvern.gates.tori` · Gate warden · village · screen gates

- **Intro:** Tori, gate. Torvern sends a lot of food up the road to Thalor, so the ration shelf is full. Fill your skins and your bag, and tell me when you're ready. I'll swing the gate.
- **Pools:** `gates.village`, `gates.state`

### Draven

#### Market: Thulak

`draven.market.thulak` · Market clerk (fungus trade) · village · screen market

- **Intro:** Thulak. Finger fungus and Frost Iron are what we sell. The cutters count every cluster by hand, so don't cut your own. An outsider's cluster costs twenty coin.
- **State** (`month=Morvek [new hook]`): It's Morvek, the cave-count month. If the shelf looks short, that's why. We don't sell until the count's done.
- **Pools:** `market.village`, `market.state`

#### Tavern: Durn

`draven.tavern.durn` · Cutter chief (tavern local) · village · screen tavern

- **Intro:** Durn, I lead the cutters. Rest here, or wait out the hour if frost is coming up from the deep caves. That's normal. Don't touch the fungus on the walls, it's been counted.
- **Personal:** That hooked knife on the wall was my grandmother's. She cut fungus with it for forty years and I'm not selling it.
- **State** (`month=Morvek [new hook]`): It's Morvek, so we're counting every cave by hand this month. Don't cut a cluster. It's twenty coin if you do.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Navi

`draven.gates.navi` · Gate warden · village · screen gates

- **Intro:** Navi, gate. Skins and ration bag get filled here. If you're heading down toward the Kharûn road, that's Badlands, so bring more water than you think. Then tell me and I'll open the gate.
- **Pools:** `gates.village`, `gates.state`

### Sorel

#### Market: Danu

`sorel.market.danu` · Rake-cutter (market local) · village · screen market

- **Intro:** Danu, rake-cutter. My pan's the nearest to the Southmark road. Every cake has its pan's stamp, so you can tell whose salt it is. Fire Salt and Sweetrock are both on the shelf. Ask for a pinch if you want to taste first.
- **Personal:** You can tell my cakes by the stamp. Each pan has its own mark, and mine's cut in the corner.
- **Pools:** `market.village`, `market.state`

#### Tavern: Tavern keeper (Rethak)

`sorel.tavern.rethak` · Tavern keeper · village · screen tavern

- **Intro:** Mind the walls, the salt blocks have sharp edges. Rest or wait out the hour. I weigh the cakes that come in from the pans, so if you hear the scale, that's me, not trouble.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Khuli

`sorel.gates.khuli` · Gate warden · village · screen gates

- **Intro:** Khuli, gate. If you walk the pans, carry your pole flat across the crust, in case it's hollow underneath. Fill your water first. It's a long way from here to anywhere.
- **Pools:** `gates.village`, `gates.state`

### Kethra

#### Market: Zurak

`kethra.market.zurak` · Market clerk (molt-skin trade) · village · screen market

- **Intro:** Zurak. Molt-skin and larvae are what the board holds. The skins come off clack fiends after a molt, so they're light and strong. The larvae are food, if you can stomach them.
- **Pools:** `market.village`, `market.state`

#### Tavern: Gura

`kethra.tavern.gura` · Molt-dragger (tavern local) · village · screen tavern

- **Intro:** Gura. Molt-dragger. Forty sheds so far. Rest here, or wait out the hour. If the hall's empty, everyone's out working. We only drag the three soft days after a fiend molts.
- **Personal:** A fiend's soft for three days after it molts. I say the count aloud every time I sit down, in case someone forgets.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Thavi

`kethra.gates.thavi` · Gate warden · village · screen gates

- **Intro:** Thavi, gate. There's loose rock all over the scree, so lead your beasts out instead of riding. Fill your skins and your food bag first, then I'll open the gate.
- **Pools:** `gates.village`, `gates.state`

### Neth

#### Market: Holv

`neth.market.holv` · Market clerk (Eyes of Arkhul, Reth's Blood) · village · screen market

- **Intro:** Holv. Eyes of Arkhul and Reth's Blood, that's what we sell. The prices are set, and we don't argue them. Look at what you want, say it, and pay.
- **Pools:** `market.village`, `market.state`

#### Tavern: Tavern keeper (Khera)

`neth.tavern.khera` · Tavern keeper · village · screen tavern

- **Intro:** This is the shore room. Stone and hide, nets on the wall, a slit that looks out at the sea. Rest or wait out the hour. The boats don't leave at dusk, so if you're waiting on one, wait for dawn.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Vuthar

`neth.gates.vuthar` · Boat landing keeper (gates) · village · screen gates

- **Intro:** Vuthar, boat landing. This is Neth's gate. There's no road, so the boat is how you leave. Fill your skins and your food here, then I'll put you on the crossing back to Zamath. Keep to the landing.
- **Pools:** `gates.shore`, `gates.state`

### Rukh

#### Market: Vori

`rukh.market.vori` · Market clerk (liver oil trade) · village · screen market

- **Intro:** Vori. We sell Sarn's Bane liver oil and Kel Eel flesh. The oil comes in casks, the eel in cured sides. Kharûn asks for the oil, so carry some back there if you can.
- **Pools:** `market.village`, `market.state`

#### Tavern: Mazra

`rukh.tavern.mazra` · Keeper of the rendering vat (tavern local) · village · screen tavern

- **Intro:** Mazra. I keep the rendering vat. Rest here, or wait out the hour. Water's free from the cask. If you want the whole story of the Bane, it costs. The jaw and the liver I'll tell you for nothing.
- **Personal:** The jaw and the liver I'll tell you for nothing. Anything past that, I set the price.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Theluk

`rukh.gates.theluk` · Gate warden · village · screen gates

- **Intro:** Theluk, gate. The jaw over your head came off a Bane that was taken in Sarn's lifetime. Walk under it, it's safe. Fill your skins and your food on the way out.
- **Pools:** `gates.shore`, `gates.state`

### Ghûl

#### Market: Molva

`ghul.market.molva` · Market clerk (sinew trade) · village · screen market

- **Intro:** Molva. Sinew and hulv bone are on the shelf. The sinew is off the young ones, so it's soft and strong. Hulv bone comes as a beam, so make sure you've room for it before you buy.
- **Pools:** `market.village`, `market.state`

#### Tavern: Nedra

`ghul.tavern.nedra` · Spindler chief (tavern local) · village · screen tavern

- **Intro:** Nedra, I lead the spindlers. Tavern's open. Rest, or wait out the hour. If the hulv are running on the shore road, you'll hear us before you see them.
- **Personal:** We dart the hulv with Numbspindle and run beside the herd until one drops. It's a long day.
- **Pools:** `tavern.village`, `tavern.state`

#### Gates: Hurek

`ghul.gates.hurek` · Gate warden · village · screen gates

- **Intro:** Hurek, gate. Ghûl to Southmark is an ordinary road. The shore road floods with hulv when they run. Fill your skins and your food here, and go carefully.
- **Pools:** `gates.village`, `gates.state`

### Westmark

#### Market: Retha

`westmark.market.retha` · Post-clerk (market) · post · screen market

- **Intro:** Retha, post-clerk. I write prices on hide leaves and scrape off the old figure when it changes. Westmark's the last post west, so most of what's on the board came in on a caravan. Buy and sell as usual.
- **Pools:** `market.post`, `market.state`

#### Tavern: Tavern keeper (Mazul)

`westmark.tavern.mazul` · Tavern keeper (hide canopy hall) · post · screen tavern

- **Intro:** Hide canopy hall, benches along the wall. Rest, or wait out the hour. The wranglers drink at the far end. If you want to ask about the ranges, ask them.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Gathek

`westmark.gates.gathek` · Wrangler (gate local) · post · screen gates

- **Intro:** Gathek, wrangler. Thirty years walking people into the ranges. The west gate opens for a merchant holding all six leaves of Sarn's map. Until then, fill your water and food, and go back east.
- **Personal:** I've walked people into those ranges for thirty years. I know a cut through, and I only show it to someone with six leaves.
- **State** (`ownedMapPiecesMax=5`): You hold {owned} of the six leaves. The west gate stays shut until it's all six.
- **State** (`ownedMapPiecesMin=6`): Six leaves. Good. Come through, and I'll show you the cut.
- **Pools:** `gates.post`, `gates.state`

### Kaleth

#### Market: Nekra

`kaleth.market.nekra` · Post-clerk (market) · post · screen market

- **Intro:** Nekra, post-clerk. Kaleth was a post before the Compact, but the board's plain. You buy, you sell, prices are on the leaf. If you're here about Sarn, Vasi at the tavern keeps the old ledger.
- **Pools:** `market.post`, `market.state`

#### Tavern: Vasi

`kaleth.tavern.vasi` · Keeper of the post (tavern local) · post · screen tavern

- **Intro:** Vasi. I keep the post, and the post ledger. Rest here, or wait out the hour. Kaleth's the only post older than the Compact, and the only one on Sarn's leaves.
- **Personal:** The ledger's older than the Compact. Most of what's in it is water and rations, same as today.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Korv

`kaleth.gates.korv` · Gate warden · post · screen gates

- **Intro:** Korv, gate. A dowser named Mezi works the road out of here. Ten coin a dig, and about half the time there's water. Fill your skins before you count on that.
- **Pools:** `gates.post`, `gates.state`

### Southmark

#### Market: Zuli

`southmark.market.zuli` · Post-clerk (market) · post · screen market

- **Intro:** Zuli, post-clerk. Water's scarce at Southmark, and the board shows it. Everything else is ordinary. Check your skins before you buy anything else.
- **Pools:** `market.post`, `market.state`

#### Tavern: Tavern keeper (Sulak)

`southmark.tavern.sulak` · Tavern keeper · post · screen tavern

- **Intro:** Tavern. Rest here, or wait out the hour. The room's in the tower's shade, which is the only shade for hours, so don't hog a bench.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Tuma

`southmark.gates.tuma` · Gate water-seller · post · screen gates

- **Intro:** Tuma. I sell water at the gate, by the cup before I sell it by the skin. Cup first, then skins, then your ration bag. Riders wait outside and pay like anyone.
- **Personal:** I tie a knot on my string for every cup I sell. When the well runs low, the cup costs more and the knots come faster.
- **State** (`waterLow=true`): Your skins are low. Cup first, then the skin, same as everyone.
- **Pools:** `gates.post`, `gates.state`

### Highmark

#### Market: Sadek of Highmark

`highmark.market.sadek-of-highmark` · Post clerk · post · screen market

- **Intro:** Sadek, post clerk. I write every figure as a number, so there's no arguing over what I said. The Ishka come down for dried finger fungus. They chew it before a hunt. I say it stops the shakes.
- **Personal:** If a figure isn't written as a number on the leaf, I didn't say it. That's how I keep it simple.
- **Pools:** `market.post`, `market.state`

#### Tavern: Tavern keeper (Suli)

`highmark.tavern.suli` · Tavern keeper · post · screen tavern

- **Intro:** Wind off the dunes, so close the flap behind you. Rest or wait out the hour. The Ishka come in sometimes. They pay for talk in water, counted in mouthfuls.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Thulek

`highmark.gates.thulek` · Gate warden · post · screen gates

- **Intro:** Gate. The skull on the tower faces north, toward the dunes. Fill your skins and food here. The high road's dry, and the wind takes more out of you than the sun does.
- **Pools:** `gates.post`, `gates.state`

### Brineford

#### Market: Drok

`brineford.market.drok` · Wrack-line seller (market local) · post · screen market

- **Intro:** Drok. I walk the wrack line at dawn and sell what the sea leaves. Husks, sinew, half a cup if I'm lucky. The rest of the board is whatever came through on a caravan.
- **Personal:** The sea gives things back at dawn, mostly husks. What I find, I sell at the board the same day.
- **State** (`dayPart=dawn`): Back from the line. A split husk, a length of sinew, half a cup. Take a look.
- **Pools:** `market.post`, `market.state`

#### Tavern: Tavern keeper (Khora)

`brineford.tavern.khora` · Tavern keeper · post · screen tavern

- **Intro:** Wipe your feet, the floor's wet. It's always wet. Rest or wait out the hour. Three roads meet at Brineford, so there's always someone who's just come in from somewhere.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Vorek

`brineford.gates.vorek` · Gate warden · post · screen gates

- **Intro:** Vorek, gate. Three roads come in, so decide which one you're taking before you fill up. Everything salts out here, so keep the food bag sealed.
- **Pools:** `gates.post`, `gates.state`

### Ridgewatch

#### Market: Thavi

`ridgewatch.market.thavi` · Post-clerk (market) · post · screen market

- **Intro:** Thavi, post-clerk. Food's scarce at Ridgewatch and the board shows it. Terrorshrieks take thrask off this road, so keep yours close at night. Buy and sell at the shelf.
- **Pools:** `market.post`, `market.state`

#### Tavern: Mard

`ridgewatch.tavern.mard` · Keeper of the post (tavern local) · post · screen tavern

- **Intro:** Mard. I keep Ridgewatch. Rest here, or wait out the hour. There's a pole outside with talons nailed to it, one for every thrask the watch has seen taken. I pay four coin a talon at the pole.
- **Personal:** Four coin a talon, paid at the pole out of the patron's cut. Bring the talon and I'll count it.
- **State** (`dayPart=morning,midday,afternoon`): Fourteen talons on the pole this year. I'll nail another if you bring one.
- **Pools:** `tavern.post`, `tavern.state`

#### Gates: Morvi

`ridgewatch.gates.morvi` · Gate warden (watch) · post · screen gates

- **Intro:** Morvi, on the watch. Gate's open. Fill your skins and food, and keep your thrask close on the ridge road. Terrorshrieks take thrask on this road.
- **Pools:** `gates.post`, `gates.state`

## Venue: Gesh at the Kharûn tavern corner bench

`kharun.tavern.corner-bench` · speaker Gesh (`kharun.house.gesh`) · place Kharun · panels `leafrack`, `hireboard`

Canon CL-087: Gesh reads the day's prices at dusk from the Kharûn tavern corner bench. Moved here from the House screen (Caravans Bot, Dec 9). Not a chart character, so no intro and no seen flag. At dusk it joins the candidates of whichever Kharûn tavern panel is open (leaf rack or hire board) at the state weight.

- **State** (`dayPart=dusk`): It's dusk, so I'll read the day's prices back. Draven first. Stop me if one's wrong.

## Pools

### `market.city`

market · city · plain · used by 5 characters

- Look at what's piled up before you sell. A full shelf pays less than a thin one.
- Cargo space is the limit, not coin. Check your load before you buy more.
- Whatever you bought at the last board, someone here may be short of it. Look at the thin shelves first.
- There's always a gap between what the board pays and what it asks. That's how I eat. Haggle if you think it's too wide.
- Prices move when a shelf fills or empties. I wouldn't plan on yesterday's figure.
- City boards are bigger than most, so there's more to compare. Look down the whole row before you decide.
- Sell your heavy goods first, so you've got room to buy something better.
- I can't tell you what's coming in tomorrow. Caravans don't send word ahead.

### `market.village`

market · village · plain · used by 9 characters

- Not a big board, but what's here is the local stuff. That's usually what's worth buying.
- Village shelves empty fast. If you see something you want, don't wait.
- We make two things here. Everything else comes in on a caravan like yours, and the price shows it.
- Bring what we're short of and you'll get a better price than a city would give you.
- You can haggle if you like. I'd rather you didn't push it, there isn't much to give.
- Check your cargo space. People arrive with full packs and then can't take the good goods.
- Prices shift as people trade, same as in the cities, only quicker. The shelf is small.
- Whatever you sell, I'll put straight on the shelf. It'll be gone by evening.

### `market.post`

market · post · plain · used by 6 characters

- Posts don't make much. Most of what's on the shelf came in on a caravan like yours.
- Skins and the ration bag are filled at the gate, not here. The board's for cargo.
- Prices are on the leaf by the shelf. If a number looks wrong, tell me before you trade, not after.
- If you brought something we're short of, that's the best thing you can do for a post.
- Thin board here. Take what you need and keep moving.
- The last caravan through left a while ago, so the shelves are a bit light.
- Haggle if you want. There's a gap between what I pay and what I ask, and a haggler can narrow it.
- When the shelf changes, I scrape the old figure off the leaf and write the new one. Check it again if you go away and come back.

### `market.state`

market · any · state · used by 20 characters

- Heat today. If you're carrying anything that rots or splits, sell it here before it goes. (`weather=heat`)
- Hot out. Fruit, meat and dry hide don't keep in this. Sell soon, or find shade for it. (`weather=heat`)
- Wind's up. Feathers, molt-skin and wick fibre go off fast in it. Cover them or sell them. (`weather=wind`)
- Windy, so the grit's in everything. If it's light, sell it before you take it out. (`weather=wind`)
- Storm's rolling in. Grit gets into everything, and the fine goods go first. Sell those before you go out. (`weather=sandstorm`)
- Storm coming. If you're not selling today, the shelf will still be here after it passes. (`weather=sandstorm`)
- Just opened, so the shelves are as full as they'll get today. (`dayPart=dawn`)
- Midday's the quiet hour. The shelf is whatever it was this morning. (`dayPart=midday`)
- Closing soon. If you want today's prices, now's the time. (`dayPart=dusk`)
- Late for trading, but I'll take your goods. Prices are the same as in the day. (`dayPart=night`)
- {house} is patron here. They keep twelve in every hundred on what's traded at this board. That's the Compact. (`patron=other`)
- This board's kept by {house}, and the cut comes off your trades, same as anyone not of that house. (`patron=other`)
- It's a {house} board, and you're {house}. No cut on your trades here. (`patron=own`)
- No patron on this board yet. Whichever house keeps the shelves full gets it. (`patron=none`)
- You've been trading a lot lately. Prices shift with every trade, so go easy on one shelf. (`tradesMin=3`)
- Haven't traded yet? Start with whatever's thin on the shelf. (`tradesMax=0`)
- Rank {rank} with House Kharûn, I hear. That's worth something with the clerks. (`rankMin=3; rankMax=6`)
- Rank {rank}, they say. The House has your name on the leaf and I'd treat you accordingly. (`rankMin=7`)
- Purse is light. Sell something first, then buy. (`coinMax=80`)
- It's Thulor, so water's what everyone's buying. Don't wait on it. (`month=Thulor [new hook]`)

### `tavern.city`

tavern · city · plain · used by 4 characters

- Rest as long as you need. I don't charge by the hour.
- Agents are hired at Kharûn, not here. A scout, a haggler or a guard, and a caravan carries two at most.
- If you'd rather leave at first light or at dusk, you can wait here for either. Just say.
- Plenty of caravans come through, so there's always talk. Ask around if you want to know what's selling.
- Seats along the wall are quieter. The middle's for whoever's arguing.
- If you want news, sit near the door. Everyone who comes in has just come off a road.
- The stew's the same price whoever you are. I'd take a bowl before the road.

### `tavern.village`

tavern · village · plain · used by 9 characters

- Not much room, but there's always a bench. Sit anywhere.
- Villagers drink early and go to bed. If you want company, come before dusk.
- Caravans mostly stop for the night and leave at dawn. If you're doing the same, you're in good company.
- I'd give you the news, but I don't hear much from the road. You'll hear more from the next caravan in.
- A bowl of stew and a bench is cheap here. Sleep's free.
- Take what rest you need. The village doesn't mind, and I don't count the hours.
- Waiting till dawn? That's fine by me. Most caravans do.

### `tavern.post`

tavern · post · plain · used by 6 characters

- Post taverns are small. We've got a bench, a pot and a board. That's all.
- The hide canopy keeps the glare off. Take the bench by the pole if you want the longest shade.
- Notices go on the pole out front, mostly lost mounts and bounties. Read it on your way out.
- Last caravan through was a day ago. They'd have the news, not me.
- The stew's the same for everyone who comes in.
- Rest till you're done. There's nowhere to be until the next water.
- If you're waiting out weather, this is the place. Don't go out in it just to save an hour.

### `tavern.state`

tavern · any · state · used by 19 characters

- You're up early. Bread's fresh, stew's from last night. I'll warm it if you ask. (`dayPart=dawn`)
- If you want to leave at first light, now's the hour. (`dayPart=dawn`)
- Quiet before the sun's up. Most of the room's still asleep. (`dayPart=dawn`)
- Morning. Not much on yet. Come back at midday if you want the room full. (`dayPart=morning`)
- Midday. If it's hot out, sit at the back, that's the coolest. (`dayPart=midday`)
- Slow hour. Most people are sleeping off the heat. (`dayPart=midday,afternoon`)
- Evening. Stew's hot, the brew's cold. Grab any seat that's free. (`dayPart=dusk`)
- Dusk. The room fills up soon. Take a seat near the wall if you want to hear anything. (`dayPart=dusk`)
- Lamps are lit. The talk starts about now, if you want to listen. (`dayPart=dusk`)
- It's late. Kitchen's shut, but there's cold stew if you want it. (`dayPart=night`)
- Most of the room's gone. If you're leaving at dawn, sleep now. (`dayPart=night`)
- More crews work the road at night than by day. If you're thinking of leaving now, think again. (`dayPart=night`)
- Hot out. Water's sold at the gate, not here, so fill up before you leave. (`weather=heat`)
- Heat like this, you drink about a quarter more on the road. Plan for it. (`weather=heat`)
- Wind's up outside. Anyone going out should wrap their cargo, especially feathers and molt-skin. (`weather=wind`)
- Wind's been at the canopy all morning. I'd wait if you can. (`weather=wind`)
- Sandstorm outside. Nothing's moving until it passes, so sit and eat. (`weather=sandstorm`)
- There's a storm on. If you've got fine goods, keep them in here with you. (`weather=sandstorm`)
- Haven't hired anyone yet? That's done at the hire board in the Kharûn tavern. A scout, a haggler, a guard, paid by the day. (`agentsMax=0`)
- You've a Guard hired, I hear. Sensible. Ridge crews think twice about that. (`guardHired=true`)
- A haggler on the road narrows the gap between what a board pays and what it asks. That's what they're for. (`hagglerHired=true`)
- Two agents is the most a caravan carries. If you want to swap one, that's done at Kharûn. (`agentsMin=2`)
- House Kharûn's name comes up when people talk about you. Mostly good. (`rankMin=3; rankMax=6`)
- Word is you've got a long line in the Kharûn book. People like to sit near that. (`rankMin=7`)
- You look short of coin. A bowl of stew's cheap, and sleep costs nothing here. (`coinMax=60`)
- You've been busy lately. People here have heard. (`tradesMin=3`)

### `gates.city`

gates · city · plain · used by 5 characters

- Fill the skins, fill the ration bag, then tell me and I'll open up. Water's sold at every gate, that's the Compact.
- The road to the next seat is long. Count your days of water before you go, not after.
- No house garrisons a road. That's the Compact too. Once you're through here, you're on your own.
- Rations are bagged here, not at the market. Check the bag before you leave.
- Taking the long way? Carry a spare skin. It weighs nothing empty.
- Leave when you're ready. The gate opens at once.
- Traffic's heavy out of the city. You'll see other caravans for the first hours.

### `gates.village`

gates · village · plain · used by 7 characters

- Fill up here. The next gate might be a day or more away.
- Most of the road out of here is empty. Don't count on finding water on the way.
- Skins, ration bag, then embark. That's all there is to it.
- Look at the weather before you leave. The badge on the road shows what's ahead.
- I open the gate when you say. No fee.
- Leaving already? Fill the skins first, you'll want them.
- It's a small gate, but the water's good and I'll fill as many skins as you've got.

### `gates.post`

gates · post · plain · used by 6 characters

- Posts are a tower, a hide canopy and a gate. We're here for water and rations, nothing fancier.
- The patron house pays the clerk, but the water's sold at the gate to anyone who walks up.
- There's nothing else for hours on the road out. Fill the skins and the bag before you go.
- Check your ration bag. People forget it more often than the skins.
- Quiet today. Not many through.
- Last caravan through said the track was clear. That was yesterday.
- When you're set, say so. I'll open up.

### `gates.state`

gates · any · state · used by 20 characters

- Your skins are low. Fill them before you do anything else. (`waterLow=true`)
- Water's down to a few hours. Fill up now, you won't want to start short. (`waterLow=true`)
- Those skins won't last a long leg. Fill them here. (`waterLow=true`)
- Your ration bag's almost empty. Fill it here, the road won't do it for you. (`foodLow=true`)
- You're low on food. It's cheaper to fill here than to learn the hard way. (`foodLow=true`)
- Heat today. Fill every skin you've got, and a spare if you can carry one. You'll drink about a quarter more. (`weather=heat`)
- Hot day. Skins first, then everything else. (`weather=heat`)
- Wind's up. Wrap anything light before you go out. Molt-skin, feathers and wick fibre go off fast in it. (`weather=wind`)
- Gritty out there. If you're hauling fine goods, I'd wait for it to drop. (`weather=wind,sandstorm`)
- Sandstorm. Grit in everything, and fouls go first. If you're hauling feathers, molt-skin or wick, I'd wait it out. (`weather=sandstorm`)
- Storm's on the road. You can leave if you want, but the leg will take longer and you'll see less. (`weather=sandstorm`)
- Night road's riskier. More crews out, and you can't see them. Wait for dawn if you can. (`dayPart=night`)
- Leaving at night? I'll open up, but I wouldn't. (`dayPart=night`)
- Early start. Good. You'll cover ground before the heat comes up. (`dayPart=dawn`)
- Starting at dusk means you'll be on the road at night within the hour. Wait till dawn if you've time. (`dayPart=dusk`)
- It's Thulor. Road talk calls the month Thulor dead, and it earns the name. Take more water than you think you need. (`month=Thulor [new hook]`)
- Thulor's the worst month for heat. Keep a day's water in reserve, past what you think you need. (`month=Thulor [new hook]`)
- A Guard on your thrask, good. The ridge crews will think harder about you. (`guardHired=true`)

### `stables.city`

stables · city · plain · used by 5 characters

- Thrask are the cheap pick. Sure on their feet, they don't drink much and they don't carry much.
- Duzhu carry more. They drink more too. Look at both numbers on the board before you pay.
- A pincer beast carries the most and drinks the most. It's the right pick if you're hauling lumber or bone.
- Speed, load, water, food. Those four numbers are all that matters. The board shows them.
- Terrorshrieks take thrask in the ranges by Ashar and Ridgewatch. Think about that if you're headed there.
- I feed them before every departure, so don't worry about that.
- A mount that drinks more means more skins. Do the sum before you buy a bigger one.
- I can't tell you which one's best. It depends on what you're hauling, and I don't know that.
- Check the feet before you pay. I'll show you how if you like.
- If the beast doesn't suit you, say so before you pay, not after.

### `stables.state`

stables · any · state · used by 5 characters

- Still on thrask? They'll get you there. Look at a duzhu when you've got the coin. (`mountTier=1`)
- Your duzhu drank half the trough. Might want to top up before you head out. (`mountTier=2`)
- Pincer beast looks well. Watch its water, it drinks a lot. (`mountTier=3`)
- Heat today. Beasts drink more in the heat, so bring extra. (`weather=heat`)
- Hot out. Keep your {mount} in the shade if you're waiting. (`weather=heat`)
- Wind's up. Strap your loads tight, the beasts spook when something flaps. (`weather=wind`)
- No beast likes a sandstorm. If you can wait, wait. (`weather=sandstorm`)
- Quiet in here at night. If you're taking your {mount} out, lead it slowly. (`dayPart=night`)
- First light's the best time to load. They're fresh, and it's cool. (`dayPart=dawn`)
- Can't afford a bigger one yet? Come back with more coin. We'll still be here. (`coinMax=150`)
- Thulor's hard on the beasts. They drink more than you budgeted for. (`month=Thulor [new hook]`)

### `gates.shore`

gates · village · plain · used by 2 characters

- No road leads on from here. Fill your skins and your food bag before the trip back.
- Skins, ration bag, then embark. The way back is short, but fill up anyway.
- Sea water's for cargo, not for drinking. Your skins fill from the gate.
- Check your ration bag before you go. There's nothing to buy on the way.
- When you're ready, say so and I'll let you through.
