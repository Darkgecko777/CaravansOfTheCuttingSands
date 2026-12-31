# Playtest bots v7, 31 December 2026

The batch finished.

## v6 and v7

| Measure | v6 | v7 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 4 |
| neighbouring buy-price gap, 90th percentile | 39 | 42 |
| median profit per trade leg | 13 | 18 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 2 | 3 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 3 | 6 |
| rival units moved per day | 10.10 | 10.41 |

| Style | v6 deaths | v7 deaths | v6 broke | v7 broke | v6 coin d10 | v7 coin d10 | v6 coin d25 | v7 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 92 | 62 | 8 | 37 | 270 | 218 | 420 | 398 |
| cautious | 91 | 49 | 9 | 49 | 246 | 182 | 475 | 418 |
| reckless | 89 | 61 | 9 | 2 | 302 | 339 | 487 | 582 |
| smuggler | 36 | 26 | 64 | 71 | 77 | 79 | 97 | 56 |
| sarn | 24 | 17 | 76 | 80 | 75 | 211 | 20 | 112 |
| planner | 0 | 15 | 0 | 75 | none | 237 | none | 264 |

## Findings about the game

- Median profit per trade leg: 18 coin.
- Bought units sold at a loss: 9.6% (8790 of 91289).
- Average price rise per unit bought: 1.68 coin.
- Legs where a full lean kit ran dry:
  - food on Draven-Kharûn / Fog day 2: 1
  - food on Kharûn-Brineford / Fog day 15: 1
  - food on Draven-Kharûn / Fog day 5: 1
  - food on Kharûn-Draven / Wind day 13: 1
  - water on Kharûn-Draven / Fog day 1: 1
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 578 of 600 runs, weight 1.0.
  - TE-ST-03 appeared in 573 of 600 runs, weight 1.0.
  - TE-WX-01 appeared in 571 of 600 runs, weight 1.0.
  - TE-WX-02 appeared in 570 of 600 runs, weight 1.0.
  - TE-ST-01 appeared in 525 of 600 runs, weight 1.0.
  - SS-01 appeared in 523 of 600 runs, weight 1.0.
  - TE-RU-01 appeared in 402 of 600 runs, weight 1.0.
  - TE-CL-02 appeared in 382 of 600 runs, weight 1.0.

## Why v6 loads stopped early

Buying stopped early for three reasons. SimulateLoad applied decay and refused a load when no unit stayed non-negative after decay, so BuyGoods bought nothing even when a unit still broke even on sale against buy. DestSale used the last seen sell and did not climb the destination shelf, while the origin buy price climbed, so later units failed sale against buy. SellUnwanted dumped cargo whenever coin fell below two full kit refills, even when the planned destination still paid more. v7 keeps adding units while any unit at least breaks even at the planned destination, after the kit reserve, until slots or weight run out.

## Events by trigger

Weather cards: 20959. Biome cards: 9877. Transition cards: 20. Rival cards: 129. Scripted cards: 0.

Events never drawn: TE-DS-04, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, FU-01, WS-02, WS-01, WM-04, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-01, TE-RV-06

## Decay guards and decay loss

Decay guards bought: 0 AP 20841, 1 AP 41, 2 AP 77.
Coin lost to decay per run: median 39, 90th percentile 208.

## Mount buys

- greedy: 97 runs bought a mount. Owned: thrask_1 100, thrask_5 31, duzhu_1 34, thrask_2 54, thrask_4 27, thrask_6 8, duzhu_5 12, thrask_3 53, duzhu_2 32, duzhu_3 26, duzhu_4 16, duzhu_6 3, pincer_1 1.
- cautious: 95 runs bought a mount. Owned: thrask_1 100, thrask_3 51, duzhu_4 16, thrask_5 24, thrask_2 62, thrask_4 37, duzhu_1 34, duzhu_2 20, duzhu_5 12, thrask_6 5, duzhu_3 17, duzhu_6 3, pincer_3 1, pincer_1 1, pincer_2 1.
- reckless: 99 runs bought a mount. Owned: thrask_1 100, thrask_2 57, thrask_3 45, thrask_4 40, duzhu_1 32, thrask_6 12, duzhu_5 25, duzhu_6 8, pincer_1 16, thrask_5 28, duzhu_4 27, pincer_5 8, duzhu_3 28, pincer_2 12, duzhu_2 28, pincer_3 11, pincer_4 6, pincer_6 1.
- smuggler: 87 runs bought a mount. Owned: thrask_1 100, thrask_2 75, thrask_3 35, thrask_5 12, thrask_4 20, duzhu_1 13, duzhu_3 9, duzhu_4 1, thrask_6 3, duzhu_2 4, duzhu_6 1.
- sarn: 95 runs bought a mount. Owned: thrask_1 100, thrask_2 61, thrask_4 39, thrask_3 49, duzhu_1 34, thrask_5 33, duzhu_3 10, duzhu_2 16, thrask_6 9, duzhu_4 6, duzhu_5 3.
- planner: 97 runs bought a mount. Owned: thrask_1 100, thrask_3 57, duzhu_2 15, duzhu_3 21, duzhu_5 13, pincer_1 10, thrask_4 21, thrask_5 24, pincer_2 11, duzhu_1 26, duzhu_4 13, pincer_6 3, thrask_6 6, pincer_3 7, duzhu_6 7, pincer_5 2, pincer_4 3.

