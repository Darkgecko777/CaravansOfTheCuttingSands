# Playtest bots v4, 31 December 2026

The batch finished.

## v3 and v4

| Measure | v3 | v4 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 4 |
| neighbouring buy-price gap, 90th percentile | 30 | 26 |
| median profit per trade leg | 12 | 9 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 3 | 2 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 3 | 4 |
| rival units moved per day | 20.17 | 32.47 |

| Style | v3 deaths | v4 deaths | v3 broke | v4 broke | v3 coin d10 | v4 coin d10 | v3 coin d25 | v4 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 42 | 42 | 58 | 57 | 92 | 133 | 98 | 228 |
| cautious | 69 | 66 | 30 | 33 | 239 | 215 | 44 | 196 |
| reckless | 91 | 95 | 8 | 5 | 361 | 278 | 373 | 181 |
| smuggler | 69 | 73 | 31 | 27 | 195 | 165 | 84 | 106 |
| sarn | 53 | 50 | 47 | 50 | 202 | 205 | 6 | 7 |

## Findings about the game

- Median profit per trade leg: 9 coin.
- Bought units sold at a loss: 11.7% (887 of 7589).
- Average price rise per unit bought: 4.47 coin.
- Legs where a full lean kit ran dry:
  - food on Kaleth-Kharûn / Wind day 2: 1
  - food on Draven-Kharûn / Sandstorm day 2: 1
  - food on Kharûn-Brineford / Fog day 7: 1
  - food on Kharûn-Brineford / Fog day 25: 1
  - food on Veythar-Ghorath / Wind day 5: 1
  - food on Ghorath-Veythar / Heat day 4: 1
  - food on Kharûn-Brineford / Fog day 5: 1
  - food on Kharûn-Brineford / Wind day 8: 1
  - food on Kharûn-Brineford / Fog day 1: 1
  - water on Kharûn-Brineford / Fog day 15: 1
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 459 of 500 runs, weight 1.5.
  - TE-ST-02 appeared in 437 of 500 runs, weight 1.0.
  - TE-RU-01 appeared in 437 of 500 runs, weight 1.5.
  - TE-ST-03 appeared in 427 of 500 runs, weight 1.0.
  - TE-RW-01 appeared in 412 of 500 runs, weight 1.0.
  - TE-RW-02 appeared in 405 of 500 runs, weight 1.0.
  - TE-WX-02 appeared in 403 of 500 runs, weight 1.0.
  - TE-WX-01 appeared in 400 of 500 runs, weight 1.0.


Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 341.3 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 133 | 2 | 319 |
| greedy | 25 | 228 | 68 | 263 |
| greedy | 50 | none reached |  |  |
| greedy | 100 | none reached |  |  |
| cautious | 10 | 215 | 112 | 350 |
| cautious | 25 | 196 | 97 | 339 |
| cautious | 50 | 159 | 159 | 159 |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 278 | 160 | 333 |
| reckless | 25 | 181 | 26 | 495 |
| reckless | 50 | none reached |  |  |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 165 | 62 | 264 |
| smuggler | 25 | 106 | 6 | 229 |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 205 | 134 | 243 |
| sarn | 25 | 7 | 1 | 58 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 133 | below | 228 | below |
| cautious | 215 | below | 196 | below |
| reckless | 278 | below | 181 | below |
| smuggler | 165 | below | 106 | below |
| sarn | 205 | below | 7 | below |

## How runs end

Endings:

- greedy / death: 42
- greedy / broke: 57
- greedy / stuck: 1
- cautious / death: 66
- cautious / broke: 33
- cautious / stuck: 1
- reckless / death: 95
- reckless / broke: 5
- smuggler / broke: 27
- smuggler / death: 73
- sarn / death: 50
- sarn / broke: 50

Death causes:

- greedy / starvation: 29
- greedy / broke: 57
- greedy / thirst: 12
- greedy / thirst and starvation: 1
- cautious / starvation: 47
- cautious / broke: 33
- cautious / thirst and starvation: 1
- cautious / thirst: 18
- reckless / starvation: 77
- reckless / broke: 5
- reckless / thirst: 17
- reckless / thirst and starvation: 1
- smuggler / broke: 27
- smuggler / thirst and starvation: 1
- smuggler / thirst: 21
- smuggler / starvation: 51
- sarn / starvation: 35
- sarn / broke: 50
- sarn / thirst: 15

