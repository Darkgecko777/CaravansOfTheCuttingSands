# Playtest bots v8, 31 December 2026

The batch finished.

## v7 and v8

| Measure | v7 | v8 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 4 |
| neighbouring buy-price gap, 90th percentile | 42 | 42 |
| median profit per trade leg | 18 | 21 |
| average price rise per unit bought | 1.68 | 1.05 |
| greedy day-25 coin plus cargo | 677 | 575 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 3 | 2 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 6 | 7 |
| rival units moved per day | 10.41 | 7.05 |

| Style | v7 deaths | v8 deaths | v7 thirst | v8 thirst | v7 broke | v8 broke | v7 coin d10 | v8 coin d10 | v7 coin d25 | v8 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 62 | 1 | 56 | 1 | 37 | 1 | 218 | 251 | 398 | 437 |
| cautious | 49 | 0 | 41 | 0 | 49 | 0 | 182 | 212 | 418 | 470 |
| reckless | 61 | 0 | 53 | 0 | 2 | 2 | 339 | 337 | 582 | 504 |
| smuggler | 26 | 2 | 20 | 0 | 71 | 23 | 79 | 56 | 56 | 25 |
| sarn | 17 | 0 | 16 | 0 | 80 | 21 | 211 | 238 | 112 | 315 |
| planner | 15 | 0 | 11 | 0 | 75 | 20 | 237 | 153 | 264 | 248 |

## Findings about the game

- Median profit per trade leg: 21 coin.
- Bought units sold at a loss: 6.6% (3322 of 50374).
- Average price rise per unit bought: 1.05 coin.
- Legs where a full lean kit ran dry:
  - none
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 146 of 150 runs, weight 1.0.
  - TE-WX-01 appeared in 145 of 150 runs, weight 1.0.
  - TE-ST-03 appeared in 144 of 150 runs, weight 1.0.
  - TE-WX-02 appeared in 142 of 150 runs, weight 1.0.
  - SS-01 appeared in 141 of 150 runs, weight 1.0.
  - TE-ST-01 appeared in 141 of 150 runs, weight 1.0.
  - TE-RW-03 appeared in 126 of 150 runs, weight 1.0.
  - CA-08 appeared in 124 of 150 runs, weight 1.0.

## Why v6 loads stopped early

Buying stopped early for three reasons. SimulateLoad applied decay and refused a load when no unit stayed non-negative after decay, so BuyGoods bought nothing even when a unit still broke even on sale against buy. DestSale used the last seen sell and did not climb the destination shelf, while the origin buy price climbed, so later units failed sale against buy. SellUnwanted dumped cargo whenever coin fell below two full kit refills, even when the planned destination still paid more. v7 keeps adding units while any unit at least breaks even at the planned destination, after the kit reserve, until slots or weight run out.

## Events by trigger

Weather cards: 10497. Biome cards: 4970. Transition cards: 12. Rival cards: 43. Scripted cards: 0.

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-02, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-01, TE-RV-02, TE-RV-04, TE-RV-06, TE-RV-07, TE-RV-08, TE-RV-09

## Decay guards and decay loss

Decay guards bought: 0 AP 10446, 1 AP 15, 2 AP 36.
Coin lost to decay per run: median 166, 90th percentile 299.

## Mount buys