## Day-25 and day-50 purse ceiling

| Style | Day 25 best | Day 25 90th | Day 50 best | Day 50 90th |
| --- | --- | --- | --- | --- |
| greedy | 851 | 752 | 2843 | 1850 |
| cautious | 979 | 718 | 2644 | 2517 |
| reckless | 1233 | 998 | 3782 | 3134 |
| smuggler | 585 | 301 | 685 | 359 |
| sarn | 673 | 398 | 555 | 442 |
| planner | 873 | 631 | 3620 | 2540 |

## Market shocks

- SH-01: 892
- SH-02: 967
- SH-03: 918
- SH-04: 921
- SH-05: 949
- SH-06: 933
- SH-07: 936
- SH-08: 935
- SH-09: 942
- SH-10: 926
- SH-11: 878
- SH-12: 973
- SH-13: 953
- SH-14: 928
- SH-15: 880
- SH-16: 868

Coin made by bots on shocked goods: 44496.

## Rival sweeps and workshop output

Rival sweeps per run: 31.91 (19145 sweeps over 600 runs).

| Workshop | Output | Trickle inputs used | Player inputs sold |
| --- | --- | --- | --- |
| Kharûn Shimmersteel Jars | 70745 | 138490 | 0 |
| Thalor Shimmersteel Cookware | 37026 | 74052 | 0 |
| Veythar Shimmersteel Fineware | 22782 | 22782 | 0 |
| Zamath Water Witching Rods | 4492 | 1203 | 87 |
| Ghûl Hulv Bone | 34215 | 34034 | 0 |

## Coin plus cargo by day, runs still alive

Targets are about 800 at day 10 and about 2,000 at day 25. Only runs still alive on that day are counted.

| Style | Day | Median coin plus cargo | Alive runs | Target |
| --- | --- | --- | --- | --- |
| greedy | 1 | 400 | 100 |  |
| greedy | 5 | 382 | 100 |  |
| greedy | 10 | 420 | 100 | about 800 |
| greedy | 15 | 509 | 100 |  |
| greedy | 20 | 538 | 87 |  |
| greedy | 25 | 677 | 74 | about 2,000 |
| greedy | 50 | 954 | 13 |  |
| cautious | 1 | 400 | 100 |  |
| cautious | 5 | 364 | 99 |  |
| cautious | 10 | 335 | 99 | about 800 |
| cautious | 15 | 466 | 99 |  |
| cautious | 20 | 568 | 84 |  |
| cautious | 25 | 545 | 66 | about 2,000 |
| cautious | 50 | 562 | 13 |  |
| reckless | 1 | 400 | 100 |  |
| reckless | 5 | 381 | 99 |  |
| reckless | 10 | 474 | 99 | about 800 |
| reckless | 15 | 647 | 97 |  |
| reckless | 20 | 708 | 85 |  |
| reckless | 25 | 722 | 70 | about 2,000 |
| reckless | 50 | 2520 | 43 |  |
| smuggler | 1 | 400 | 100 |  |
| smuggler | 5 | 246 | 97 |  |
| smuggler | 10 | 195 | 94 | about 800 |
| smuggler | 15 | 222 | 91 |  |
| smuggler | 20 | 189 | 77 |  |
| smuggler | 25 | 199 | 64 | about 2,000 |
| smuggler | 50 | 325 | 26 |  |
| sarn | 1 | 400 | 100 |  |
| sarn | 5 | 373 | 100 |  |
| sarn | 10 | 408 | 100 | about 800 |
| sarn | 15 | 471 | 98 |  |
| sarn | 20 | 429 | 90 |  |
| sarn | 25 | 252 | 71 | about 2,000 |
| sarn | 50 | 437 | 16 |  |
| planner | 1 | 400 | 100 |  |
| planner | 5 | 128 | 99 |  |
| planner | 10 | 322 | 74 | about 800 |
| planner | 15 | 463 | 62 |  |
| planner | 20 | 376 | 47 |  |
| planner | 25 | 470 | 36 | about 2,000 |
| planner | 50 | 1454 | 27 |  |

