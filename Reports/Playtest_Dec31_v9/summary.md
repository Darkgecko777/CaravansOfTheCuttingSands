# Playtest bots v9, 31 December 2026

The batch finished.

## v8 and v9

| Measure | v8 | v9 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 5 |
| neighbouring buy-price gap, 90th percentile | 42 | 75 |
| median profit per trade leg | 21 | 16 |
| average price rise per unit bought | 1.05 | 0.83 |
| greedy day-25 coin plus cargo | 575 | 781 |
| units sold at a loss | 6.6% | 7.9% |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 2 | 3 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 7 | 6 |
| rival units moved per day | 7.05 | 6.88 |

| Style | v8 deaths | v9 deaths | v8 thirst | v9 thirst | v8 broke | v9 broke | v8 coin d10 | v9 coin d10 | v8 coin d25 | v9 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 1 | 0 | 1 | 0 | 1 | 0 | 251 | 227 | 437 | 513 |
| cautious | 0 | 1 | 0 | 0 | 0 | 1 | 212 | 251 | 470 | 613 |
| reckless | 0 | 0 | 0 | 0 | 2 | 0 | 337 | 324 | 504 | 761 |
| smuggler | 2 | 3 | 0 | 0 | 23 | 19 | 56 | 23 | 25 | 10 |
| sarn | 0 | 1 | 0 | 0 | 21 | 22 | 238 | 264 | 315 | 488 |
| planner | 0 | 0 | 0 | 0 | 20 | 14 | 153 | 344 | 248 | 425 |

## Findings about the game

- Median profit per trade leg: 16 coin.
- Bought units sold at a loss: 7.9% (5456 of 69017).
- Average price rise per unit bought: 0.83 coin.
- Legs where a full lean kit ran dry:
  - none
- Overrepresented events, with weights:
  - TE-ST-03 appeared in 143 of 150 runs, weight 1.0.
  - TE-WX-01 appeared in 143 of 150 runs, weight 1.0.
  - TE-WX-02 appeared in 141 of 150 runs, weight 1.0.
  - TE-SC-04 appeared in 141 of 150 runs, weight 1.0.
  - SS-01 appeared in 136 of 150 runs, weight 1.0.
  - TE-ST-01 appeared in 132 of 150 runs, weight 1.0.
  - TE-RW-03 appeared in 125 of 150 runs, weight 1.0.
  - CA-08 appeared in 123 of 150 runs, weight 1.0.

## Why v6 loads stopped early

Buying stopped early for three reasons. SimulateLoad applied decay and refused a load when no unit stayed non-negative after decay, so BuyGoods bought nothing even when a unit still broke even on sale against buy. DestSale used the last seen sell and did not climb the destination shelf, while the origin buy price climbed, so later units failed sale against buy. SellUnwanted dumped cargo whenever coin fell below two full kit refills, even when the planned destination still paid more. v7 keeps adding units while any unit at least breaks even at the planned destination, after the kit reserve, until slots or weight run out.

## Events by trigger

Weather cards: 10929. Biome cards: 5314. Transition cards: 2. Rival cards: 38. Scripted cards: 0.

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, FU-01, WM-04, TE-TR-02, TE-TR-03, TE-TR-04, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-02, TE-RV-04, TE-RV-06, TE-RV-07, TE-RV-09

## Decay guards and decay loss

Decay guards bought: 0 AP 10868, 1 AP 17, 2 AP 44.
Coin lost to decay per run: median 179, 90th percentile 340.

## Mount buys

