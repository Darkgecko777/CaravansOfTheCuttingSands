# Launch checks, 30 Dec 2026

Captured at commit 86be270 (working tree).

| File | Scene | State |
| --- | --- | --- |
| disabled_buy.png | SampleScene | Market at Kharûn with no good selected. Buy reads Select a good. Sell reads None held. |
| disabled_swift.png | SampleScene | Gates at Kharûn with no action points. Send a sand swift reads Need 2 action points. |
| road_wrapped_lines.png | SampleScene | Road to Kaleth in fog. Two long ambient lines wrap under Food and Water and stay inside the panel. |

## 1. No endless money loop

Live `CaravanSession` trades used `prices.json`. Same-town buy then sell of Shimmersteel Jars at Kharûn lost coin on every round: first profit -17, last profit -44 as stock thinned. The merchant spread is why that loop never pays.

The most profitable opening good on each neighbour pair was almost always water. Opening gaps after spread ran from -4 to +3. Over 30 days, 19 of 20 pairs never paid. Torvern–Brineford water went from -18 to +7 on the second round and then stopped. Origin-good loops on all 20 pairs stayed unpaid, with only a few one-off profits that then went back to losses.

No loop kept paying at the same rate. Price recovery and the player's supply and demand impact were left as they were. Before and after numbers are the same.

## 2. Old saves still load

A mid-run save from `d18ff9e` held coin 78641, day 2, hour 12, dock Kharûn, cargo 2 (one Shimmersteel Jar and one Water), mount thrask_2, Haggler hired, one Sarn Heirloom, Lore Book jars unlocked, and a logged buy. Loading it on this build matched coin, cargo, mount, agents, map pieces, logbook, Lore Book unlocks, and the day. A second load stayed at coin 78641 and one piece. The old `patron`, `influence`, and `kharunPoints` fields were ignored with no error.

## 3. Quitting right after paying

The first check found that hire, heirloom, goods, and start-leg did not mark the run to save at once. Those payments now mark the save immediately. After pay, quit, and continue:

| Payment | Coin | Thing paid for | Result |
| --- | --- | --- | --- |
| Buy mount | 80000 to 79800 | thrask_2 | match |
| Hire agent | 80000 to 79500 | Haggler hired | match |
| Buy map piece | 80000 to 79400 | piece 1 owned | match |
| Buy goods | 80000 to 79962 | one Shimmersteel Jar | match |
| Start a leg | 80000 unchanged | travelling to Draven | match |

Each of those also wrote the autosave with `SaveDue` true. Coin and the paid item stayed together after resume.

## 4. Locked actions say why

Grey plates now name what is missing, and the text stays inside the plate.

- Buy: Select a good / None for sale / Need N coin / Cargo full / Too heavy / Cannot buy
- Sell: Select a good / None held / This place does not buy it / Cannot sell
- Quantity minus: Select a good / Quantity is 1
- Quantity plus: Select a good / Cannot buy more
- Max buy: Select a good, or the Buy lock reason
- Sell all: the Sell lock reason
- Rest: Already on the road / Already rested this visit
- Socialise: Already on the road / Need 1 action point
- Haggle: Already on the road / Need 1 action point
- Send a sand swift: Already on the road / Sarn's Rest has no market to scout / Light a neighbour road first / Need 2 action points
- Fill water / Fill food: Already on the road / Fill water · full / Fill food · full / Fill water · none for sale / Fill food · none for sale / Need N coin
- Neighbour roads and the Sarn road: Already on the road
- Embark: Already on the road / Light a road first
- Sarn's Rest Embark: Need all five Sarn Heirlooms
- Encounter choices: Need N action point(s) / Need more rations / Need N coin / Turn back only when the origin is the quicker road to the rumour
- Stables Buy: Need N coin
- Shed Confirm: Cargo does not fit
- Heirloom Buy: Need N coin
- HIRE: Need 500 coin / Both agent slots are full
- Quiet Buy: None for sale / Need N coin / Cargo full / Too heavy / Cannot buy
- Quiet Sell: None held / Cannot sell
- Wait until dawn / Wait until dusk: Already dawn / Already dusk
- Forage: Need 1 action point / Already foraged this camp
- Pause, 1×, 2×, 4×: Not on the road / The road is held

Lore Book tabs disable only while the book is not live. Intro and hint overlays lock the plates behind them.

## 5. Road text overlap

Each road-log line now takes the height its wrap needs. If both lines would leave the panel, the type shrinks until they fit. The fog shot shows two long wrapped lines stacked without overlap.