## Deaths by cause, and short departures

| Style | Deaths | Broke | Short departures |
| --- | --- | --- | --- |
| greedy | 62 | 37 | 0 |
| greedy / thirst | 54 |  |  |
| greedy / starvation | 6 |  |  |
| greedy / thirst and starvation | 2 |  |  |
| cautious | 49 | 49 | 0 |
| cautious / thirst | 40 |  |  |
| cautious / thirst and starvation | 1 |  |  |
| cautious / starvation | 8 |  |  |
| reckless | 61 | 2 | 0 |
| reckless / thirst | 53 |  |  |
| reckless / starvation | 8 |  |  |
| smuggler | 26 | 71 | 0 |
| smuggler / starvation | 6 |  |  |
| smuggler / thirst | 20 |  |  |
| sarn | 17 | 80 | 0 |
| sarn / thirst | 16 |  |  |
| sarn / starvation | 1 |  |  |
| planner | 15 | 75 | 0 |
| planner / thirst | 11 |  |  |
| planner / starvation | 4 |  |  |

Departures made below the forecast need: 0.

## Median cargo fill and distinct goods

| Style | Median slots | Median weight | Median distinct goods |
| --- | --- | --- | --- |
| greedy | 5 | 12 | 2 |
| cautious | 4 | 11 | 2 |
| reckless | 7 | 16 | 2 |
| smuggler | 4 | 6 | 2 |
| sarn | 7 | 14 | 1 |
| planner | 3 | 7 | 2 |

## Planner against the simulated good player

| Day | Planner median coin | Sim good player |
| --- | --- | --- |
| 10 | 237 | 777 |
| 25 | 264 | 1930 |


Runs recorded: 600. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, 5001-5100 Sarn, and 6001-6100 planner.
Wall time: 1312.7 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn,planner -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 218 | 68 | 449 |
| greedy | 25 | 398 | 112 | 752 |
| greedy | 50 | 520 | 282 | 1850 |
| greedy | 100 | 3876 | 3876 | 3876 |
| cautious | 10 | 182 | 59 | 451 |
| cautious | 25 | 418 | 48 | 718 |
| cautious | 50 | 336 | 9 | 2517 |
| cautious | 100 | 965 | 965 | 2353 |
| reckless | 10 | 339 | 124 | 578 |
| reckless | 25 | 582 | 251 | 998 |
| reckless | 50 | 2293 | 702 | 3134 |
| reckless | 100 | 2406 | 470 | 5878 |
| smuggler | 10 | 79 | 11 | 257 |
| smuggler | 25 | 56 | 1 | 301 |
| smuggler | 50 | 90 | 23 | 359 |
| smuggler | 100 | 271 | 72 | 315 |
| sarn | 10 | 211 | 67 | 427 |
| sarn | 25 | 112 | 3 | 398 |
| sarn | 50 | 141 | 3 | 442 |
| sarn | 100 | 351 | 351 | 351 |
| planner | 10 | 237 | 25 | 582 |
| planner | 25 | 264 | 63 | 631 |
| planner | 50 | 1312 | 319 | 2540 |
| planner | 100 | 3077 | 1258 | 5108 |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 218 | below | 398 | below |
| cautious | 182 | below | 418 | below |
| reckless | 339 | below | 582 | below |
| smuggler | 79 | below | 56 | below |
| sarn | 211 | below | 112 | below |
| planner | 237 | below | 264 | below |

## How runs end

Endings:

- greedy / death: 62
- greedy / broke: 37
- greedy / day-limit: 1
- cautious / broke: 49
- cautious / death: 49
- cautious / day-limit: 2
- reckless / death: 61
- reckless / day-limit: 37
- reckless / broke: 2
- smuggler / death: 26
- smuggler / broke: 71
- smuggler / day-limit: 3
- sarn / broke: 80
- sarn / death: 17
- sarn / day-limit: 1
- sarn / stuck: 2
- planner / broke: 75
- planner / death: 15
- planner / day-limit: 10

Death causes:

- greedy / thirst: 54
- greedy / broke: 37
- greedy / starvation: 6
- greedy / thirst and starvation: 2
- cautious / broke: 49
- cautious / thirst: 40
- cautious / thirst and starvation: 1
- cautious / starvation: 8
- reckless / thirst: 53
- reckless / starvation: 8
- reckless / broke: 2
- smuggler / starvation: 6
- smuggler / broke: 71
- smuggler / thirst: 20
- sarn / broke: 80
- sarn / thirst: 16
- sarn / starvation: 1
- planner / broke: 75
- planner / thirst: 11
- planner / starvation: 4

Runs that ever ran out of food or water:

- greedy: 73
- cautious: 67
- reckless: 62
- smuggler: 45
- sarn: 44
- planner: 46

Legs and weather when a store first ran dry:

- smuggler / water on Veythar-Ghorath / Heat: 11
- reckless / water on Kharûn-Draven / Heat: 11
- greedy / water on Kharûn-Draven / Wind: 9
- cautious / food on Highmark / dock: 9
- greedy / water on Kharûn-Kaleth / Heat: 8
- reckless / water on Kharûn-Draven / Clear: 7
- cautious / water on Kharûn-Draven / Clear: 7
- greedy / water on Kharûn-Draven / Heat: 6
- reckless / water on Draven-Kharûn / Clear: 6
- greedy / water on Kharûn-Draven / Clear: 6
- planner / food on Kaleth / dock: 5
- reckless / water on Draven-Kharûn / Fog: 5
- reckless / water on Kharûn-Draven / Wind: 5
- reckless / water on Draven-Kharûn / Wind: 5
- cautious / water on Draven-Kharûn / Heat: 5
- greedy / water on Draven-Kharûn / Clear: 5
- smuggler / food on Moraq / dock: 5
- sarn / food on Draven / dock: 4
- greedy / water on Kaleth-Kharûn / Heat: 4
- cautious / water on Draven-Kharûn / Wind: 4
- greedy / water on Draven-Kharûn / Wind: 4
- reckless / food on Kharûn-Draven / Fog: 4
- greedy / water on Draven-Kharûn / Heat: 4
- cautious / water on Kaleth-Kharûn / Heat: 4

## Smuggling

Smuggler median coin: 3. Greedy trader median coin: 236.
Smuggler fines per run: 0.69. Confiscations per run: 0.88. Fine coin per run: 3.9.

## Haggle

Haggle uses: 27278. Average coin saved per use: 5.05. Total coin saved: 137819.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 5.05 coin.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.
- planner: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- stuck sarn seed 5048: step cap day 63 at Neth
- stuck sarn seed 5094: step cap day 29 at Neth

Stuck: 2. Exceptions: 0. Unpaid event cargo: 96 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CA-02, FU-01, WS-02, WS-01, WM-04, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06, TE-RV-01, TE-RV-06

Goods never traded: Rations, Shimmersteel, Zar'Kun Sinew

Towns never visited: Thalor

Mounts never owned: none.

Agents never hired: none.

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Events that came up far more than the rest: TE-SC-04 (578).
Goods that came up far more than the rest: Khor Crafted Tools (600).
Towns that came up far more than the rest: Kharûn (600).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 2.
Median cargo fill at departure: 7 slots and 14 weight.

Units bought by the player bots:

- Shimmersteel Jars: 25978
- Finger Fungus: 24108
- Frost Iron: 15596
- Khor Crafted Tools: 13473
- Dream Lotus Nectar: 1898
- Scrubcast Resin: 1746
- Sea Water: 1571
- Titan's Heart-rock: 1551
- Living Lumber: 1279
- Mor Root: 1154
- Crimson Eyed Melon Juice: 1022
- Lurkthorn Flesh: 961
- Vek-kilned Pottery: 706
- Pincer Beast Fur: 545
- Water Witching Rods: 486
- Water: 424
- Sweet Bliss Pomegranates: 373
- Numbspindle: 364
- Dune Mollusk Pearls: 317
- Shimmersteel Fineware: 248
- Clack Fiend Molt-skin: 240
- Sunburnt Brew: 209
- Ishka Crafted Music Makers: 123
- Clack Fiend Larvae: 102
- Giant Duzhu Hide: 84
- Moon Soaked Zethi-Bulb: 69
- Brine Scrub: 38
- Sweetrock: 16
- Fire Salt: 9
- Eyes of Arkhul: 8
- Hulv Bone: 7
- Sarn's Bane Liver: 7
- Kelkris Feathers: 7
- Terrorshriek Talons: 5
- Palestone Bricks: 4
- Reth's Blood: 4
- Kel Eel Flesh: 3
- Shimmersteel Cookware: 1