Runs that ever ran out of food or water:

- greedy: 99
- cautious: 99
- reckless: 100
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- sarn / food on Kaleth / dock: 15
- cautious / food on Kaleth / dock: 11
- smuggler / food on Moraq / dock: 11
- reckless / food on Brineford-Moraq / Sandstorm: 10
- cautious / water on Kharûn-Kaleth / Heat: 10
- smuggler / water on Veythar-Ghorath / Heat: 9
- sarn / food on Kaleth-Kharûn / Heat: 8
- sarn / food on Kaleth-Kharûn / Clear: 8
- sarn / water on Kharûn-Kaleth / Heat: 8
- greedy / food on Kaleth / dock: 7
- greedy / food on Kaleth-Kharûn / Heat: 7
- greedy / food on Draven / dock: 6
- reckless / food on Brineford-Moraq / Wind: 6
- reckless / food on Brineford / dock: 5
- greedy / food on Kaleth-Kharûn / Wind: 5
- smuggler / food on Moraq-Brineford / Heat: 5
- sarn / food on Kaleth-Kharûn / Wind: 5
- reckless / food on Torvern / dock: 5
- reckless / food on Torvern-Brineford / Wind: 5
- greedy / water on Kharûn-Kaleth / Heat: 5
- cautious / food on Kaleth-Kharûn / Heat: 5
- smuggler / food on Brineford-Kharûn / Fog: 5
- reckless / food on Kaleth / dock: 4
- cautious / food on Kharûn-Kaleth / Heat: 4

## Smuggling

Smuggler median coin: 121. Greedy trader median coin: 7.
Smuggler fines per run: 0.23. Confiscations per run: 0.26. Fine coin per run: 7.1.

## Haggle

Haggle uses: 2635. Average coin saved per use: 3.47. Total coin saved: 9152.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 3.47 coin.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- stuck greedy seed 1012: step cap day 13 at Neth
- stuck cautious seed 2074: step cap day 40 at Zamath

Stuck: 2. Exceptions: 0. Unpaid event cargo: 157 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-02, TE-SF-03, TE-SF-04, TE-HL-04, TE-CO-02, TE-CO-04, TE-TR-01, TE-TR-02, TE-TR-03, TE-TR-04, TE-TR-05, TE-SF-05, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

Goods never traded: Rations, Shimmersteel Cookware, Brine Scrub, Sweet Bliss Pomegranates

Towns never visited: Ashar, Sorel

Mounts never owned: duzhu_2, duzhu_3, duzhu_4, duzhu_5, duzhu_6, pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: Haggler, Survivalist

Achievements never unlocked: ACH_FIRST_HEIRLOOM, ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Goods that came up far more than the rest: Khor Crafted Tools (359).
Towns that came up far more than the rest: Kharûn (500).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 1.

Units bought by the player bots:

- Khor Crafted Tools: 2167
- Finger Fungus: 893
- Scrubcast Resin: 848
- Sunburnt Brew: 637
- Frost Iron: 542
- Dream Lotus Nectar: 374
- Crimson Eyed Melon Juice: 339
- Water: 322
- Vek-kilned Pottery: 321
- Titan's Heart-rock: 314
- Clack Fiend Molt-skin: 179
- Lurkthorn Flesh: 169
- Mor Root: 168
- Pincer Beast Fur: 131
- Shimmersteel Jars: 125
- Dune Mollusk Pearls: 123
- Sea Water: 119
- Ishka Crafted Music Makers: 112
- Reth's Blood: 108
- Giant Duzhu Hide: 102
- Zar'Kun Sinew: 89
- Kel Eel Flesh: 84
- Water Witching Rods: 83
- Clack Fiend Larvae: 77
- Terrorshriek Talons: 63
- Moon Soaked Zethi-Bulb: 48
- Shimmersteel: 48
- Numbspindle: 35
- Sweetrock: 33
- Kelkris Feathers: 25
- Shimmersteel Fineware: 13
- Palestone Bricks: 10
- Eyes of Arkhul: 8
- Fire Salt: 8
- Hulv Bone: 5
- Sarn's Bane Liver: 5
- Living Lumber: 1

