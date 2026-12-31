# Playtest bots v3, 30 December 2026

The batch finished.

## v2 and v3

| Measure | v2 | v3 |
| --- | --- | --- |
| neighbouring buy-price gap, median | 3 | 4 |
| neighbouring buy-price gap, 90th percentile | 30 | 30 |
| median profit per trade leg | 13 | 12 |
| shelf recovery days after a buy, median | 1 | 1 |
| shelf recovery days after a buy, 90th percentile | 2 | 3 |
| shelf recovery days after a sale, median | 2 | 2 |
| shelf recovery days after a sale, 90th percentile | 2 | 3 |
| rival units moved per day | 15.40 | 20.17 |

| Style | v2 deaths | v3 deaths | v2 broke | v3 broke | v2 coin d10 | v3 coin d10 | v2 coin d25 | v3 coin d25 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 51 | 42 | 48 | 58 | 87 | 92 | 117 | 98 |
| cautious | 70 | 69 | 30 | 30 | 225 | 239 | 103 | 44 |
| reckless | 99 | 91 | 1 | 8 | 343 | 361 | 329 | 373 |
| smuggler | 67 | 69 | 33 | 31 | 180 | 195 | 96 | 84 |
| sarn | 56 | 53 | 44 | 47 | 196 | 202 | 0 | 6 |

## Findings about the game

- Median profit per trade leg: 12 coin.
- Bought units sold at a loss: 10.9% (775 of 7090).
- Average price rise per unit bought: 5.21 coin.
- Legs where a full lean kit ran dry:
  - food on Kharûn-Draven / Wind day 4: 1
  - food on Draven-Kharûn / Sandstorm day 2: 1
  - food on Kharûn-Draven / Wind day 9: 1
  - food on Ghorath-Veythar / Heat day 5: 1
  - food on Kharûn-Brineford / Fog day 1: 1
  - food on Draven-Kharûn / Heat day 2: 1
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 462 of 500 runs, weight 1.5.
  - TE-RU-01 appeared in 434 of 500 runs, weight 1.5.
  - TE-ST-02 appeared in 429 of 500 runs, weight 1.0.
  - TE-ST-03 appeared in 421 of 500 runs, weight 1.0.
  - TE-WX-02 appeared in 418 of 500 runs, weight 1.0.
  - TE-RW-02 appeared in 402 of 500 runs, weight 1.0.
  - TE-NT-03 appeared in 392 of 500 runs, weight 1.0.
  - TE-RW-01 appeared in 388 of 500 runs, weight 1.0.


Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 334.1 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 92 | 2 | 294 |
| greedy | 25 | 98 | 11 | 148 |
| greedy | 50 | none reached |  |  |
| greedy | 100 | none reached |  |  |
| cautious | 10 | 239 | 124 | 318 |
| cautious | 25 | 44 | 4 | 157 |
| cautious | 50 | none reached |  |  |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 361 | 302 | 414 |
| reckless | 25 | 373 | 153 | 466 |
| reckless | 50 | 47 | 30 | 316 |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 195 | 86 | 414 |
| smuggler | 25 | 84 | 3 | 353 |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 202 | 164 | 235 |
| sarn | 25 | 6 | 6 | 9 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## How runs end

Endings:

- greedy / death: 42
- greedy / broke: 58
- cautious / death: 69
- cautious / broke: 30
- cautious / stuck: 1
- reckless / death: 91
- reckless / broke: 8
- reckless / stuck: 1
- smuggler / death: 69
- smuggler / broke: 31
- sarn / death: 53
- sarn / broke: 47

Death causes:

- greedy / starvation: 10
- greedy / broke: 58
- greedy / thirst: 30
- greedy / thirst and starvation: 2
- cautious / starvation: 30
- cautious / thirst: 39
- cautious / broke: 30
- reckless / starvation: 51
- reckless / broke: 8
- reckless / thirst: 39
- reckless / thirst and starvation: 1
- smuggler / starvation: 50
- smuggler / broke: 31
- smuggler / thirst: 19
- sarn / starvation: 34
- sarn / broke: 47
- sarn / thirst: 18
- sarn / thirst and starvation: 1

Runs that ever ran out of food or water:

- greedy: 100
- cautious: 99
- reckless: 99
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- sarn / food on Kaleth / dock: 16
- reckless / water on Kharûn-Kaleth / Heat: 12
- greedy / food on Kaleth / dock: 10
- smuggler / water on Veythar-Ghorath / Heat: 8
- greedy / water on Kharûn-Kaleth / Heat: 8
- cautious / water on Kharûn-Kaleth / Heat: 8
- sarn / food on Kaleth-Kharûn / Heat: 8
- smuggler / food on Moraq / dock: 7
- reckless / food on Kaleth / dock: 7
- smuggler / food on Moraq-Brineford / Clear: 6
- sarn / food on Kaleth-Kharûn / Clear: 6
- cautious / water on Highmark / dock: 6
- greedy / water on Draven / dock: 6
- cautious / water on Kharûn-Draven / Wind: 6
- reckless / water on Highmark / dock: 5
- greedy / water on Highmark-Draven / Heat: 5
- sarn / food on Kharûn / dock: 5
- sarn / food on Kharûn-Kaleth / Heat: 5
- sarn / water on Draven / dock: 5
- smuggler / food on Moraq-Brineford / Heat: 5
- sarn / food on Kaleth-Kharûn / Wind: 5
- smuggler / food on Ghorath-Moraq / Wind: 5
- smuggler / food on Ghorath-Moraq / Sandstorm: 5
- reckless / food on Kaleth-Kharûn / Heat: 5

## Smuggling

Smuggler median coin: 139. Greedy trader median coin: 6.
Smuggler fines per run: 0.20. Confiscations per run: 0.26. Fine coin per run: 17.8.

## Haggle

Haggle uses: 2647. Average coin saved per use: 4.91. Total coin saved: 12986.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- stuck cautious seed 2072: step cap day 16 at Westmark
- stuck reckless seed 3088: step cap day 19 at Westmark

Stuck: 2. Exceptions: 0. Unpaid event cargo: 159 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, TE-TR-01, TE-TR-02, TE-TR-03, TE-TR-04, TE-TR-05, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

Goods never traded: Rations, Shimmersteel Cookware, Palestone Bricks, Hulv Bone, Clack Fiend Molt-skin, Fire Salt, Sweetrock, Sweet Bliss Pomegranates, Terrorshriek Talons, Ishka Crafted Music Makers, Sea Water

Towns never visited: Ashar, Sorel

Mounts never owned: duzhu_2, duzhu_3, duzhu_4, duzhu_5, duzhu_6, pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: Haggler, Survivalist

Achievements never unlocked: ACH_FIRST_HEIRLOOM, ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Goods that came up far more than the rest: Khor Crafted Tools (416).
Towns that came up far more than the rest: Kharûn (500).

## Money sources

Market sales: 231509 coin. Tavern sales: 69981 coin. Event coin gained: 15.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 324 of 500 runs died of thirst or starvation, and 174 ended broke. 0 reached the day cap. The longest run lasted 66 days.
2. 498 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 0. The richest purse at the end of a run was 717 coin.
4. Smuggler median coin was 139 against greedy trader 6. Mount buys: 70. Agent hires: 1.
5. 159 runs held event cargo that was never paid for. Haggle saved 12986 coin. Stuck or thrown runs: 2.

## Rivals

Units moved by rivals per day across the map: 20.17 (183321 units over 9091 run-days).

Top goods rivals move:

- Khor Crafted Tools: 46484
- Finger Fungus: 13633
- Numbspindle: 12599
- Pincer Beast Fur: 11105
- Clack Fiend Larvae: 11041
- Scrubcast Resin: 10706
- Zar'Kun Sinew: 10676
- Palestone Bricks: 10109

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 3. Recovered waits: 6845. Never recovered: 1445.
Of the stock that came back after a player buy, 30018 units came from the town's own refill and 565 units came from rival deliveries, and 156 units came from later player sales.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 3. Recovered waits: 6679. Never recovered: 411.
Buy-price gap for the same good between neighbouring towns: median 4 coin, 90th percentile 30 coin.
A rival bought the same good at the same town on the same day as the bot: 11.3% (936 of 8290 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- minimum margin: 0.25 (`data/config/rivals.json` `minMarginPct`, read as `EconomyRates.NpcMinMargin`); a rival takes a unit only when profit is at least that share of the paid price, and at least 1 coin
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys units that clear the minimum margin until the rival cap, pricing each further unit of the same good after the units already loaded; `SellCargo` sells on arrival; `UnitProfit` uses the climbing buy price and `Net` with the merchant spread
- speed: rivals stretch `RoadGraph.Hours` with the same weather stretch the player gets (`data/config/weather.json` via `Climate` and `TravelScale.TimeScale`), using the weather where the rival is (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