Units bought by rivals:

- Dune Mollusk Pearls: 33112
- Palestone Bricks: 21811
- Numbspindle: 21685
- Shimmersteel Jars: 20885
- Pincer Beast Fur: 20284
- Sweet Bliss Pomegranates: 20014
- Shimmersteel Cookware: 13322
- Sweetrock: 10391
- Hulv Bone: 9756
- Mor Root: 8879
- Sarn's Bane Liver: 5997
- Fire Salt: 5393
- Clack Fiend Molt-skin: 5032
- Kelkris Feathers: 4612
- Vek-kilned Pottery: 4376
- Kel Eel Flesh: 4307
- Titan's Heart-rock: 4016
- Eyes of Arkhul: 3854
- Crimson Eyed Melon Juice: 3626
- Finger Fungus: 3606
- Living Lumber: 2734
- Water: 2464
- Sunburnt Brew: 2033
- Khor Crafted Tools: 1923
- Zar'Kun Sinew: 1726
- Water Witching Rods: 1454
- Reth's Blood: 1178
- Shimmersteel Fineware: 1128
- Ishka Crafted Music Makers: 1087
- Frost Iron: 776
- Terrorshriek Talons: 516
- Brine Scrub: 88
- Scrubcast Resin: 7

## Sea Water and water sell prices

Sea Water units hauled: 1571. Sea Water units sold: 1396.

| Town | Median water sell |
| --- | --- |
| Kharûn | 9 |
| Draven | 9 |
| Zamath | 6 |
| Thalor | none |
| Veythar | 9 |
| Ghorath | none |
| Ashar | 4 |
| Moraq | 9 |
| Torvern | 4 |
| Sorel | 4 |
| Kethra | 4 |
| Neth | 3 |
| Rukh | none |
| Ghûl | 4 |
| Westmark | 4 |
| Kaleth | 7 |
| Southmark | 9 |
| Highmark | 9 |
| Brineford | 7 |
| Ridgewatch | 9 |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 57 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 100 of 100 |
| cautious | 38 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 99 of 100 |
| reckless | 74 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 100 of 100 |
| smuggler | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 96 of 100 |
| sarn | 47 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 100 of 100 |
| planner | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 98 of 100 |

ACH_BUY_LOW unlocks from a market sale: 586. From a tavern sale: 7. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 4197954 coin. Tavern sales: 201678 coin. Event coin gained: 80.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 230 of 600 runs died of thirst or starvation, and 314 ended broke. 54 reached the day cap. The longest run lasted 100 days.
2. 337 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 216. The richest purse at the end of a run was 7497 coin.
4. Smuggler median coin was 3 against greedy trader 236. Mount buys: 570. Agent hires: 189.
5. 96 runs held event cargo that was never paid for. Haggle saved 137819 coin. Stuck or thrown runs: 2.

## Rivals

Units moved by rivals per day across the map: 10.41 (242072 units over 23256 run-days).

Top goods rivals move:

- Dune Mollusk Pearls: 33112
- Palestone Bricks: 21811
- Numbspindle: 21685
- Shimmersteel Jars: 20885
- Pincer Beast Fur: 20284
- Sweet Bliss Pomegranates: 20014
- Shimmersteel Cookware: 13322
- Sweetrock: 10391

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 3. Recovered waits: 89893. Never recovered: 4843.
Of the stock that came back after a player buy, 517009 units came from the town's own refill and 2748 units came from rival deliveries, and 26006 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 6. Recovered waits: 80834. Never recovered: 9059.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 42 coin.
A rival bought the same good at the same town on the same day as the bot: 2.4% (2266 of 94736 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.45 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- dock rest: 48 hours (`dockRestHours`); habitual route chance 0.80; sweep chance 0.25
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