- greedy: 25 runs bought a mount. Owned: thrask_1 25, thrask_5 6, duzhu_1 14, duzhu_4 9, pincer_3 4, thrask_2 16, thrask_4 8, thrask_6 3, duzhu_5 12, duzhu_2 12, duzhu_3 13, pincer_2 5, thrask_3 9, duzhu_6 5, pincer_5 1, pincer_1 9, pincer_4 1, pincer_6 1.
- cautious: 25 runs bought a mount. Owned: thrask_1 25, thrask_3 16, duzhu_1 15, duzhu_2 9, duzhu_5 15, pincer_2 11, thrask_5 5, duzhu_3 9, pincer_1 7, thrask_2 18, thrask_4 7, pincer_4 2, pincer_3 5, duzhu_6 4, duzhu_4 9, thrask_6 2, pincer_6 2, pincer_5 2.
- reckless: 25 runs bought a mount. Owned: thrask_1 25, thrask_2 17, thrask_3 11, thrask_4 11, duzhu_1 8, duzhu_3 9, duzhu_4 8, duzhu_5 9, pincer_5 3, thrask_6 3, duzhu_6 3, pincer_1 12, thrask_5 8, pincer_4 6, pincer_2 7, duzhu_2 10, pincer_3 7.
- smuggler: 24 runs bought a mount. Owned: thrask_1 25, thrask_2 20, thrask_4 8, thrask_3 10, thrask_5 2, duzhu_1 5, duzhu_2 3, duzhu_4 2, duzhu_3 2, thrask_6 1.
- sarn: 25 runs bought a mount. Owned: thrask_1 25, thrask_2 16, thrask_4 12, thrask_3 15, duzhu_1 7, duzhu_2 9, thrask_5 9, duzhu_3 9, duzhu_5 2, thrask_6 5, duzhu_4 6, duzhu_6 2.
- planner: 25 runs bought a mount. Owned: thrask_1 25, thrask_3 15, thrask_5 9, thrask_4 6, duzhu_1 10, duzhu_4 2, duzhu_3 3, duzhu_2 1, thrask_6 1, duzhu_5 1.

## Day-25 and day-50 purse ceiling

| Style | Day 25 best | Day 25 90th | Day 50 best | Day 50 90th |
| --- | --- | --- | --- | --- |
| greedy | 826 | 696 | 2404 | 1691 |
| cautious | 802 | 731 | 2153 | 1840 |
| reckless | 861 | 748 | 3178 | 2842 |
| smuggler | 159 | 138 | 1078 | 178 |
| sarn | 777 | 704 | 715 | 556 |
| planner | 602 | 478 | 1110 | 504 |

## Market shocks

- SH-01: 411
- SH-02: 434
- SH-03: 433
- SH-04: 418
- SH-05: 435
- SH-06: 414
- SH-07: 440
- SH-08: 430
- SH-09: 456
- SH-10: 430
- SH-11: 398
- SH-12: 431
- SH-13: 426
- SH-14: 423
- SH-15: 406
- SH-16: 387

Coin made by bots on shocked goods: 14863.

## Rival sweeps and workshop output

Rival sweeps per run: 20.88 (3132 sweeps over 150 runs).

| Workshop | Output | Trickle inputs used | Player inputs sold |
| --- | --- | --- | --- |
| Kharûn Shimmersteel Jars | 35929 | 71058 | 0 |
| Thalor Shimmersteel Cookware | 17351 | 34702 | 0 |
| Veythar Shimmersteel Fineware | 10616 | 10616 | 0 |
| Zamath Water Witching Rods | 1693 | 397 | 12 |
| Ghûl Hulv Bone | 12820 | 12805 | 12 |

## Coin plus cargo by day, runs still alive

Targets are about 800 at day 10 and about 2,000 at day 25. Only runs still alive on that day are counted.

