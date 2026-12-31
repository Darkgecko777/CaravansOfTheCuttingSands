# Playtest bots v5, 31 December 2026

The batch finished.

## v4 and v5

| Measure | v4 | v5 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 4 | 4 |
| neighbouring buy-price gap, 90th percentile | 26 | 26 |
| median profit per trade leg | 9 | 7 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 2 | 3 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 4 | 4 |
| rival units moved per day | 32.47 | 31.85 |

| Style | v4 deaths | v5 deaths | v4 broke | v5 broke | v4 coin d10 | v5 coin d10 | v4 coin d25 | v5 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 42 | 27 | 57 | 73 | 133 | 203 | 228 | 346 |
| cautious | 66 | 27 | 33 | 73 | 215 | 96 | 196 | 208 |
| reckless | 95 | 56 | 5 | 42 | 278 | 148 | 181 | 302 |
| smuggler | 73 | 18 | 27 | 82 | 165 | 77 | 106 | 97 |
| sarn | 50 | 11 | 50 | 89 | 205 | 87 | 7 | 4 |

## Findings about the game

- Median profit per trade leg: 7 coin.
- Bought units sold at a loss: 20.1% (1639 of 8140).
- Average price rise per unit bought: 2.56 coin.
- Legs where a full lean kit ran dry:
  - none
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 357 of 500 runs, weight 1.0.
  - TE-ST-03 appeared in 356 of 500 runs, weight 1.0.
  - TE-WX-02 appeared in 342 of 500 runs, weight 1.0.
  - TE-WX-01 appeared in 337 of 500 runs, weight 1.0.
  - SS-01 appeared in 298 of 500 runs, weight 1.0.
  - TE-ST-01 appeared in 289 of 500 runs, weight 1.0.
  - CA-04 appeared in 166 of 500 runs, weight 1.0.
  - TE-CL-01 appeared in 163 of 500 runs, weight 1.0.

## Events by trigger

Weather cards: 5102. Biome cards: 2391. Transition cards: 43. Rival cards: 303. Scripted cards: 0.

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-SC-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

## Decay guards and decay loss

Decay guards bought: 0 AP 5092, 1 AP 2, 2 AP 8.
Coin lost to decay per run: median 0, 90th percentile 27.

## Mount buys

- greedy: 87 runs bought a mount. Owned: thrask_1 100, thrask_2 25, thrask_3 56, thrask_4 5, thrask_6 1, thrask_5 2, duzhu_2 1.
- cautious: 88 runs bought a mount. Owned: thrask_1 100, thrask_3 58, thrask_2 25, thrask_4 4, thrask_5 2, duzhu_2 1.
- reckless: 93 runs bought a mount. Owned: thrask_1 100, thrask_3 49, thrask_2 35, thrask_4 15, thrask_5 10, duzhu_1 7, thrask_6 2.
- smuggler: 91 runs bought a mount. Owned: thrask_1 100, thrask_2 43, thrask_3 48, thrask_5 1.
- sarn: 82 runs bought a mount. Owned: thrask_1 100, thrask_2 31, thrask_3 51.


Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 253.4 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 203 | 8 | 395 |
| greedy | 25 | 346 | 96 | 444 |
| greedy | 50 | none reached |  |  |
| greedy | 100 | none reached |  |  |
| cautious | 10 | 96 | 7 | 376 |
| cautious | 25 | 208 | 96 | 335 |
| cautious | 50 | none reached |  |  |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 148 | 5 | 351 |
| reckless | 25 | 302 | 97 | 559 |
| reckless | 50 | 53 | 53 | 53 |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 77 | 1 | 175 |
| smuggler | 25 | 97 | 17 | 302 |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 87 | 7 | 283 |
| sarn | 25 | 4 | 1 | 8 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## Coin against the day-10 and day-25 targets

Targets are about 700-900 coin by day 10 and about 2,000 coin by day 25.

| Style | Day 10 median | Day 10 against 700-900 | Day 25 median | Day 25 against 2,000 |
| --- | --- | --- | --- | --- |
| greedy | 203 | below | 346 | below |
| cautious | 96 | below | 208 | below |
| reckless | 148 | below | 302 | below |
| smuggler | 77 | below | 97 | below |
| sarn | 87 | below | 4 | below |

## How runs end

Endings:

- greedy / death: 27
- greedy / broke: 73
- cautious / broke: 73
- cautious / death: 27
- reckless / death: 56
- reckless / broke: 42
- reckless / stuck: 2
- smuggler / broke: 82
- smuggler / death: 18
- sarn / broke: 89
- sarn / death: 11

Death causes:

- greedy / thirst: 12
- greedy / broke: 73
- greedy / starvation: 14
- greedy / thirst and starvation: 1
- cautious / broke: 73
- cautious / starvation: 16
- cautious / thirst: 11
- reckless / thirst: 25
- reckless / starvation: 31
- reckless / broke: 42
- smuggler / broke: 82
- smuggler / thirst: 3
- smuggler / starvation: 15
- sarn / broke: 89
- sarn / starvation: 6
- sarn / thirst: 4
- sarn / thirst and starvation: 1

Runs that ever ran out of food or water:

- greedy: 100
- cautious: 100
- reckless: 98
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- sarn / food on Kharûn / dock: 16
- smuggler / food on Ghorath-Moraq / Heat: 15
- smuggler / food on Ghorath-Moraq / Sandstorm: 14
- reckless / food on Moraq / dock: 10
- smuggler / food on Moraq / dock: 10
- sarn / food on Kaleth-Kharûn / Heat: 9
- greedy / food on Torvern / dock: 9
- greedy / food on Torvern-Ridgewatch / Clear: 7
- cautious / food on Torvern / dock: 7
- smuggler / food on Ghorath-Moraq / Wind: 7
- sarn / food on Kaleth / dock: 7
- reckless / food on Kaleth / dock: 6
- sarn / food on Kaleth-Kharûn / Wind: 6
- sarn / food on Kaleth-Kharûn / Sandstorm: 6
- greedy / water on Kharûn-Kaleth / Heat: 5
- smuggler / food on Moraq-Brineford / Heat: 5
- cautious / food on Torvern-Ridgewatch / Wind: 5
- greedy / food on Torvern-Ridgewatch / Heat: 5
- smuggler / food on Moraq-Brineford / Sandstorm: 5
- greedy / food on Kaleth / dock: 5
- greedy / food on Moraq / dock: 4
- cautious / food on Kaleth / dock: 4
- cautious / food on Kharûn / dock: 4
- greedy / food on Kaleth-Kharûn / Heat: 4

## Smuggling

Smuggler median coin: 2. Greedy trader median coin: 4.
Smuggler fines per run: 0.05. Confiscations per run: 0.05. Fine coin per run: 1.7.

## Haggle

Haggle uses: 2564. Average coin saved per use: 2.91. Total coin saved: 7466.

## Break-even sell/buy shelf-price ratio

A sale at another town pays when that town's shelf sell price, divided by the buy town's shelf price, is at least this ratio. Buy coin is the shelf after the unit leaves, times one plus the spread. Sell coin is the shelf after the unit returns, times one minus the spread. Rounding can move a single coin.

| Case | Spread each way | Break-even sell/buy |
| --- | --- | --- |
| normal | 8% | 1.174 |
| haggle | 5% | 1.105 |
| Haggler | 5% | 1.105 |
| haggle with Haggler | 3% | 1.062 |

Haggle savings per use: 2.91 coin.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- stuck reckless seed 3045: step cap day 22 at Rukh
- stuck reckless seed 3046: step cap day 26 at Rukh

Stuck: 2. Exceptions: 0. Unpaid event cargo: 55 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-SC-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, CZ-03, FU-01, WS-02, WS-01, WM-04, TE-TR-03, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

Goods never traded: Rations, Shimmersteel Cookware, Living Lumber, Hulv Bone, Giant Duzhu Hide

Towns never visited: Sorel, Neth, Ghûl

Mounts never owned: duzhu_3, duzhu_4, duzhu_5, duzhu_6, pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: Haggler, Smuggler

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Events that came up far more than the rest: TE-SC-04 (357).
Goods that came up far more than the rest: Khor Crafted Tools (210).
Towns that came up far more than the rest: Kharûn (500).

## Goods bought, and how mixed a load is

Typical load, median distinct goods aboard at departure: 1.
Median cargo fill at departure: 4 slots and 6 weight.

Units bought by the player bots:

- Khor Crafted Tools: 2049
- Finger Fungus: 2023
- Sea Water: 982
- Frost Iron: 741
- Scrubcast Resin: 691
- Mor Root: 336
- Lurkthorn Flesh: 310
- Sunburnt Brew: 258
- Water Witching Rods: 150
- Dune Mollusk Pearls: 137
- Numbspindle: 133
- Kelkris Feathers: 91
- Vek-kilned Pottery: 82
- Titan's Heart-rock: 81
- Sarn's Bane Liver: 80
- Water: 54
- Kel Eel Flesh: 53
- Dream Lotus Nectar: 53
- Reth's Blood: 42
- Clack Fiend Larvae: 41
- Shimmersteel Jars: 33
- Clack Fiend Molt-skin: 33
- Crimson Eyed Melon Juice: 33
- Zar'Kun Sinew: 21
- Sweet Bliss Pomegranates: 21
- Moon Soaked Zethi-Bulb: 17
- Sweetrock: 10
- Fire Salt: 6
- Shimmersteel Fineware: 6
- Terrorshriek Talons: 3
- Eyes of Arkhul: 3
- Shimmersteel: 2
- Pincer Beast Fur: 2
- Palestone Bricks: 2
- Ishka Crafted Music Makers: 2
- Brine Scrub: 1

