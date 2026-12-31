# Playtest bots, 30 December 2026

The batch finished.

Runs recorded: 500. Target per style: 100. Day cap: 100.
Seeds are 1001-1100 greedy, 2001-2100 cautious, 3001-3100 reckless, 4001-4100 smuggler, and 5001-5100 Sarn.
Wall time: 51.5 seconds.

Command line:

```
"C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe" -batchmode -nographics -projectPath "C:\Dev\Projects\Unity\Caravans of the Cutting Sands" -executeMethod PlaytestBots.RunFromCommandLine -quit -runs 100 -styles greedy,cautious,reckless,smuggler,sarn -maxDays 100
```

The Editor menu is Caravans/Run Playtest Bots. Close the open Editor before a batchmode run, because the project can only be open once.

## Coin over time

| Style | Day | Median | 10th | 90th |
| --- | --- | --- | --- | --- |
| greedy | 10 | 7 | 0 | 31 |
| greedy | 25 | none reached |  |  |
| greedy | 50 | none reached |  |  |
| greedy | 100 | none reached |  |  |
| cautious | 10 | 40 | 3 | 140 |
| cautious | 25 | none reached |  |  |
| cautious | 50 | none reached |  |  |
| cautious | 100 | none reached |  |  |
| reckless | 10 | 27 | 4 | 68 |
| reckless | 25 | none reached |  |  |
| reckless | 50 | none reached |  |  |
| reckless | 100 | none reached |  |  |
| smuggler | 10 | 39 | 4 | 227 |
| smuggler | 25 | none reached |  |  |
| smuggler | 50 | none reached |  |  |
| smuggler | 100 | none reached |  |  |
| sarn | 10 | 16 | 1 | 34 |
| sarn | 25 | 2 | 2 | 30 |
| sarn | 50 | none reached |  |  |
| sarn | 100 | none reached |  |  |

## How runs end

Endings:

- greedy / death: 100
- cautious / death: 100
- reckless / death: 100
- smuggler / death: 100
- sarn / death: 100

Death causes:

- greedy / thirst: 42
- greedy / starvation: 51
- greedy / thirst and starvation: 7
- cautious / starvation: 69
- cautious / thirst: 26
- cautious / thirst and starvation: 5
- reckless / starvation: 53
- reckless / thirst: 39
- reckless / thirst and starvation: 8
- smuggler / thirst: 28
- smuggler / starvation: 66
- smuggler / thirst and starvation: 6
- sarn / starvation: 43
- sarn / thirst: 48
- sarn / thirst and starvation: 9

Runs that ever ran out of food or water:

- greedy: 100
- cautious: 100
- reckless: 100
- smuggler: 100
- sarn: 100

Legs and weather when a store first ran dry:

- sarn / water on Kharûn-Kaleth / Heat: 20
- greedy / water on Kharûn-Kaleth / Heat: 14
- smuggler / food on Ghorath-Moraq / Sandstorm: 10
- smuggler / food on Ghorath-Moraq / Heat: 9
- reckless / water on Kharûn-Kaleth / Heat: 8
- smuggler / food on Moraq-Brineford / Sandstorm: 8
- smuggler / water on Veythar-Ghorath / Heat: 8
- cautious / food on Thalor-Torvern / Wind: 7
- smuggler / food on Moraq-Brineford / Heat: 7
- reckless / water on Kharûn-Draven / Heat: 6
- greedy / food on Kharûn / dock: 6
- sarn / food on Kaleth / dock: 6
- reckless / food on Kharûn-Brineford / Wind: 6
- cautious / food on Kaleth-Kharûn / Wind: 5
- sarn / water on Kaleth-Kharûn / Wind: 5
- sarn / food on Kharûn-Draven / Wind: 5
- cautious / water on Kaleth-Kharûn / Heat: 5
- reckless / food on Draven-Kharûn / Wind: 5
- reckless / food on Kaleth-Zamath / Fog: 5
- sarn / food on Draven-Kharûn / Wind: 5
- reckless / water+food on Kharûn-Brineford / Fog: 4
- smuggler / food on Moraq-Brineford / Wind: 4
- greedy / food on Kaleth-Kharûn / Wind: 4
- cautious / water on Kharûn-Kaleth / Heat: 4