| Style | Day | Median coin plus cargo | Alive runs | Target |
| --- | --- | --- | --- | --- |
| greedy | 1 | 400 | 25 |  |
| greedy | 5 | 323 | 25 |  |
| greedy | 10 | 336 | 25 | about 800 |
| greedy | 15 | 401 | 25 |  |
| greedy | 20 | 472 | 25 |  |
| greedy | 25 | 575 | 25 | about 2,000 |
| greedy | 50 | 1005 | 24 |  |
| cautious | 1 | 400 | 25 |  |
| cautious | 5 | 320 | 25 |  |
| cautious | 10 | 319 | 25 | about 800 |
| cautious | 15 | 396 | 25 |  |
| cautious | 20 | 464 | 25 |  |
| cautious | 25 | 585 | 25 | about 2,000 |
| cautious | 50 | 1591 | 25 |  |
| reckless | 1 | 400 | 25 |  |
| reckless | 5 | 323 | 25 |  |
| reckless | 10 | 428 | 25 | about 800 |
| reckless | 15 | 476 | 25 |  |
| reckless | 20 | 581 | 25 |  |
| reckless | 25 | 640 | 25 | about 2,000 |
| reckless | 50 | 2575 | 25 |  |
| smuggler | 1 | 400 | 25 |  |
| smuggler | 5 | 276 | 23 |  |
| smuggler | 10 | 220 | 21 | about 800 |
| smuggler | 15 | 211 | 19 |  |
| smuggler | 20 | 311 | 17 |  |
| smuggler | 25 | 286 | 13 | about 2,000 |
| smuggler | 50 | 219 | 7 |  |
| sarn | 1 | 400 | 25 |  |
| sarn | 5 | 325 | 25 |  |
| sarn | 10 | 331 | 25 | about 800 |
| sarn | 15 | 368 | 25 |  |
| sarn | 20 | 494 | 25 |  |
| sarn | 25 | 440 | 25 | about 2,000 |
| sarn | 50 | 542 | 15 |  |
| planner | 1 | 400 | 25 |  |
| planner | 5 | 119 | 25 |  |
| planner | 10 | 211 | 22 | about 800 |
| planner | 15 | 364 | 18 |  |
| planner | 20 | 463 | 16 |  |
| planner | 25 | 342 | 11 | about 2,000 |
| planner | 50 | 265 | 6 |  |

## Deaths by cause, and short departures

| Style | Deaths | Broke | Short departures |
| --- | --- | --- | --- |
| greedy | 1 | 1 | 0 |
| greedy / thirst | 1 |  |  |
| cautious | 0 | 0 | 0 |
| reckless | 0 | 2 | 0 |
| smuggler | 2 | 23 | 0 |
| smuggler / starvation | 2 |  |  |
| sarn | 0 | 21 | 0 |
| planner | 0 | 20 | 0 |

Departures made below the forecast need: 0.

## Median cargo fill and distinct goods

| Style | Median slots | Median weight | Median distinct goods |
| --- | --- | --- | --- |
| greedy | 7 | 18 | 2 |
| cautious | 7 | 18 | 2 |
| reckless | 7 | 17 | 2 |
| smuggler | 4 | 8 | 2 |
| sarn | 5 | 12 | 2 |
| planner | 3 | 6 | 2 |

## Planner against the simulated good player

| Day | Planner median coin | Sim good player |
| --- | --- | --- |
| 10 | 153 | 777 |
| 25 | 248 | 1930 |


Runs recorded: 150. Target per style: 25. Day cap: 100.
Seeds are 1001-1025 greedy, 2001-2025 cautious, 3001-3025 reckless, 4001-4025 smuggler, 5001-5025 Sarn, and 6001-6025 planner.
Wall time: 293.4 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 25 -styles greedy,cautious,reckless,smuggler,sarn,planner -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 251 | 51 | 419 |
| greedy | 25 | 437 | 248 | 696 |
| greedy | 50 | 822 | 243 | 1691 |
| greedy | 100 | 2124 | 989 | 2962 |
| cautious | 10 | 212 | 33 | 342 |
| cautious | 25 | 470 | 114 | 731 |
| cautious | 50 | 1396 | 767 | 1840 |
| cautious | 100 | 1675 | 373 | 2733 |
| reckless | 10 | 337 | 123 | 450 |
| reckless | 25 | 504 | 171 | 748 |
| reckless | 50 | 2226 | 1105 | 2842 |
| reckless | 100 | 2858 | 508 | 5827 |
| smuggler | 10 | 56 | 4 | 248 |
| smuggler | 25 | 25 | 0 | 138 |
| smuggler | 50 | 55 | 11 | 178 |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 238 | 44 | 408 |
| sarn | 25 | 315 | 129 | 704 |
| sarn | 50 | 326 | 53 | 556 |
| sarn | 100 | 959 | 340 | 1020 |
| planner | 10 | 153 | 14 | 418 |
| planner | 25 | 248 | 115 | 478 |
| planner | 50 | 178 | 80 | 504 |
| planner | 100 | 201 | 91 | 667 |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 251 | below | 437 | below |
| cautious | 212 | below | 470 | below |
| reckless | 337 | below | 504 | below |
| smuggler | 56 | below | 25 | below |
| sarn | 238 | below | 315 | below |
| planner | 153 | below | 248 | below |