Units bought by rivals:

- Khor Crafted Tools: 33456
- Zar'Kun Sinew: 21606
- Fire Salt: 20052
- Numbspindle: 16716
- Sweetrock: 9273
- Sweet Bliss Pomegranates: 8960
- Finger Fungus: 8685
- Hulv Bone: 8294
- Clack Fiend Larvae: 7607
- Kel Eel Flesh: 7529
- Palestone Bricks: 6302
- Giant Duzhu Hide: 6249
- Scrubcast Resin: 4043
- Pincer Beast Fur: 3582
- Water: 3505
- Clack Fiend Molt-skin: 3112
- Living Lumber: 3016
- Sunburnt Brew: 2937
- Sea Water: 2653
- Mor Root: 2094
- Dune Mollusk Pearls: 1993
- Moon Soaked Zethi-Bulb: 1646
- Frost Iron: 1551
- Reth's Blood: 1150
- Eyes of Arkhul: 1032
- Sarn's Bane Liver: 956
- Shimmersteel Jars: 955
- Terrorshriek Talons: 954
- Shimmersteel: 936
- Crimson Eyed Melon Juice: 885
- Shimmersteel Fineware: 806
- Titan's Heart-rock: 767
- Kelkris Feathers: 652
- Ishka Crafted Music Makers: 642
- Water Witching Rods: 589
- Shimmersteel Cookware: 191
- Vek-kilned Pottery: 130
- Lurkthorn Flesh: 86

## Sea Water and water sell prices

Sea Water units hauled: 982. Sea Water units sold: 916.

| Town | Median water sell |
| --- | --- |
| Kharûn | 6 |
| Draven | 7 |
| Zamath | 6 |
| Thalor | 6 |
| Veythar | 6 |
| Ghorath | none |
| Ashar | 4 |
| Moraq | 9 |
| Torvern | 4 |
| Sorel | none |
| Kethra | 3 |
| Neth | none |
| Rukh | none |
| Ghûl | none |
| Westmark | 6 |
| Kaleth | 5 |
| Southmark | 6 |
| Highmark | 9 |
| Brineford | 5 |
| Ridgewatch | 9 |

## Achievement unlocks

| Style | ACH_FIRST_HEIRLOOM | ACH_SARNS_REST | ACH_EVERY_ROAD | ACH_SCRUBSTONE_HOARD | ACH_BUY_LOW |
| --- | --- | --- | --- | --- | --- |
| greedy | 1 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 42 of 100 |
| cautious | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 39 of 100 |
| reckless | 2 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 73 of 100 |
| smuggler | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 23 of 100 |
| sarn | 0 of 100 | 0 of 100 | 0 of 100 | 0 of 100 | 33 of 100 |

ACH_BUY_LOW unlocks from a market sale: 207. From a tavern sale: 3. Recorded on both: 0. Unlocks with no sale mark: 0.

## Money sources

Market sales: 233922 coin. Tavern sales: 10665 coin. Event coin gained: 65.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 139 of 500 runs died of thirst or starvation, and 359 ended broke. 0 reached the day cap. The longest run lasted 55 days.
2. 498 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 3. The richest purse at the end of a run was 628 coin.
4. Smuggler median coin was 2 against greedy trader 4. Mount buys: 441. Agent hires: 1.
5. 55 runs held event cargo that was never paid for. Haggle saved 7466 coin. Stuck or thrown runs: 2.

## Rivals

Units moved by rivals per day across the map: 31.85 (195592 units over 6141 run-days).

Top goods rivals move:

- Khor Crafted Tools: 33456
- Zar'Kun Sinew: 21606
- Fire Salt: 20052
- Numbspindle: 16716
- Sweetrock: 9273
- Sweet Bliss Pomegranates: 8960
- Finger Fungus: 8685
- Hulv Bone: 8294

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 3. Recovered waits: 7690. Never recovered: 892.
Of the stock that came back after a player buy, 47793 units came from the town's own refill and 301 units came from rival deliveries, and 1303 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 4. Recovered waits: 6456. Never recovered: 768.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 26 coin.
A rival bought the same good at the same town on the same day as the bot: 14.4% (1240 of 8582 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.25 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