## Smuggling

Smuggler median coin: 10. Greedy trader median coin: 6.
Smuggler fines per run: 0.26. Confiscations per run: 0.22. Fine coin per run: 3.2.

## Haggle

Haggle uses: 2110. Average coin saved per use: 8.69. Total coin saved: 18333.

## Sarn ending

- greedy: 0 of 100 reached the ending, none.
- cautious: 0 of 100 reached the ending, none.
- reckless: 0 of 100 reached the ending, none.
- smuggler: 0 of 100 reached the ending, none.
- sarn: 0 of 100 reached the ending, none.

## Stuck runs, exceptions, and impossible states

- unpaid cargo greedy seed 1005: event gift with no purchase price
- unpaid cargo greedy seed 1008: event gift with no purchase price
- unpaid cargo greedy seed 1016: event gift with no purchase price
- unpaid cargo greedy seed 1017: event gift with no purchase price
- unpaid cargo greedy seed 1018: event gift with no purchase price
- unpaid cargo greedy seed 1023: event gift with no purchase price
- unpaid cargo greedy seed 1027: event gift with no purchase price
- unpaid cargo greedy seed 1028: event gift with no purchase price
- unpaid cargo greedy seed 1035: event gift with no purchase price
- unpaid cargo greedy seed 1037: event gift with no purchase price
- unpaid cargo greedy seed 1039: event gift with no purchase price
- unpaid cargo greedy seed 1047: event gift with no purchase price
- unpaid cargo greedy seed 1059: event gift with no purchase price
- unpaid cargo greedy seed 1061: event gift with no purchase price
- unpaid cargo greedy seed 1065: event gift with no purchase price
- unpaid cargo greedy seed 1067: event gift with no purchase price
- unpaid cargo greedy seed 1074: event gift with no purchase price
- unpaid cargo greedy seed 1077: event gift with no purchase price
- unpaid cargo greedy seed 1099: event gift with no purchase price
- unpaid cargo cautious seed 2008: event gift with no purchase price
- unpaid cargo cautious seed 2011: event gift with no purchase price
- unpaid cargo cautious seed 2012: event gift with no purchase price
- unpaid cargo cautious seed 2016: event gift with no purchase price
- unpaid cargo cautious seed 2020: event gift with no purchase price
- unpaid cargo cautious seed 2022: event gift with no purchase price
- unpaid cargo cautious seed 2023: event gift with no purchase price
- unpaid cargo cautious seed 2025: event gift with no purchase price
- unpaid cargo cautious seed 2026: event gift with no purchase price
- unpaid cargo cautious seed 2028: event gift with no purchase price
- unpaid cargo cautious seed 2029: event gift with no purchase price
- unpaid cargo cautious seed 2033: event gift with no purchase price
- unpaid cargo cautious seed 2034: event gift with no purchase price
- unpaid cargo cautious seed 2035: event gift with no purchase price
- unpaid cargo cautious seed 2037: event gift with no purchase price
- unpaid cargo cautious seed 2040: event gift with no purchase price
- unpaid cargo cautious seed 2041: event gift with no purchase price
- unpaid cargo cautious seed 2045: event gift with no purchase price
- unpaid cargo cautious seed 2052: event gift with no purchase price
- unpaid cargo cautious seed 2053: event gift with no purchase price
- unpaid cargo cautious seed 2055: event gift with no purchase price
- unpaid cargo cautious seed 2058: event gift with no purchase price
- unpaid cargo cautious seed 2065: event gift with no purchase price
- unpaid cargo cautious seed 2074: event gift with no purchase price
- unpaid cargo cautious seed 2078: event gift with no purchase price
- unpaid cargo cautious seed 2080: event gift with no purchase price
- unpaid cargo cautious seed 2082: event gift with no purchase price
- unpaid cargo cautious seed 2083: event gift with no purchase price
- unpaid cargo cautious seed 2086: event gift with no purchase price
- unpaid cargo cautious seed 2087: event gift with no purchase price
- unpaid cargo cautious seed 2091: event gift with no purchase price
- unpaid cargo cautious seed 2095: event gift with no purchase price
- unpaid cargo cautious seed 2100: event gift with no purchase price
- unpaid cargo reckless seed 3002: event gift with no purchase price
- unpaid cargo reckless seed 3003: event gift with no purchase price
- unpaid cargo reckless seed 3004: event gift with no purchase price
- unpaid cargo reckless seed 3006: event gift with no purchase price
- unpaid cargo reckless seed 3007: event gift with no purchase price
- unpaid cargo reckless seed 3011: event gift with no purchase price
- unpaid cargo reckless seed 3013: event gift with no purchase price
- unpaid cargo reckless seed 3019: event gift with no purchase price
- unpaid cargo reckless seed 3021: event gift with no purchase price
- unpaid cargo reckless seed 3023: event gift with no purchase price
- unpaid cargo reckless seed 3027: event gift with no purchase price
- unpaid cargo reckless seed 3030: event gift with no purchase price
- unpaid cargo reckless seed 3036: event gift with no purchase price
- unpaid cargo reckless seed 3047: event gift with no purchase price
- unpaid cargo reckless seed 3049: event gift with no purchase price
- unpaid cargo reckless seed 3050: event gift with no purchase price
- unpaid cargo reckless seed 3053: event gift with no purchase price
- unpaid cargo reckless seed 3061: event gift with no purchase price
- unpaid cargo reckless seed 3066: event gift with no purchase price
- unpaid cargo reckless seed 3070: event gift with no purchase price
- unpaid cargo reckless seed 3071: event gift with no purchase price
- unpaid cargo reckless seed 3081: event gift with no purchase price
- unpaid cargo reckless seed 3083: event gift with no purchase price
- unpaid cargo reckless seed 3086: event gift with no purchase price
- unpaid cargo reckless seed 3087: event gift with no purchase price
- unpaid cargo reckless seed 3091: event gift with no purchase price
- unpaid cargo reckless seed 3095: event gift with no purchase price
- unpaid cargo reckless seed 3097: event gift with no purchase price
- unpaid cargo smuggler seed 4012: event gift with no purchase price
- unpaid cargo smuggler seed 4013: event gift with no purchase price
- unpaid cargo smuggler seed 4016: event gift with no purchase price
- unpaid cargo smuggler seed 4018: event gift with no purchase price
- unpaid cargo smuggler seed 4025: event gift with no purchase price
- unpaid cargo smuggler seed 4027: event gift with no purchase price
- unpaid cargo smuggler seed 4050: event gift with no purchase price
- unpaid cargo smuggler seed 4063: event gift with no purchase price
- unpaid cargo smuggler seed 4065: event gift with no purchase price
- unpaid cargo smuggler seed 4067: event gift with no purchase price
- unpaid cargo smuggler seed 4068: event gift with no purchase price
- unpaid cargo smuggler seed 4070: event gift with no purchase price
- unpaid cargo smuggler seed 4071: event gift with no purchase price
- unpaid cargo smuggler seed 4076: event gift with no purchase price
- unpaid cargo smuggler seed 4082: event gift with no purchase price
- unpaid cargo smuggler seed 4084: event gift with no purchase price
- unpaid cargo sarn seed 5004: event gift with no purchase price
- unpaid cargo sarn seed 5006: event gift with no purchase price
- unpaid cargo sarn seed 5009: event gift with no purchase price
- unpaid cargo sarn seed 5013: event gift with no purchase price
- unpaid cargo sarn seed 5017: event gift with no purchase price
- unpaid cargo sarn seed 5031: event gift with no purchase price
- unpaid cargo sarn seed 5032: event gift with no purchase price
- unpaid cargo sarn seed 5037: event gift with no purchase price
- unpaid cargo sarn seed 5038: event gift with no purchase price
- unpaid cargo sarn seed 5041: event gift with no purchase price
- unpaid cargo sarn seed 5042: event gift with no purchase price
- unpaid cargo sarn seed 5048: event gift with no purchase price
- unpaid cargo sarn seed 5050: event gift with no purchase price
- unpaid cargo sarn seed 5052: event gift with no purchase price
- unpaid cargo sarn seed 5056: event gift with no purchase price
- unpaid cargo sarn seed 5064: event gift with no purchase price
- unpaid cargo sarn seed 5065: event gift with no purchase price
- unpaid cargo sarn seed 5066: event gift with no purchase price
- unpaid cargo sarn seed 5070: event gift with no purchase price
- unpaid cargo sarn seed 5077: event gift with no purchase price
- unpaid cargo sarn seed 5078: event gift with no purchase price
- unpaid cargo sarn seed 5079: event gift with no purchase price
- unpaid cargo sarn seed 5080: event gift with no purchase price
- unpaid cargo sarn seed 5085: event gift with no purchase price
- unpaid cargo sarn seed 5087: event gift with no purchase price
- unpaid cargo sarn seed 5093: event gift with no purchase price
- unpaid cargo sarn seed 5094: event gift with no purchase price
- unpaid cargo sarn seed 5098: event gift with no purchase price

