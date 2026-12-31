# Playtest bots v2, 30 December 2026

The batch finished.

## v1 and v2

| Style | v1 deaths | v2 deaths | v1 coin d10 | v2 coin d10 | v1 coin d25 | v2 coin d25 | v1 coin d50 | v2 coin d50 | v1 coin d100 | v2 coin d100 | v1 Sarn | v2 Sarn | v1 mounts | v2 mounts | v1 agents | v2 agents |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| greedy | 100 | 51 | 7 | 87 | none | 117 | none | 284 | none | 322 | 0 | 0 | 0 | 54 | 0 | 0 |
| cautious | 100 | 70 | 40 | 225 | none | 103 | none | none | none | none | 0 | 0 | 0 | 0 | 0 | 0 |
| reckless | 100 | 99 | 27 | 343 | none | 329 | none | 260 | none | none | 0 | 0 | 0 | 0 | 0 | 0 |
| smuggler | 100 | 67 | 39 | 180 | none | 96 | none | none | none | none | 0 | 0 | 0 | 10 | 0 | 1 |
| sarn | 100 | 56 | 16 | 196 | 2 | 0 | none | none | none | none | 0 | 0 | 0 | 0 | 0 | 0 |

## Findings about the game

- Median profit per trade leg: 13 coin.
- Bought units sold at a loss: 10.6% (635 of 6008).
- Average price rise per unit bought: 4.42 coin.
- Legs where a full lean kit ran dry:
  - food on Draven-Kharûn / Wind day 15: 1
  - food on Kharûn-Draven / Wind day 4: 1
  - food on Draven-Kharûn / Sandstorm day 2: 1
  - food on Kharûn-Draven / Wind day 9: 1
  - food on Ghorath-Veythar / Heat day 6: 1
  - food on Kharûn-Brineford / Fog day 1: 1
  - food on Draven-Kharûn / Heat day 2: 1
- Overrepresented events, with weights:
  - TE-SC-04 appeared in 465 of 500 runs, weight 1.5.
  - TE-RU-01 appeared in 431 of 500 runs, weight 1.5.
  - TE-ST-02 appeared in 417 of 500 runs, weight 1.0.
  - TE-ST-03 appeared in 417 of 500 runs, weight 1.0.
  - TE-WX-02 appeared in 402 of 500 runs, weight 1.0.
  - TE-NT-03 appeared in 396 of 500 runs, weight 1.0.
  - TE-WX-01 appeared in 392 of 500 runs, weight 1.0.
  - TE-RW-01 appeared in 388 of 500 runs, weight 1.0.


Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 242.2 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 87 | 2 | 252 |
| greedy | 25 | 117 | 3 | 249 |
| greedy | 50 | 284 | 284 | 284 |
| greedy | 100 | 322 | 322 | 322 |
| cautious | 10 | 225 | 157 | 286 |
| cautious | 25 | 103 | 4 | 234 |
| cautious | 50 | none reached |  |  |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 343 | 288 | 387 |
| reckless | 25 | 329 | 220 | 529 |
| reckless | 50 | 260 | 260 | 260 |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 180 | 103 | 444 |
| smuggler | 25 | 96 | 5 | 320 |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 196 | 149 | 232 |
| sarn | 25 | 0 | 0 | 9 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## How runs end

Endings:

- greedy / broke: 48
- greedy / death: 51
- greedy / day-limit: 1
- cautious / broke: 30
- cautious / death: 70
- reckless / death: 99
- reckless / broke: 1
- smuggler / death: 67
- smuggler / broke: 33
- sarn / death: 56
- sarn / broke: 44

Death causes:

- greedy / broke: 48
- greedy / thirst: 40
- greedy / starvation: 11
- cautious / broke: 30
- cautious / starvation: 32
- cautious / thirst: 38
- reckless / starvation: 45
- reckless / thirst: 51
- reckless / thirst and starvation: 3
- reckless / broke: 1
- smuggler / starvation: 46
- smuggler / thirst: 20
- smuggler / broke: 33
- smuggler / thirst and starvation: 1
- sarn / thirst: 22
- sarn / broke: 44
- sarn / starvation: 34

Runs that ever ran out of food or water:

- greedy: 100
- cautious: 100
- reckless: 100
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- reckless / water on Kharûn-Kaleth / Heat: 15
- sarn / food on Kaleth / dock: 12
- smuggler / food on Moraq / dock: 10
- greedy / water on Kharûn-Kaleth / Heat: 10
- smuggler / water on Veythar-Ghorath / Heat: 10
- cautious / food on Kaleth / dock: 9
- sarn / food on Kaleth-Kharûn / Heat: 8
- sarn / water on Kharûn-Kaleth / Heat: 7
- sarn / food on Kaleth-Kharûn / Wind: 7
- greedy / water on Highmark-Draven / Heat: 7
- cautious / water on Kharûn-Kaleth / Heat: 7
- reckless / food on Kaleth-Kharûn / Heat: 7
- sarn / food on Kharûn-Kaleth / Heat: 6
- sarn / food on Kharûn / dock: 6
- smuggler / food on Moraq-Brineford / Heat: 6
- cautious / water on Draven / dock: 6
- greedy / food on Kaleth / dock: 6
- reckless / food on Kaleth / dock: 6
- greedy / water on Draven / dock: 6
- cautious / food on Kharûn-Kaleth / Heat: 5
- greedy / water on Highmark-Draven / Wind: 5
- smuggler / food on Ghorath-Moraq / Sandstorm: 5
- reckless / food on Kharûn / dock: 5
- sarn / water on Draven / dock: 4

## Smuggling

Smuggler median coin: 115. Greedy trader median coin: 34.
Smuggler fines per run: 0.17. Confiscations per run: 0.28. Fine coin per run: 15.1.

## Haggle

Haggle uses: 2613. Average coin saved per use: 4.29. Total coin saved: 11217.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states


Stuck: 0. Exceptions: 0. Unpaid event cargo: 160 (counted, seeds omitted). Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-01, TE-SF-02, TE-SF-03, TE-SF-04, TE-HL-02, TE-HL-04, TE-CO-02, TE-CO-04, TE-TR-01, TE-TR-02, TE-TR-03, TE-TR-04, TE-TR-05, TE-SF-05, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

Goods never traded: Rations, Shimmersteel Cookware, Hulv Bone, Pincer Beast Fur, Clack Fiend Molt-skin, Fire Salt, Sweetrock, Sweet Bliss Pomegranates, Terrorshriek Talons, Ishka Crafted Music Makers, Sea Water

Towns never visited: Ashar, Sorel, Ghûl

Mounts never owned: thrask_3, duzhu_2, duzhu_3, duzhu_4, duzhu_5, duzhu_6, pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: Haggler, Survivalist

Achievements never unlocked: ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Goods that came up far more than the rest: Khor Crafted Tools (424).
Towns that came up far more than the rest: Kharûn (500).

## Money sources

Market sales: 192111 coin. Tavern sales: 63779 coin. Event coin gained: 0.
No single money source ran far ahead of the others.

## Five most surprising findings

1. 343 of 500 runs died of thirst or starvation, and 156 ended broke. 1 reached the day cap. The longest run lasted 100 days.
2. 500 runs ran out of food or water. The lean thrask kit does not last ordinary roads, and heat is a common first dry-out.
3. 0 runs reached the Sarn ending. Heirlooms bought: 1. The richest purse at the end of a run was 775 coin.
4. Smuggler median coin was 115 against greedy trader 34. Mount buys: 64. Agent hires: 1.
5. 160 runs held event cargo that was never paid for. Haggle saved 11217 coin. Stuck or thrown runs: 0.

## Rivals

Units moved by rivals per day across the map: 15.40 (132843 units over 8625 run-days).

Top goods rivals move:

- Khor Crafted Tools: 14968
- Eyes of Arkhul: 13308
- Numbspindle: 9763
- Dune Mollusk Pearls: 8921
- Finger Fungus: 7877
- Reth's Blood: 7097
- Kel Eel Flesh: 6390
- Shimmersteel Fineware: 5177

After a player buy, days until that shelf is back to its pre-buy stock: median 1, 90th percentile 2. Recovered waits: 6190. Never recovered: 1030.
After a player sale, days until that shelf is back to its pre-sale stock: median 2, 90th percentile 2. Recovered waits: 5514. Never recovered: 494.
Buy-price gap for the same good between neighbouring towns: median 3 coin, 90th percentile 30 coin.
A rival bought the same good at the same town on the same day as the bot: 4.7% (336 of 7220 player buys).

Rival settings currently in use:

- count: 9 (`data/config/rivals.json` `masters`)
- hop limit: 2 (`data/config/rivals.json` `hopLimit`, read as `EconomyRates.NpcHopLimit`)
- cargo: 8 slots and 20 weight (`data/config/travel.json` `wagonSpace` and `wagonWeight`, read as `EconomyRates.WagonSpace` and `EconomyRates.WagonWeight`)
- decision rule: `CaravanSession.Plan` picks a destination within the hop limit with the best profit per trip hour; `FillLoad` buys profitable units until the rival cap; `SellCargo` sells on arrival; `UnitProfit` uses `BuyPaid` and `Net` with the merchant spread
- speed: rivals use `RoadGraph.Hours` with no weather stretch (`CaravanSession.StepNpc`); a sea opening uses `seaHourFloor` in `data/config/travel.json`