Units bought by rivals:

- Khor Crafted Tools: 45094
- Zar'Kun Sinew: 33941
- Fire Salt: 32570
- Numbspindle: 25230
- Sweetrock: 15323
- Finger Fungus: 14816
- Sweet Bliss Pomegranates: 14220
- Hulv Bone: 12709
- Kel Eel Flesh: 9401
- Clack Fiend Larvae: 9157
- Giant Duzhu Hide: 8047
- Palestone Bricks: 7758
- Scrubcast Resin: 6384
- Pincer Beast Fur: 5705
- Living Lumber: 4585
- Sunburnt Brew: 4565
- Water: 4537
- Clack Fiend Molt-skin: 3635
- Mor Root: 3321
- Sea Water: 3290
- Dune Mollusk Pearls: 2953
- Frost Iron: 2406
- Moon Soaked Zethi-Bulb: 1669
- Reth's Blood: 1649
- Eyes of Arkhul: 1570
- Titan's Heart-rock: 1471
- Crimson Eyed Melon Juice: 1267
- Sarn's Bane Liver: 1216
- Kelkris Feathers: 1116
- Terrorshriek Talons: 1070
- Shimmersteel Fineware: 1047
- Ishka Crafted Music Makers: 968
- Shimmersteel: 896
- Water Witching Rods: 889
- Shimmersteel Jars: 874
- Vek-kilned Pottery: 289
- Shimmersteel Cookware: 192
- Lurkthorn Flesh: 142
- Brine Scrub: 2

## Sea Water and water sell prices

Sea Water units hauled: 119. Sea Water units sold: 106.

| Town | Median water sell |
| --- | --- |
| Kharûn | 7 |
| Draven | 6 |
| Zamath | 7 |
| Thalor | 9 |
| Veythar | 6 |
| Ghorath | none |
| Ashar | none |
| Moraq | 10 |
| Torvern | 4 |
| Sorel | none |
| Kethra | 4 |
| Neth | 3 |
| Rukh | none |
| Ghûl | 4 |
| Westmark | 5 |
| Kaleth | 7 |
| Southmark | 9 |
| Highmark | 9 |
| Brineford | 6 |
| Ridgewatch | 9 |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 41 of 100 |
| cautious | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 93 of 100 |
| reckless | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 64 of 100 |
| smuggler | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 90 of 100 |
| sarn | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 58 of 100 |

ACH_BUY_LOW unlocks from a market sale: 303. From a tavern sale: 43. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 231383 coin. Tavern sales: 67301 coin. Event coin gained: 0.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 326 of 500 runs died of thirst or starvation, and 172 ended broke. 0 reached the day cap. The longest run lasted 55 days.
2. 498 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 0. The richest purse at the end of a run was 723 coin.
4. Smuggler median coin was 121 against greedy trader 7. Mount buys: 69. Agent hires: 3.
5. 157 runs held event cargo that was never paid for. Haggle saved 9152 coin. Stuck or thrown runs: 2.

## Rivals

Units moved by rivals per day across the map: 32.47 (285974 units over 8806 run-days).

Top goods rivals move:

- Khor Crafted Tools: 45094
- Zar'Kun Sinew: 33941
- Fire Salt: 32570
- Numbspindle: 25230
- Sweetrock: 15323
- Finger Fungus: 14816
- Sweet Bliss Pomegranates: 14220
- Hulv Bone: 12709

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 2. Recovered waits: 7353. Never recovered: 1375.
Of the stock that came back after a player buy, 46847 units came from the town's own refill and 718 units came from rival deliveries, and 399 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 4. Recovered waits: 6840. Never recovered: 643.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 26 coin.
A rival bought the same good at the same town on the same day as the bot: 11.0% (959 of 8728 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.25 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