- greedy: 25 runs bought a mount. Owned: thrask_1 25, thrask_5 6, duzhu_1 10, duzhu_6 6, pincer_2 10, pincer_3 9, thrask_2 16, thrask_4 8, thrask_6 2, duzhu_5 10, pincer_5 5, duzhu_2 9, pincer_6 5, thrask_3 9, duzhu_4 10, pincer_1 9, duzhu_3 10, pincer_4 6.
- cautious: 25 runs bought a mount. Owned: thrask_1 25, thrask_3 16, duzhu_1 14, duzhu_4 9, pincer_3 11, pincer_5 3, thrask_5 5, duzhu_3 6, duzhu_5 13, pincer_2 10, thrask_2 17, thrask_4 7, pincer_4 5, duzhu_2 5, duzhu_6 5, pincer_1 8, pincer_6 2.
- reckless: 25 runs bought a mount. Owned: thrask_1 25, thrask_2 17, thrask_3 11, thrask_4 9, duzhu_1 10, duzhu_4 11, pincer_1 12, pincer_5 10, thrask_6 4, duzhu_5 9, duzhu_6 5, thrask_5 8, duzhu_3 7, pincer_4 7, duzhu_2 10, pincer_3 6, pincer_2 3, pincer_6 1.
- smuggler: 25 runs bought a mount. Owned: thrask_1 25, thrask_2 20, thrask_4 5, duzhu_1 3, duzhu_4 3, thrask_5 4, duzhu_2 4, thrask_3 9, duzhu_3 3, thrask_6 1.
- sarn: 25 runs bought a mount. Owned: thrask_1 25, thrask_2 15, duzhu_1 8, thrask_3 13, thrask_4 11, duzhu_4 6, duzhu_5 2, thrask_5 9, duzhu_3 4, duzhu_6 3, duzhu_2 5, thrask_6 1.
- planner: 25 runs bought a mount. Owned: thrask_1 25, thrask_3 15, thrask_5 11, duzhu_5 5, pincer_3 5, duzhu_1 9, duzhu_3 8, thrask_4 6, duzhu_2 5, pincer_1 4, duzhu_4 3, pincer_5 1, duzhu_6 3, pincer_2 3, thrask_6 1, pincer_4 1.

## Day-25 and day-50 purse ceiling

| Style | Day 25 best | Day 25 90th | Day 50 best | Day 50 90th |
| --- | --- | --- | --- | --- |
| greedy | 934 | 798 | 3856 | 3715 |
| cautious | 895 | 874 | 4511 | 4019 |
| reckless | 1051 | 1000 | 5488 | 4717 |
| smuggler | 414 | 269 | 208 | 188 |
| sarn | 1028 | 842 | 971 | 928 |
| planner | 1140 | 1065 | 2808 | 2288 |

## Market shocks

- SH-01: 416
- SH-02: 432
- SH-03: 438
- SH-04: 421
- SH-05: 441
- SH-06: 427
- SH-07: 450
- SH-08: 436
- SH-09: 456
- SH-10: 440
- SH-11: 409
- SH-12: 437
- SH-13: 442
- SH-14: 434
- SH-15: 414
- SH-16: 395

Coin made by bots on shocked goods: 18778.

## Rival sweeps and workshop output

Rival sweeps per run: 19.30 (2895 sweeps over 150 runs).

| Workshop | Output | Trickle inputs used | Player inputs sold |
| --- | --- | --- | --- |
| Kharûn Shimmersteel Jars | 37650 | 74380 | 0 |
| Thalor Shimmersteel Cookware | 13649 | 27298 | 0 |
| Veythar Shimmersteel Fineware | 10801 | 10801 | 0 |
| Zamath Water Witching Rods | 238 | 43 | 38 |
| Ghûl Hulv Bone | 12777 | 12759 | 24 |

## Coin plus cargo by day, runs still alive

Targets are about 800 at day 10 and about 2,000 at day 25. Only runs still alive on that day are counted.