## How runs end

Endings:

- greedy / day-limit: 23
- greedy / broke: 1
- greedy / death: 1
- cautious / day-limit: 25
- reckless / day-limit: 23
- reckless / broke: 2
- smuggler / death: 2
- smuggler / broke: 23
- sarn / broke: 21
- sarn / day-limit: 4
- planner / broke: 20
- planner / day-limit: 5

Death causes:

- greedy / broke: 1
- greedy / thirst: 1
- reckless / broke: 2
- smuggler / starvation: 2
- smuggler / broke: 23
- sarn / broke: 21
- planner / broke: 20

Runs that ever ran out of food or water:

- greedy: 2
- reckless: 1
- smuggler: 7
- sarn: 7
- planner: 6

Legs and weather when a store first ran dry:

- planner / food on Kharûn / dock: 3
- smuggler / food on Kharûn-Brineford / Fog: 2
- sarn / food on Kaleth / dock: 2
- greedy / food on Kaleth / dock: 1
- planner / food on Kharûn-Kaleth / Wind: 1
- sarn / food on Kaleth-Kharûn / Wind: 1
- sarn / food on Kharûn-Kaleth / Heat: 1
- sarn / food on Kharûn / dock: 1
- sarn / water on Kaleth-Kharûn / Heat: 1
- sarn / food on Kharûn-Kaleth / Clear: 1
- smuggler / water on Veythar-Ghorath / Heat: 1
- smuggler / water on Veythar-Ghorath / Wind: 1
- smuggler / water on Moraq / dock: 1
- smuggler / water+food on Veythar-Ghorath / Clear: 1
- smuggler / food on Ghorath / dock: 1
- reckless / water on Kharûn-Kaleth / Sandstorm: 1
- greedy / water on Draven-Kharûn / Heat: 1
- planner / food on Westmark / dock: 1
- planner / food on Draven / dock: 1

## Smuggling

Smuggler median coin: 3. Greedy trader median coin: 2100.
Smuggler fines per run: 0.84. Confiscations per run: 0.76. Fine coin per run: 9.0.

## Haggle

Haggle uses: 14052. Average coin saved per use: 6.75. Total coin saved: 94866.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 6.75 coin.

## Sarn ending

- greedy: 0 of 25 reached the ending, none.
- cautious: 0 of 25 reached the ending, none.
- reckless: 0 of 25 reached the ending, none.
- smuggler: 0 of 25 reached the ending, none.
- sarn: 0 of 25 reached the ending, none.
- planner: 0 of 25 reached the ending, none.

## Stuck runs, exceptions, and impossible states


Stuck: 0. Exceptions: 0. Unpaid event cargo: 28 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-02, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-01, TE-RV-02, TE-RV-04, TE-RV-06, TE-RV-07, TE-RV-08, TE-RV-09

Goods never traded: Rations, Shimmersteel, Palestone Bricks, Fire Salt, Sweetrock, Terrorshriek Talons, Kelkris Feathers, Ishka Crafted Music Makers

Towns never visited: Thalor, Ashar, Torvern, Sorel, Neth, Ridgewatch

Mounts never owned: none.

Agents never hired: none.

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Goods that came up far more than the rest: Frost Iron (147).
Towns that came up far more than the rest: Kharûn (150).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 2.
Median cargo fill at departure: 5 slots and 12 weight.

Units bought by the player bots:

- Shimmersteel Jars: 17365
- Khor Crafted Tools: 10472
- Finger Fungus: 9537
- Frost Iron: 8253
- Scrubcast Resin: 1302
- Lurkthorn Flesh: 717
- Dream Lotus Nectar: 547
- Living Lumber: 530
- Vek-kilned Pottery: 451
- Crimson Eyed Melon Juice: 428
- Titan's Heart-rock: 422
- Mor Root: 339
- Dune Mollusk Pearls: 330
- Water Witching Rods: 194
- Clack Fiend Molt-skin: 158
- Numbspindle: 116
- Shimmersteel Fineware: 98
- Sea Water: 74
- Sweet Bliss Pomegranates: 72
- Moon Soaked Zethi-Bulb: 58
- Sunburnt Brew: 54
- Water: 54
- Hulv Bone: 49
- Sarn's Bane Liver: 22
- Giant Duzhu Hide: 21
- Shimmersteel Cookware: 18
- Zar'Kun Sinew: 12
- Brine Scrub: 7
- Kel Eel Flesh: 4
- Pincer Beast Fur: 2
- Eyes of Arkhul: 2
- Reth's Blood: 1
- Clack Fiend Larvae: 1

