# Playtest bots v6, 31 December 2026

The batch finished.

## v5 and v6

| Measure | v5 | v6 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 4 |
| neighbouring buy-price gap, 90th percentile | 26 | 39 |
| median profit per trade leg | 7 | 13 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 3 | 2 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 4 | 3 |
| rival units moved per day | 31.85 | 10.10 |

| Style | v5 deaths | v6 deaths | v5 broke | v6 broke | v5 coin d10 | v6 coin d10 | v5 coin d25 | v6 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 27 | 92 | 73 | 8 | 203 | 270 | 346 | 420 |
| cautious | 27 | 91 | 73 | 9 | 96 | 246 | 208 | 475 |
| reckless | 56 | 89 | 42 | 9 | 148 | 302 | 302 | 487 |
| smuggler | 18 | 36 | 82 | 64 | 77 | 77 | 97 | 97 |
| sarn | 11 | 24 | 89 | 76 | 87 | 75 | 4 | 20 |

## Findings about the game

- Median profit per trade leg: 13 coin.
- Bought units sold at a loss: 18.8% (3515 of 18672).
- Average price rise per unit bought: 1.36 coin.
- Legs where a full lean kit ran dry:
  - food on Draven-Kharûn / Fog day 2: 1
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 423 of 500 runs, weight 1.0.
  - TE-WX-02 appeared in 419 of 500 runs, weight 1.0.
  - TE-ST-03 appeared in 418 of 500 runs, weight 1.0.
  - TE-WX-01 appeared in 403 of 500 runs, weight 1.0.
  - TE-ST-01 appeared in 358 of 500 runs, weight 1.0.
  - SS-01 appeared in 336 of 500 runs, weight 1.0.
  - TE-CL-01 appeared in 192 of 500 runs, weight 1.0.
  - TE-CL-02 appeared in 192 of 500 runs, weight 1.0.

## Events by trigger

Weather cards: 6306. Biome cards: 2974. Transition cards: 6. Rival cards: 72. Scripted cards: 0.

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-02, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-02, TE-RV-08, TE-RV-09

## Decay guards and decay loss

Decay guards bought: 0 AP 6270, 1 AP 10, 2 AP 26.
Coin lost to decay per run: median 11, 90th percentile 41.

## Mount buys

- greedy: 91 runs bought a mount. Owned: thrask_1 100, thrask_2 54, thrask_4 21, thrask_3 41, duzhu_2 11, thrask_5 17, duzhu_1 16, thrask_6 6, duzhu_3 6, duzhu_5 1.
- cautious: 93 runs bought a mount. Owned: thrask_1 100, thrask_3 43, thrask_5 17, duzhu_3 4, thrask_2 62, thrask_4 24, duzhu_1 10, duzhu_2 7, thrask_6 1, duzhu_5 1, duzhu_4 1.
- reckless: 99 runs bought a mount. Owned: thrask_1 100, thrask_2 57, thrask_4 43, duzhu_1 23, thrask_5 23, thrask_6 11, thrask_3 38, duzhu_3 10, duzhu_5 4, duzhu_2 15, duzhu_4 6, duzhu_6 1.
- smuggler: 75 runs bought a mount. Owned: thrask_1 100, thrask_2 67, thrask_3 8, thrask_4 4, thrask_5 2, duzhu_1 1, duzhu_3 1.
- sarn: 79 runs bought a mount. Owned: thrask_1 100, thrask_2 60, thrask_3 19.

## Day-25 and day-50 purse ceiling

| Style | Day 25 best | Day 25 90th | Day 50 best | Day 50 90th |
| --- | --- | --- | --- | --- |
| greedy | 1218 | 733 | none reached | none reached |
| cautious | 807 | 807 | none reached | none reached |
| reckless | 837 | 589 | none reached | none reached |
| smuggler | 264 | 152 | none reached | none reached |
| sarn | 126 | 126 | none reached | none reached |

## Market shocks

- SH-01: 325
- SH-02: 324
- SH-03: 286
- SH-04: 289
- SH-05: 335
- SH-06: 314
- SH-07: 310
- SH-08: 314
- SH-09: 303
- SH-10: 289
- SH-11: 276
- SH-12: 313
- SH-13: 328
- SH-14: 288
- SH-15: 295
- SH-16: 273

Coin made by bots on shocked goods: 2933.

## Rival sweeps and workshop output

Rival sweeps per run: 16.42 (8210 sweeps over 500 runs).