| Style | Day | Median coin plus cargo | Alive runs | Target |
| --- | --- | --- | --- | --- |
| greedy | 1 | 400 | 25 |  |
| greedy | 5 | 438 | 25 |  |
| greedy | 10 | 467 | 25 | about 800 |
| greedy | 15 | 446 | 25 |  |
| greedy | 20 | 595 | 25 |  |
| greedy | 25 | 781 | 25 | about 2,000 |
| greedy | 50 | 2782 | 25 |  |
| cautious | 1 | 400 | 25 |  |
| cautious | 5 | 432 | 25 |  |
| cautious | 10 | 348 | 25 | about 800 |
| cautious | 15 | 520 | 25 |  |
| cautious | 20 | 573 | 25 |  |
| cautious | 25 | 788 | 25 | about 2,000 |
| cautious | 50 | 2805 | 24 |  |
| reckless | 1 | 400 | 25 |  |
| reckless | 5 | 407 | 25 |  |
| reckless | 10 | 548 | 25 | about 800 |
| reckless | 15 | 647 | 25 |  |
| reckless | 20 | 897 | 25 |  |
| reckless | 25 | 949 | 25 | about 2,000 |
| reckless | 50 | 2855 | 25 |  |
| smuggler | 1 | 400 | 25 |  |
| smuggler | 5 | 246 | 23 |  |
| smuggler | 10 | 185 | 21 | about 800 |
| smuggler | 15 | 218 | 16 |  |
| smuggler | 20 | 196 | 13 |  |
| smuggler | 25 | 128 | 12 | about 2,000 |
| smuggler | 50 | 234 | 6 |  |
| sarn | 1 | 400 | 25 |  |
| sarn | 5 | 436 | 25 |  |
| sarn | 10 | 377 | 25 | about 800 |
| sarn | 15 | 507 | 25 |  |
| sarn | 20 | 520 | 25 |  |
| sarn | 25 | 624 | 24 | about 2,000 |
| sarn | 50 | 861 | 5 |  |
| planner | 1 | 400 | 25 |  |
| planner | 5 | 198 | 25 |  |
| planner | 10 | 408 | 19 | about 800 |
| planner | 15 | 414 | 18 |  |
| planner | 20 | 488 | 15 |  |
| planner | 25 | 457 | 14 | about 2,000 |
| planner | 50 | 1537 | 12 |  |

## Deaths by cause, and short departures

| Style | Deaths | Broke | Short departures |
| --- | --- | --- | --- |
| greedy | 0 | 0 | 0 |
| cautious | 1 | 1 | 0 |
| cautious / starvation | 1 |  |  |
| reckless | 0 | 0 | 0 |
| smuggler | 3 | 19 | 0 |
| smuggler / starvation | 3 |  |  |
| sarn | 1 | 22 | 0 |
| sarn / starvation | 1 |  |  |
| planner | 0 | 14 | 0 |

Departures made below the forecast need: 0.

## Median cargo fill and distinct goods

| Style | Median slots | Median weight | Median distinct goods |
| --- | --- | --- | --- |
| greedy | 8 | 20 | 2 |
| cautious | 9 | 20 | 2 |
| reckless | 9 | 19 | 2 |
| smuggler | 4 | 7 | 2 |
| sarn | 5 | 13 | 2 |
| planner | 4 | 8 | 2 |

## Planner against the simulated good player

| Day | Planner median coin | Sim good player |
| --- | --- | --- |
| 10 | 344 | 777 |
| 25 | 425 | 1930 |


Runs recorded: 150. Target per style: 25. Day cap: 100.
Seeds are 1001-1025 greedy, 2001-2025 cautious, 3001-3025 reckless, 4001-4025 smuggler, 5001-5025 Sarn, and 6001-6025 planner.
Wall time: 259.4 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 25 -styles greedy,cautious,reckless,smuggler,sarn,planner -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 227 | 50 | 517 |
| greedy | 25 | 513 | 69 | 798 |
| greedy | 50 | 2525 | 683 | 3715 |
| greedy | 100 | 2989 | 1036 | 5534 |
| cautious | 10 | 251 | 96 | 522 |
| cautious | 25 | 613 | 271 | 874 |
| cautious | 50 | 2648 | 1167 | 4019 |
| cautious | 100 | 4218 | 944 | 6150 |
| reckless | 10 | 324 | 206 | 684 |
| reckless | 25 | 761 | 320 | 1000 |
| reckless | 50 | 2706 | 787 | 4717 |
| reckless | 100 | 4214 | 741 | 9798 |
| smuggler | 10 | 23 | 4 | 77 |
| smuggler | 25 | 10 | 1 | 269 |
| smuggler | 50 | 83 | 16 | 188 |
| smuggler | 100 | 296 | 185 | 457 |
| sarn | 10 | 264 | 73 | 464 |
| sarn | 25 | 488 | 65 | 842 |
| sarn | 50 | 587 | 140 | 928 |
| sarn | 100 | 849 | 849 | 1815 |
| planner | 10 | 344 | 245 | 529 |
| planner | 25 | 425 | 85 | 1065 |
| planner | 50 | 1323 | 133 | 2288 |
| planner | 100 | 1250 | 403 | 7190 |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 227 | below | 513 | below |
| cautious | 251 | below | 613 | below |
| reckless | 324 | below | 761 | below |
| smuggler | 23 | below | 10 | below |
| sarn | 264 | below | 488 | below |
| planner | 344 | below | 425 | below |