Stuck: 0. Exceptions: 0. Unpaid event cargo: 124. Other impossible states: 0.

## What never came up, and what came up far more

Events never drawn: TE-DS-04, TE-SF-02, TE-SF-03, TE-HL-04, TE-CO-02, TE-CO-04, TE-TR-01, TE-TR-02, TE-TR-03, TE-TR-04, TE-TR-05, TE-SF-05, TE-CB-02, TE-CB-03, TE-CB-04, TE-CB-05, TE-CB-06

Goods never traded: Water, Rations, Shimmersteel, Shimmersteel Cookware, Living Lumber, Hulv Bone, Giant Duzhu Hide, Pincer Beast Fur, Clack Fiend Molt-skin, Clack Fiend Larvae, Sweetrock, Sweet Bliss Pomegranates, Terrorshriek Talons, Ishka Crafted Music Makers, Sea Water

Towns never visited: Ashar, Sorel, Kethra, Neth, Rukh

Mounts never owned: thrask_2, thrask_3, thrask_4, thrask_5, thrask_6, duzhu_1, duzhu_2, duzhu_3, duzhu_4, duzhu_5, duzhu_6, pincer_1, pincer_2, pincer_3, pincer_4, pincer_5, pincer_6

Agents never hired: Haggler, Smuggler, Survivalist