| Workshop | Output | Trickle inputs used | Player inputs sold |
| --- | --- | --- | --- |
| Kharûn Shimmersteel Jars | 20366 | 38232 | 0 |
| Thalor Shimmersteel Cookware | 13750 | 27500 | 0 |
| Veythar Shimmersteel Fineware | 7048 | 7048 | 0 |
| Zamath Water Witching Rods | 2061 | 483 | 3 |
| Ghûl Hulv Bone | 12012 | 11967 | 0 |


Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 359.9 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 270 | 90 | 547 |
| greedy | 25 | 420 | 116 | 733 |
| greedy | 50 | none reached |  |  |
| greedy | 100 | none reached |  |  |
| cautious | 10 | 246 | 89 | 496 |
| cautious | 25 | 475 | 69 | 807 |
| cautious | 50 | none reached |  |  |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 302 | 78 | 508 |
| reckless | 25 | 487 | 276 | 589 |
| reckless | 50 | none reached |  |  |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 77 | 3 | 276 |
| smuggler | 25 | 97 | 28 | 152 |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 75 | 9 | 273 |
| sarn | 25 | 20 | 1 | 126 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 270 | below | 420 | below |
| cautious | 246 | below | 475 | below |
| reckless | 302 | below | 487 | below |
| smuggler | 77 | below | 97 | below |
| sarn | 75 | below | 20 | below |

## How runs end

Endings:

- greedy / death: 92
- greedy / broke: 8
- cautious / broke: 9
- cautious / death: 91
- reckless / death: 89
- reckless / broke: 9
- reckless / stuck: 2
- smuggler / death: 36
- smuggler / broke: 64
- sarn / broke: 76
- sarn / death: 24

Death causes:

- greedy / thirst: 73
- greedy / starvation: 15
- greedy / broke: 8
- greedy / thirst and starvation: 4
- cautious / broke: 9
- cautious / starvation: 22
- cautious / thirst: 67
- cautious / thirst and starvation: 2
- reckless / thirst: 60
- reckless / broke: 9
- reckless / starvation: 29
- smuggler / starvation: 19
- smuggler / broke: 64
- smuggler / thirst: 17
- sarn / broke: 76
- sarn / thirst: 18
- sarn / starvation: 6

Runs that ever ran out of food or water:

- greedy: 100
- cautious: 100
- reckless: 98
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- cautious / water on Kharûn-Kaleth / Heat: 18
- greedy / water on Kharûn-Kaleth / Heat: 16
- sarn / food on Kharûn / dock: 13
- cautious / water on Kharûn-Draven / Wind: 11
- reckless / water on Kharûn-Kaleth / Heat: 11
- smuggler / food on Moraq-Brineford / Sandstorm: 9
- greedy / water on Draven / dock: 8
- greedy / water on Kharûn-Draven / Wind: 8
- sarn / food on Kaleth-Kharûn / Sandstorm: 8
- smuggler / food on Moraq / dock: 8
- smuggler / food on Moraq-Brineford / Wind: 8
- smuggler / food on Moraq-Brineford / Heat: 7
- reckless / water on Kharûn-Draven / Wind: 7
- sarn / food on Kharûn-Kaleth / Wind: 6
- reckless / food on Kaleth-Kharûn / Wind: 6
- sarn / water on Kaleth / dock: 6
- reckless / water on Kharûn-Draven / Clear: 6
- greedy / water on Kharûn-Kaleth / Sandstorm: 5
- cautious / water on Highmark / dock: 5
- sarn / food on Kaleth-Kharûn / Clear: 5
- sarn / water on Kharûn-Draven / Clear: 5
- sarn / food on Kaleth / dock: 5
- smuggler / water on Veythar-Ghorath / Heat: 5
- greedy / water on Kharûn-Draven / Clear: 5

## Smuggling

Smuggler median coin: 4. Greedy trader median coin: 251.
Smuggler fines per run: 0.08. Confiscations per run: 0.14. Fine coin per run: 0.8.

## Haggle

Haggle uses: 7794. Average coin saved per use: 4.26. Total coin saved: 33204.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 4.26 coin.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- stuck reckless seed 3053: step cap day 12 at Rukh
- stuck reckless seed 3100: step cap day 19 at Rukh

Stuck: 2. Exceptions: 0. Unpaid event cargo: 41 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-02, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-02, TE-RV-08, TE-RV-09

Goods never traded: Rations, Shimmersteel, Shimmersteel Cookware, Palestone Bricks, Fire Salt, Sweetrock, Eyes of Arkhul, Terrorshriek Talons, Kelkris Feathers

Towns never visited: Thalor, Ashar, Torvern, Sorel, Neth, Ghûl, Ridgewatch

Mounts never owned: pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: none.

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Events that came up far more than the rest: TE-SC-04 (423).
Goods that came up far more than the rest: Khor Crafted Tools (500).
Towns that came up far more than the rest: Kharûn (500).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 2.
Median cargo fill at departure: 5 slots and 9 weight.

Units bought by the player bots:

- Shimmersteel Jars: 4711
- Khor Crafted Tools: 3767
- Finger Fungus: 3473
- Frost Iron: 2506
- Sea Water: 846
- Scrubcast Resin: 830
- Lurkthorn Flesh: 451
- Pincer Beast Fur: 429
- Dream Lotus Nectar: 337
- Sunburnt Brew: 318
- Dune Mollusk Pearls: 286
- Numbspindle: 270
- Crimson Eyed Melon Juice: 257
- Mor Root: 256
- Vek-kilned Pottery: 230
- Titan's Heart-rock: 216
- Clack Fiend Molt-skin: 168
- Ishka Crafted Music Makers: 156
- Water: 145
- Clack Fiend Larvae: 114
- Moon Soaked Zethi-Bulb: 102
- Shimmersteel Fineware: 87
- Sarn's Bane Liver: 77
- Living Lumber: 41
- Zar'Kun Sinew: 35
- Kel Eel Flesh: 33
- Hulv Bone: 28
- Sweet Bliss Pomegranates: 27
- Giant Duzhu Hide: 14
- Water Witching Rods: 12
- Reth's Blood: 1
- Brine Scrub: 1

Units bought by rivals:

- Dune Mollusk Pearls: 13409
- Numbspindle: 9037
- Palestone Bricks: 6627
- Shimmersteel Jars: 5364
- Sweet Bliss Pomegranates: 4763
- Shimmersteel Cookware: 4617
- Pincer Beast Fur: 4090
- Vek-kilned Pottery: 3232
- Hulv Bone: 3086
- Sarn's Bane Liver: 2675
- Finger Fungus: 2314
- Eyes of Arkhul: 2240
- Titan's Heart-rock: 1252
- Fire Salt: 1176
- Reth's Blood: 956
- Sunburnt Brew: 881
- Zar'Kun Sinew: 824
- Crimson Eyed Melon Juice: 819
- Water: 759
- Sweetrock: 752
- Water Witching Rods: 735
- Living Lumber: 715
- Shimmersteel Fineware: 665
- Clack Fiend Molt-skin: 608
- Mor Root: 592
- Ishka Crafted Music Makers: 571
- Kel Eel Flesh: 548
- Khor Crafted Tools: 515
- Kelkris Feathers: 488
- Frost Iron: 97
- Terrorshriek Talons: 93
- Brine Scrub: 12

## Sea Water and water sell prices

Sea Water units hauled: 846. Sea Water units sold: 774.

| Town | Median water sell |
| --- | --- |
| Kharûn | 9 |
| Draven | 7 |
| Zamath | 4 |
| Thalor | none |
| Veythar | 6 |
| Ghorath | none |
| Ashar | none |
| Moraq | 9 |
| Torvern | none |
| Sorel | none |
| Kethra | 4 |
| Neth | none |
| Rukh | none |
| Ghûl | none |
| Westmark | 5 |
| Kaleth | 6 |
| Southmark | 9 |
| Highmark | 9 |
| Brineford | 6 |
| Ridgewatch | none |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 10 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 100 of 100 |
| cautious | 4 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 99 of 100 |
| reckless | 5 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 100 of 100 |
| smuggler | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 88 of 100 |
| sarn | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 82 of 100 |

ACH_BUY_LOW unlocks from a market sale: 467. From a tavern sale: 2. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 710405 coin. Tavern sales: 25723 coin. Event coin gained: 30.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 332 of 500 runs died of thirst or starvation, and 166 ended broke. 0 reached the day cap. The longest run lasted 41 days.
2. 498 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 19. The richest purse at the end of a run was 1593 coin.
4. Smuggler median coin was 4 against greedy trader 251. Mount buys: 437. Agent hires: 30.
5. 41 runs held event cargo that was never paid for. Haggle saved 33204 coin. Stuck or thrown runs: 2.

## Rivals

Units moved by rivals per day across the map: 10.10 (74512 units over 7380 run-days).

Top goods rivals move:

- Dune Mollusk Pearls: 13409
- Numbspindle: 9037
- Palestone Bricks: 6627
- Shimmersteel Jars: 5364
- Sweet Bliss Pomegranates: 4763
- Shimmersteel Cookware: 4617
- Pincer Beast Fur: 4090
- Vek-kilned Pottery: 3232

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 2. Recovered waits: 18483. Never recovered: 1741.
Of the stock that came back after a player buy, 80470 units came from the town's own refill and 124 units came from rival deliveries, and 9400 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 3. Recovered waits: 14400. Never recovered: 3498.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 39 coin.
A rival bought the same good at the same town on the same day as the bot: 1.8% (372 of 20224 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.45 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- dock rest: 48 hours (`dockRestHours`); habitual route chance 0.80; sweep chance 0.25
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