## How runs end

Endings:

- greedy / day-limit: 25
- cautious / day-limit: 23
- cautious / broke: 1
- cautious / death: 1
- reckless / day-limit: 25
- smuggler / death: 3
- smuggler / broke: 19
- smuggler / day-limit: 3
- sarn / broke: 22
- sarn / day-limit: 2
- sarn / death: 1
- planner / broke: 14
- planner / day-limit: 11

Death causes:

- cautious / broke: 1
- cautious / starvation: 1
- smuggler / starvation: 3
- smuggler / broke: 19
- sarn / broke: 22
- sarn / starvation: 1
- planner / broke: 14

Runs that ever ran out of food or water:

- cautious: 1
- smuggler: 8
- sarn: 10
- planner: 5

Legs and weather when a store first ran dry:

- sarn / food on Kharûn / dock: 3
- smuggler / food on Kharûn-Brineford / Fog: 2
- smuggler / water on Brineford / dock: 2
- sarn / food on Southmark / dock: 2
- cautious / food on Draven-Kharûn / Fog: 1
- planner / water on Kaleth / dock: 1
- planner / food on Kharûn / dock: 1
- planner / food on Ridgewatch / dock: 1
- sarn / water+food on Kharûn / dock: 1
- sarn / water on Kaleth-Kharûn / Sandstorm: 1
- sarn / water on Kaleth / dock: 1
- planner / food on Kaleth / dock: 1
- sarn / food on Kharûn-Kaleth / Clear: 1
- smuggler / food on Brineford / dock: 1
- smuggler / water on Moraq / dock: 1
- smuggler / food on Veythar-Ghorath / Sandstorm: 1
- smuggler / food on Moraq / dock: 1
- sarn / food on Kaleth / dock: 1
- planner / food on Southmark / dock: 1

## Smuggling

Smuggler median coin: 4. Greedy trader median coin: 2989.
Smuggler fines per run: 0.92. Confiscations per run: 1.16. Fine coin per run: 13.0.

## Haggle

Haggle uses: 13594. Average coin saved per use: 7.75. Total coin saved: 105412.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 7.75 coin.

## Sarn ending

- greedy: 0 of 25 reached the ending, none.
- cautious: 0 of 25 reached the ending, none.
- reckless: 0 of 25 reached the ending, none.
- smuggler: 0 of 25 reached the ending, none.
- sarn: 0 of 25 reached the ending, none.
- planner: 0 of 25 reached the ending, none.

## Stuck runs, exceptions, and impossible states


Stuck: 0. Exceptions: 0. Unpaid event cargo: 29 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, FU-01, WM-04, TE-TR-02, TE-TR-03, TE-TR-04, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-02, TE-RV-04, TE-RV-06, TE-RV-07, TE-RV-09

Goods never traded: Rations, Shimmersteel, Palestone Bricks, Clack Fiend Larvae, Fire Salt, Sarn's Bane Liver, Eyes of Arkhul, Terrorshriek Talons, Kelkris Feathers, Ishka Crafted Music Makers

Towns never visited: Thalor, Ashar, Sorel, Kethra, Rukh

Mounts never owned: none.

Agents never hired: none.

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD

Goods that came up far more than the rest: Shimmersteel Jars (150).
Towns that came up far more than the rest: Kharûn (150).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 2.
Median cargo fill at departure: 7 slots and 14 weight.

Units bought by the player bots:

- Shimmersteel Jars: 20454
- Finger Fungus: 18640
- Khor Crafted Tools: 14224
- Frost Iron: 8999
- Scrubcast Resin: 2322
- Lurkthorn Flesh: 1011
- Dream Lotus Nectar: 917
- Mor Root: 861
- Living Lumber: 715
- Titan's Heart-rock: 546
- Vek-kilned Pottery: 511
- Sunburnt Brew: 325
- Clack Fiend Molt-skin: 257
- Water Witching Rods: 162
- Dune Mollusk Pearls: 140
- Sweet Bliss Pomegranates: 114
- Water: 79
- Shimmersteel Fineware: 79
- Zar'Kun Sinew: 73
- Hulv Bone: 71
- Numbspindle: 65
- Crimson Eyed Melon Juice: 50
- Giant Duzhu Hide: 46
- Moon Soaked Zethi-Bulb: 43
- Sea Water: 30
- Reth's Blood: 23
- Shimmersteel Cookware: 18
- Pincer Beast Fur: 12
- Kel Eel Flesh: 11
- Brine Scrub: 8
- Sweetrock: 5