Units bought by rivals:

- Dune Mollusk Pearls: 12648
- Shimmersteel Jars: 8643
- Shimmersteel Cookware: 6781
- Sweet Bliss Pomegranates: 6422
- Numbspindle: 4767
- Sarn's Bane Liver: 4651
- Terrorshriek Talons: 3960
- Sweetrock: 3776
- Hulv Bone: 3100
- Pincer Beast Fur: 3035
- Eyes of Arkhul: 2818
- Crimson Eyed Melon Juice: 2804
- Mor Root: 2776
- Water: 1662
- Ishka Crafted Music Makers: 1524
- Fire Salt: 928
- Titan's Heart-rock: 792
- Finger Fungus: 738
- Kelkris Feathers: 656
- Frost Iron: 446
- Palestone Bricks: 440
- Water Witching Rods: 434
- Vek-kilned Pottery: 432
- Living Lumber: 422
- Kel Eel Flesh: 289
- Khor Crafted Tools: 235
- Shimmersteel Fineware: 188
- Reth's Blood: 167
- Giant Duzhu Hide: 107
- Brine Scrub: 74
- Sunburnt Brew: 72
- Zar'Kun Sinew: 57
- Clack Fiend Molt-skin: 8
- Scrubcast Resin: 2

## Sea Water and water sell prices

Sea Water units hauled: 74. Sea Water units sold: 58.

| Town | Median water sell |
| --- | --- |
| Kharûn | 9 |
| Draven | 9 |
| Zamath | 9 |
| Thalor | none |
| Veythar | 9 |
| Ghorath | none |
| Ashar | none |
| Moraq | 9 |
| Torvern | none |
| Sorel | none |
| Kethra | 4 |
| Neth | none |
| Rukh | none |
| Ghûl | 9 |
| Westmark | 6 |
| Kaleth | 9 |
| Southmark | 9 |
| Highmark | 9 |
| Brineford | 6 |
| Ridgewatch | none |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 24 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| cautious | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| reckless | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| smuggler | 0 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 23 of 25 |
| sarn | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| planner | 0 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |

ACH_BUY_LOW unlocks from a market sale: 141. From a tavern sale: 7. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 2427955 coin. Tavern sales: 63343 coin. Event coin gained: 15.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 3 of 150 runs died of thirst or starvation, and 67 ended broke. 80 reached the day cap. The longest run lasted 100 days.
2. 23 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 101. The richest purse at the end of a run was 6518 coin.
4. Smuggler median coin was 3 against greedy trader 2100. Mount buys: 149. Agent hires: 61.
5. 28 runs held event cargo that was never paid for. Haggle saved 94866 coin. Stuck or thrown runs: 0.

## Rivals

Units moved by rivals per day across the map: 7.05 (75854 units over 10753 run-days).

Top goods rivals move:

- Dune Mollusk Pearls: 12648
- Shimmersteel Jars: 8643
- Shimmersteel Cookware: 6781
- Sweet Bliss Pomegranates: 6422
- Numbspindle: 4767
- Sarn's Bane Liver: 4651
- Terrorshriek Talons: 3960
- Sweetrock: 3776

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 2. Recovered waits: 50042. Never recovered: 1668.
Of the stock that came back after a player buy, 308322 units came from the town's own refill and 1026 units came from rival deliveries, and 7582 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 7. Recovered waits: 42102. Never recovered: 8214.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 42 coin.
A rival bought the same good at the same town on the same day as the bot: 2.3% (1213 of 51710 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.45 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- dock rest: 48 hours (`dockRestHours`); habitual route chance 0.80; sweep chance 0.25
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