Achievements never unlocked: ACH_FIRST_HEIRLOOM, ACH_SARNS_REST, ACH_EVERY_ROAD, ACH_SCRUBSTONE_HOARD

Events that came up far more than the rest: TE-SC-04 (446).
Goods that came up far more than the rest: Khor Crafted Tools (365).
Towns that came up far more than the rest: Kharûn (500).

## Money sources

Market sales: 371401 coin. Tavern sales: 53306 coin. Event coin gained: 0.
No single money source ran far ahead of the others.

## Five most surprising findings

1. Every one of the 500 runs died of thirst, starvation, or both. The longest run lasted 28 days, and no style reached day 50.
2. The lean thrask kit does not survive ordinary roads. Heat on the Kharûn–Kaleth road was the most common first dry-out, and every style ran out of food or water.
3. No run bought a Sarn Heirloom. The cheapest heirloom is 600 coin at Kharûn, and the richest purse at death was 592 coin.
4. Smuggling paid only a little more than greedy trade. Smuggler median coin was 10 against greedy 6, with about one fine and one confiscation every four smuggler runs, and every smuggler still died broke.
5. Road cards handed out unpaid cargo in 124 runs, and TE-SC-04 Thin Shade opened in 446 runs. No run bought a mount or hired an agent, and Haggle saved about 9 coin each time it was used.