Units bought by rivals:

- Dune Mollusk Pearls: 16342
- Shimmersteel Jars: 10916
- Mor Root: 7507
- Palestone Bricks: 4133
- Sweet Bliss Pomegranates: 3823
- Kel Eel Flesh: 3757
- Shimmersteel Cookware: 3683
- Hulv Bone: 3194
- Sweetrock: 3080
- Numbspindle: 2256
- Vek-kilned Pottery: 2177
- Pincer Beast Fur: 2069
- Water: 2045
- Titan's Heart-rock: 1744
- Clack Fiend Molt-skin: 1360
- Eyes of Arkhul: 1122
- Finger Fungus: 991
- Khor Crafted Tools: 990
- Sunburnt Brew: 962
- Fire Salt: 680
- Kelkris Feathers: 576
- Living Lumber: 569
- Scrubcast Resin: 377
- Frost Iron: 309
- Sarn's Bane Liver: 288
- Ishka Crafted Music Makers: 220
- Giant Duzhu Hide: 84
- Reth's Blood: 40
- Zar'Kun Sinew: 11
- Water Witching Rods: 11

## Sea Water and water sell prices

Sea Water units hauled: 30. Sea Water units sold: 23.

| Town | Median water sell |
| --- | --- |
| Kharûn | 9 |
| Draven | 9 |
| Zamath | 7 |
| Thalor | none |
| Veythar | 9 |
| Ghorath | none |
| Ashar | none |
| Moraq | 9 |
| Torvern | 3 |
| Sorel | none |
| Kethra | none |
| Neth | 3 |
| Rukh | none |
| Ghûl | 9 |
| Westmark | 4 |
| Kaleth | 9 |
| Southmark | 9 |
| Highmark | 9 |
| Brineford | 6 |
| Ridgewatch | 9 |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| cautious | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| reckless | 25 of 25 | 0 of 25 | 0 of 25 | 1 of 25 | 25 of 25 |
| smuggler | 0 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 23 of 25 |
| sarn | 25 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |
| planner | 0 of 25 | 0 of 25 | 0 of 25 | 0 of 25 | 25 of 25 |

ACH_BUY_LOW unlocks from a market sale: 148. From a tavern sale: 0. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 2973457 coin. Tavern sales: 71817 coin. Event coin gained: 25.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 5 of 150 runs died of thirst or starvation, and 56 ended broke. 89 reached the day cap. The longest run lasted 100 days.
2. 24 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 102. The richest purse at the end of a run was 12205 coin.
4. Smuggler median coin was 4 against greedy trader 2989. Mount buys: 150. Agent hires: 66.
5. 29 runs held event cargo that was never paid for. Haggle saved 105412 coin. Stuck or thrown runs: 0.

## Rivals

Units moved by rivals per day across the map: 6.88 (75316 units over 10947 run-days).

Top goods rivals move:

- Dune Mollusk Pearls: 16342
- Shimmersteel Jars: 10916
- Mor Root: 7507
- Palestone Bricks: 4133
- Sweet Bliss Pomegranates: 3823
- Kel Eel Flesh: 3757
- Shimmersteel Cookware: 3683
- Hulv Bone: 3194

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 3. Recovered waits: 67704. Never recovered: 3107.
Of the stock that came back after a player buy, 520545 units came from the town's own refill and 1928 units came from rival deliveries, and 28471 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 6. Recovered waits: 49043. Never recovered: 19951.
Buy-price gap for the same good between neighbouring towns: median 5 coin, 90th percentile 75 coin.
A rival bought the same good at the same town on the same day as the bot: 1.9% (1324 of 70811 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.45 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- dock rest: 48 hours (`dockRestHours`); habitual route chance 0.80; sweep chance 0.25
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

