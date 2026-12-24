using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Caravans.FrontDoor;
using Caravans.Play;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One menu walks every screen and writes 1920x1080 pictures for the art review.
// It changes no colours, layout, or copy.
public static class UiScreenshots
{
    const string RunKey = "Caravans.UiShots";
    const string OnlyKey = "Caravans.UiShots.Only";
    const string SkipPrepareKey = "Caravans.UiShots.SkipPrepare";
    const string ListKey = "Caravans.UiShots.List";
    const string FolderKey = "Caravans.UiShots.Folder";
    const string SandboxKey = "Caravans.UiShots.SaveDir";
    const string PrevKey = "Caravans.UiShots.PrevSize";
    const string PrevOk = "Caravans.UiShots.PrevOk";
    const string BackgroundKey = "Caravans.UiShots.Background";
    const string BackgroundOk = "Caravans.UiShots.BackgroundOk";
    const string TitleScenePath = "Assets/Scenes/TitleScreen.unity";
    const int Width = 1920;
    const int Height = 1080;
    const double StepSeconds = 40d;
    const string SteamOffVariable = "CARAVANS_EDITOR_NO_STEAM";

    enum Kind { Title, Play, PlayMap }
    enum Phase { Wait, Apply, Settle, Refresh, AfterRefresh, Capture, WaitFile }

    struct Shot
    {
        public string Apply;
        public string File;
        public string Scene;
        public string State;
        public Kind Need;
        public Kind Until;
    }

    static readonly Shot[] Shots =
    {
        ShotOf("title", "01_title.png", "TitleScreen", "Compact wood panel under the tagline, desert around it. No save on disk, so the menu is text-only NEW GAME, OPTIONS, and EXIT, with NEW GAME selected. The selected row keeps a warm gold label, #E0B070. Options closed. The sand is blowing.", Kind.Title, Kind.Title),
        ShotOf("title-options", "02_title_options.png", "TitleScreen", "Options open on the wood panel over the main menu. Master, music, and SFX sliders, then Display: Windowed and the resolution greyed out, the line Display settings apply in the built game, Show intro again, Show hints again, and Close. A checked row keeps a warm gold label, #E0B070. A hover strip is only for a hovered row. No bone frame.", Kind.Title, Kind.Title),
        ShotOf("title-continue", "04_title_continue.png", "TitleScreen", "A valid save exists. The wood panel grows to four text-only rows: CONTINUE, NEW GAME, OPTIONS, and EXIT. CONTINUE sits above NEW GAME in the same style, and that label brightens. Options closed.", Kind.Title, Kind.Title),
        ShotOf("title-new-confirm", "05_title_new_confirm.png", "TitleScreen", "NEW GAME pressed with a save on disk. A wood confirmation over a dark backdrop reads 'Start a new run?' and 'This overwrites your saved run.', with text-only NEW GAME and BACK rows. BACK keeps a warm gold label, #E0B070. The title menu items are hidden.", Kind.Title, Kind.Title),
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("intro", "03_intro_card.png", "SampleScene", "Intro card centred over the House at Kharûn, shown when Show intro again is on. Header, body, tagline, and BEGIN as a menu row. The body names the caravan and the purse of scrubstone. Play input is locked.", Kind.Play, Kind.Play),
        ShotOf("factor-hint", "68_factor_hint.png", "SampleScene", "First Gesh slip on the House at Kharûn. A hide slip with a shimmer edge shows his portrait, the header Gesh, your servant, and Master, your packs are empty. Start at the Market: click its seal below. His introduction sits above that line when it has not been seen. Continue and Skip the hints are text rows. The Market seal carries a shimmer edge. The packs are empty.", Kind.Play, Kind.Play),
        ShotOf("seed", null, null, null, Kind.Play, Kind.Play),
        ShotOf("market-empty", "10_market_empty.png", "SampleScene", "Market at Kharûn. No cell is selected. Shop and caravan cells carry a thin role border: amber where Kharûn makes the good, sage where a workshop here uses it. Dream Lotus Nectar, Sweet Bliss Pomegranates, and Eyes of Arkhul are off this board, so the rust border is absent. Made-here amber and needed-here sage still show. Water and sea water stay plain. There is no key. The centre column reads Recent trades and the seeded buys. The caravan holds the seeded cargo. The town panel shows House Kharûn, Rank 0, and progress 0 / 100, and beside it Patron: House Kharûn. Haggle holds an open tooltip. The top bar shows two of four action pips, water and rations, and the cargo cap is 8/20. The rank line is off the top bar.", Kind.Play, Kind.Play),
        ShotOf("market-buy", "11_market_selected_buy.png", "SampleScene", "Market at Kharûn. A shop cell with stock is selected, and the selected frame still reads over its role border. The centre column shows that good, and its name holds an open tooltip with the decay line and the role line in that role's colour. The town panel shows House Kharûn, Rank 0, and progress 0 / 100, and beside it Patron: House Kharûn. The top bar shows water and rations, and the cargo cap is 8/20.", Kind.Play, Kind.Play),
        ShotOf("market-sort", "12_market_sort_menu.png", "SampleScene", "Market at Kharûn. The sort menu is open. The town panel shows House Kharûn, Rank 0, and progress 0 / 100. The top bar shows water and rations, and the cargo cap is 8/20.", Kind.Play, Kind.Play),
        ShotOf("market-wagon", "13_market_selected_caravan.png", "SampleScene", "Market at Kharûn. A caravan cell is selected, and the selected frame still reads over its role border. Shop and caravan cells use the same amber, sage, and rust-red borders. The town panel shows House Kharûn, Rank 0, and progress 0 / 100. The top bar shows water and rations, and the cargo cap is 8/20.", Kind.Play, Kind.Play),
        ShotOf("ridgewatch", "15_market_ridgewatch.png", "SampleScene", "Market parked at Ridgewatch, so the top bar shows that longer name beside the water and rations readout. Dream lotus nectar carries the rust-red contraband border. The town panel shows House Kharûn, Rank 0, and progress 0 / 100, and beside it Patron: none. That patron line holds an open tooltip about a rival patron's cut, and the rank line does not clip the Ridgewatch name. The cargo cap is 8/20. The caravan still holds the seeded cargo.", Kind.Play, Kind.Play),
        ShotOf("inn", "20_plaza_inn.png", "SampleScene", "Tavern at Kharûn. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. A quiet-trade sheet between the kit and the map board lists Dream Lotus Nectar, Sweet Bliss Pomegranates, and Eyes of Arkhul, each with an offer line and a Buy plate. Fill water and Fill food are on the Gates. The top bar shows two of four action pips, water and rations, and the cargo cap is 8/20. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("gates", "21_plaza_gates.png", "SampleScene", "Plaza, Gates, at Kharûn. No road is lit. Neighbour road buttons sit inside the gates panel. Send a sand swift is grey and holds an open tooltip. Fill water and Fill food sit above Embark. There is no pace row. The House seal is on the dock. The place name is centred in the top bar. The top bar shows two of four action pips, water and rations, and the cargo cap is 8/20. No empty strip sits under the bar. The three weather masses show as soft static haze patches where a new game places them. The painted map is the whole region, from Rukh and Sarn's Rest at the top down to Sorel, letterboxed above the band. Place names sit on dark backings over the painted names. Kharûn is white and the other names are pale cream. There is no destination circle. The talk on the band fits on two lines and is not cut short.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("logbook", "40_logbook.png", "SampleScene", "Logbook open over the market at Kharûn, between the bars. The sheet has a warm stone rim and no teal. A Sarn Heirlooms block lists one Sarn Heirloom, its city, and the day it was bought. Messenger reports lists one sand swift from Draven. Rumours heard lists one line for Shimmersteel Jars in Zamath. Both sit above Road notes. Seeded buy and sale figures are on the rows. Good names are fully readable. An unseen price is a dash.", Kind.Play, Kind.Play),
        ShotOf("options", "41_pause_menu.png", "SampleScene", "Pause menu open over the Kharûn market. Compact wood panel, text-only RESUME, OPTIONS, MAIN MENU, and QUIT. The selected row keeps a warm gold label, #E0B070. Options sits at the far right of the top bar, past a steel line.", Kind.Play, Kind.Play),
        ShotOf("travel", "30_travel_map.png", "SampleScene", "Gates at Kharûn with the Draven road lit. A thin dotted bright-gold trail is up. There is no destination circle. Kharûn is white, Draven is gold, and the other place names are pale cream on dark backings. The player token is the duzhu. NPC merchants are static duzhu tokens. Neighbour road buttons stay on the gates panel. Send a sand swift is live and holds an open tooltip. The top bar shows two of four action pips, water and rations, and the cargo cap is 8/20.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("road", "31_road_choice.png", "SampleScene", "Gates at Kharûn with the Draven road lit. Send a sand swift is live. Fill water and Fill food sit above Embark. There is no pace row on this panel. Embark is live. The player token is the duzhu. No card covers the map.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("depart", "32_departure.png", "SampleScene", "En route to Draven, paused, opening on Highlands. The mount walks behind the near strip and in front of the mid layer. The side-scroller fills the band between the top bar and the travel panel. Camp is live. Steady, Push, and Fast are live. There is no Careful plate. The top bar shows two of four action pips, water and rations, and the cargo cap is 8/20.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("encounter", "33_encounter.png", "SampleScene", "Encounter card open on the Draven road. The title is Soft Ground. The scene, two choices, and a hint under each choice are visible.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("event-card", "33b_event_card.png", "SampleScene", "On the Draven road, mid-leg, the side-scroller is up. Dagh Counts Packs is open: the title, the scene, and three choices with a hint under each.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("camp", "34_camp.png", "SampleScene", "On the road from Kharûn to Draven, opening on Highlands. The mount walks behind the near strip and in front of the mid layer. Camp is pressed on the 180 px travel panel. Forage is on that panel. Steady, Push, and Fast sit on that panel. There is no Careful plate. The top bar shows four action pips and days of water and rations. The road is clear of the Make camp card.", Kind.Play, Kind.Play),
        ShotOf("resume", "35_resume_pace.png", "SampleScene", "On the road from Kharûn to Draven after camp, opening on Highlands. The mount walks behind the near strip and in front of the mid layer. The clock has advanced. Steady is available on the travel panel. Push sits on that panel. Forage is hidden. Dawn and dusk stay off that panel. The top bar shows four action pips. The road is clear of the pace card.", Kind.Play, Kind.Play),
        ShotOf("supplies-hud", "36_supplies_hud.png", "SampleScene", "Market at Kharûn. The town panel shows House Kharûn, Rank 0, and progress 0 / 100. One water skin is aboard. The top bar shows water and rations side by side, 75 L · 4.8 d and 30 kg · 3.5 d, and cargo 1/8. The pack count is the water hover. The weight cap is 20.", Kind.Play, Kind.Play),
        ShotOf("skins-low", "37_skins_low.png", "SampleScene", "The Skins Run Low card on the Draven road, which opens on Highlands. One hide sheet with a shimmer edge, the title and the body in full, cream type and a shimmer header, and one Continue.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("departure-short", "38_departure_short.png", "SampleScene", "You will run dry, before Brineford, with haul 1 water and 1 rations. Take the road anyway and Back are on the card.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("rescue", "39_rescue.png", "SampleScene", "Dry, the lead, and the first highlands rescue line. One Continue. The backdrop does not dismiss it.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("standing-ranks", "42_standing_ranks.png", "SampleScene", "Market at Kharûn. The town panel shows House Kharûn, a forced mid rank (e.g. Rank 5), and progress to the next rank (e.g. 40 / 100). Cream / ink text, circumflex on Kharûn, no toast covering the grid.", Kind.Play, Kind.Play),
        ShotOf("standing-rankup", "43_standing_rankup.png", "SampleScene", "Rank-up toast over the market or dock: 'Your standing with House Kharûn has risen to rank 1.' Short toast, not a modal, hide with a shimmer edge, not the wood pause panel.", Kind.Play, Kind.Play),
        ShotOf("house", "44_house.png", "SampleScene", "House at Kharûn in the morning at rank 4, packs empty. The apartment is the 1920 by 1080 day picture for that rank, filling the screen under the top bar and behind the speaker band and the dock. The combined first slip is open: Gesh's introduction, then Master, your packs are empty. Start at the Market: click its seal below. Continue and Skip the hints are text rows. The Market seal is marked. The House seal carries the select line.", Kind.Play, Kind.Play),
        ShotOf("tavern-locked", "45_tavern_locked.png", "SampleScene", "Kharûn tavern. The board shows Tamsa's Sarn Heirloom, its caption, 600 coin, and a grey Buy because the purse is short. Tamsa, Kharûn tavern keeper, is named under Sarn Heirlooms. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("tavern-buy", "46_tavern_buy.png", "SampleScene", "Kharûn tavern. Tamsa's Sarn Heirloom is on sale at 600 coin, and Buy is a live shared plate at 130 by 64 with cream lettering. Tamsa, Kharûn tavern keeper, is named under Sarn Heirlooms. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("tavern-owned", "47_tavern_owned.png", "SampleScene", "Kharûn tavern after Tamsa's Sarn Heirloom is bought. It reads Owned, shows its caption, and offers Read the fragment. Tamsa, Kharûn tavern keeper, is named under Sarn Heirlooms. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("tavern-leaf", "77_tavern_leaf.png", "SampleScene", "Kharûn tavern with Tamsa's fragment owned. The leaf is open on a hide sheet. The title is Fragment, torn at the fold. The line under it names Sarn, Draven, and 9 Morvek, Year 31. The last line is unfinished at At forty paces the. Close is on the sheet.", Kind.Play, Kind.Play),
        ShotOf("westmark-gate", "48_westmark_gate.png", "SampleScene", "Gates at Westmark. The road to Sarn's Rest sits with the ordinary neighbours whether or not the five fragments are held. This shot holds all five. Leaving is a 12 hour fade, with no travel scene. No card covers the map.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("sarns-rest", "49_sarns_rest.png", "SampleScene", "Sarn's Rest arrival card with all five fragments held, the landing after the 12 hour fade. There is no travel scene. Title and both choices, Embark and Return later, are readable, and Embark is live. The ready line is on the card. Hide with a shimmer edge, not the wood pause panel. The dock seals are hidden.", Kind.Play, Kind.Play),
        ShotOf("end-screen", "50_end_screen.png", "SampleScene", "Embarked ledger. Dates, rank, villages and posts won, and the coin paid for Sarn Heirlooms sit in aligned rows under The ledger. Return to the title is a normal shared plate. Living lumber, the same wood as the pause panel.", Kind.Play, Kind.Play),
        ShotOf("tavern-agents", "51_tavern_agents.png", "SampleScene", "Tavern at Kharûn, rank 1. The Agents block lists Haggler and Guard, unhired, with hire costs (80 / 60) and a live Hire on each. There is no Scout row. The map-piece list is still visible. Hide with a shimmer edge, cream on hide, one frame, type at least 22. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("tavern-agents-hired", "52_tavern_agents_hired.png", "SampleScene", "Tavern at Kharûn with the haggler hired and travelling. The haggler row shows the dawn wage, a live Dismiss, and a live Park. The guard row still shows Hire. No modal. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("map-sandstorm", "54_map_sandstorm.png", "SampleScene", "On the Draven road, paused just out of Kharûn on Highlands, inside a sandstorm. The mount walks behind the near strip and in front of the mid layer. The side-scroller carries a warm ochre grade. Camp is live. Steady, Push, and Fast are live. Forage is hidden. There is no Careful plate. The top bar shows two of four action pips. The leg takes longer.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("map-heat", "55_map_heat.png", "SampleScene", "On the Draven road, paused just out of Kharûn on Highlands, in heat. The mount walks behind the near strip and in front of the mid layer. The side-scroller is washed paler than the clear road. Camp is live. Steady, Push, and Fast are live. Forage is hidden. There is no Careful plate. The top bar shows two of four action pips. The leg takes longer.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("gates-storm", "56_gates_storm_road.png", "SampleScene", "Gates at Kharûn with the Draven road lit. That road opens on Highlands. A sandstorm sits across the middle of it. The storm is a soft ochre haze patch on the painted map, under the bright-gold lit trail. There is no destination circle. Kharûn is white, Draven is gold, and the other place names stay readable over the sand, water, and haze. The duzhu token sits above the patch. Heat and wind show as paler patches where they sit. The weather line reads The road ahead is Sandstorm.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("travel-duzhu", "57_travel_duzhu.png", "SampleScene", "Gates at Kharûn with the Draven road lit. The player token is the duzhu. No highlight and no animation.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("travel-pincer", "58_travel_pincer.png", "SampleScene", "Gates at Kharûn with the Draven road lit. The player token is the pincer beast. No highlight and no animation.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("travel-npcs", "59_travel_npcs.png", "SampleScene", "Gates at Kharûn with the Draven road lit. Rival merchants sit on that road as layered tokens, each with a fixed mount variant and rider. Sela rides a sturdy duzhu with rider D. The first token holds an open tooltip, Sela, House Kharûn. The player token follows the owned mount variant.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("travel-road", "62_travel_road.png", "SampleScene", "On the road from Kharûn to Kaleth. The side-scroller fills the band between the taller top bar and the 180 px travel panel. The bar is 40 percent taller than in town, and that extra height is sky cropped from the top. The second stretch, Dune Sea, is in view. The weather badge on the lower band of the top bar reads Day or Night and the weather. Cargo on the panel is a strip of goods icons with a condition bar under each. The owned duzhu walks behind the near strip and in front of the mid layer, at 1.1 times the thrask height. Camp is live. Steady, Push, and Fast are live. Forage is hidden. There is no Careful plate. The top bar shows two of four action pips. The painted map and the pace bar are hidden.", Kind.Play, Kind.Play),
        ShotOf("travel-dawn", "63_travel_dawn.png", "SampleScene", "On the road from Kharûn to Kaleth, Dune Sea in view, clock pinned near 5.5 so the painted day-part is Dawn. The painted dawn sky and haze strip are up, and the ground carries the dawn tint. The weather badge reads Night and the weather, because night runs until hour 6. The top bar is 40 percent taller. Cargo on the panel is a strip of goods icons with a condition bar under each. The owned duzhu walks behind the near strip and in front of the mid layer, at 1.1 times the thrask height. Camp is live. Steady, Push, and Fast are live. Forage is hidden. The top bar shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("travel-midday", "64_travel_midday.png", "SampleScene", "On the road from Kharûn to Kaleth, Dune Sea in view, clock pinned near 13.5 so the day-part is Midday. The painted midday sky and haze strip are up, and the ground carries the midday tint. The weather badge reads Day and the weather. The top bar is 40 percent taller. Cargo on the panel is a strip of goods icons with a condition bar under each. The owned duzhu walks behind the near strip and in front of the mid layer, at 1.1 times the thrask height. Camp is live. Steady, Push, and Fast are live. Forage is hidden. The top bar shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("travel-dusk", "65_travel_dusk.png", "SampleScene", "On the road from Kharûn to Kaleth, Dune Sea in view, clock pinned near 17.5 so the day-part is Dusk. The painted dusk sky and haze strip are up, and the ground carries the dusk tint. The weather badge reads Day and the weather, because night starts at hour 18. The top bar is 40 percent taller. Cargo on the panel is a strip of goods icons with a condition bar under each. The owned duzhu walks behind the near strip and in front of the mid layer, at 1.1 times the thrask height. Camp is live. Steady, Push, and Fast are live. Forage is hidden. The top bar shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("travel-night", "66_travel_night.png", "SampleScene", "On the road from Kharûn to Kaleth, Dune Sea in view, clock pinned near 21 so the day-part is Night. The painted night sky and haze strip are up, and the ground carries the night tint. The weather badge reads Night and the weather. The top bar is 40 percent taller. Cargo on the panel is a strip of goods icons with a condition bar under each. The owned duzhu walks behind the near strip and in front of the mid layer, at 1.1 times the thrask height. Camp is live. Steady, Push, and Fast are live. Forage is hidden. The top bar shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("tavern-park", "67_tavern_park.png", "SampleScene", "Tavern at Kharûn, rank 3. The haggler is hired and parked here, with Recall and Dismiss. The guard is hired and travelling, and Park is grey because this town already holds the haggler. The map-piece list is still visible. The entry card is already closed.", Kind.Play, Kind.Play),
        ShotOf("tavern-entry", "69_tavern_entry.png", "SampleScene", "Kharûn tavern at midday. A wood card over the tavern reads Kharûn Tavern, the place line, the two midday paragraphs, and a text-only Continue.", Kind.Play, Kind.Play),
        ShotOf("sarns-rest-locked", "70_sarns_rest_locked.png", "SampleScene", "Sarn's Rest arrival card with two fragments held, the landing after the 12 hour fade. There is no travel scene. Embark is grey, and the card says Embark is locked until you hold all five Sarn Heirlooms. You hold 2 of 5. Return later stays live. The dock seals are hidden.", Kind.Play, Kind.Play),
        ShotOf("city-zamath", "71_tavern_zamath.png", "SampleScene", "Tavern at Zamath. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. A small board shows Lothe's Sarn Heirloom beside the quiet-trade sheet. The quiet-trade price and Buy sit at the bottom-left of that sheet, and the fragment Buy sits at the bottom-left of its board. The offer line and the caption end above those buttons. The hire list stays off. The entry card is already closed. The Zamath location picture is the ground. The top bar names Zamath, centred in the bar, and shows two of four action pips. No rumour line sits on the bar.", Kind.Play, Kind.Play),
        ShotOf("city-thalor", "72_tavern_thalor.png", "SampleScene", "Tavern at Thalor. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. A small board shows that city's Sarn Heirloom. The hire list stays off. The entry card is already closed. The Thalor location picture is the ground. The top bar names Thalor and shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("city-veythar", "73_tavern_veythar.png", "SampleScene", "Tavern at Veythar. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. A small board shows that city's Sarn Heirloom. The hire list stays off. The entry card is already closed. The Veythar location picture is the ground. The top bar names Veythar and shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("city-ghorath", "74_tavern_ghorath.png", "SampleScene", "Tavern at Ghorath. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. A small board shows Nashak's Sarn Heirloom. The hire list stays off. The entry card is already closed. The Ghorath location picture is the ground. The top bar names Ghorath and shows two of four action pips.", Kind.Play, Kind.Play),
        ShotOf("stables", "75_stables.png", "SampleScene", "Stables at Kharûn. Two hide panels. The left reads New mounts come in each month, then Your mount, the owned duzhu, with its layered picture of that variant and the player rider, and the labelled price, speed, cargo space, cargo weight, ration capacity, water capacity, and daily water and rations. The right is a short list: a header row, then one row for each of this month's five mounts, with the name, the type, the price, and Buy. All five rows show above the speaker band. The talk on the band fits on two lines and is not cut short.", Kind.Play, Kind.Play),
        ShotOf("tavern-rumours", "76_tavern_rumours.png", "SampleScene", "Tavern at Kharûn. The right-hand board lists two active rumours, each with the good, the town, the buy, the sell, and the days left. The Tavern seal shows no rumour count. The entry card is already closed. The map pieces stay on the board.", Kind.Play, Kind.Play),
        ShotOf("lore-goods", "78_lore_book_goods.png", "SampleScene", "Lore Book open beside Logbook on the top bar. The page is the lighter cream palestone face with one plain dark edge on all four sides. The Goods tab is selected. Living Lumber is open, with the Zamath tag in that house's dark wine red, the picture filling the frame, the entry, and the trade facts in one tight block with dark labels. Locked rows read Not yet bought in full ink, with a locked tint. The selected row is an amber highlight with an umber bar. The list ends on a full row.", Kind.Play, Kind.Play),
        ShotOf("lore-places", "79_lore_book_places.png", "SampleScene", "Lore Book open on the Places tab. The page is the lighter cream palestone face. Kharûn is selected. The entry reads Tier 2 of 3, with the unlocked paragraphs and the line Visit the tavern here again to learn more. Every town name stays on the list. The list ends on a full row.", Kind.Play, Kind.Play),
        ShotOf("travel-rival", "80_travel_rival_pass.png", "SampleScene", "On the road from Kharûn to Kaleth, Dune Sea in view. A small slip reads Sela, House Kharûn · Shimmersteel Jars, Lurkthorn Flesh. Sela's sturdy duzhu with rider D is mid-slide in the opposite lane, behind the near strip and in front of the mid layer. The weather badge sits on the lower band of the taller top bar. The place name is centred in that bar. Cargo on the panel is a strip of goods icons.", Kind.Play, Kind.Play),
        ShotOf("sand-swift", "81_gates_sand_swift_slip.png", "SampleScene", "Gates at Kharûn with the Draven road lit. A hide slip with a shimmer edge reads Sand swift from Draven, the highest demand and the highest supply with their prices, Written in your logbook, and Close. The slip blocks the pause menu. No report line sits on the gates panel or the top bar.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("speaker-intro", "82_speaker_intro.png", "SampleScene", "Market at Kharûn, first visit to Sadek. The fixed bottom speaker band shows his painterly portrait in the square bone frame, the name SADEK, the role Market clerk, and his intro. No name is cut off, and there is no stray bar under the portrait. The band does not cover Buy, Sell, Haggle, Sort, or the weight line. The talk fits on two lines and is not cut short.", Kind.Play, Kind.Play),
        ShotOf("speaker-repeat", "83_speaker_repeat.png", "SampleScene", "Tavern at Zamath after Lothe has already been met. The fixed bottom speaker band shows Lothe, the role Clerk of the Neth embassy, and a later line, not her intro. The entry card is already closed. The band sits clear of Rest, Socialize, and the waits. The talk fits on two lines and is not cut short.", Kind.Play, Kind.Play),
        ShotOf("speaker-tavern-keeper", "84_speaker_tavern_keeper.png", "SampleScene", "Tavern at Thalor. The fixed bottom speaker band names Tavern keeper, with no role under the name. The entry card is already closed. The band sits clear of Rest, Socialize, and the waits. The talk fits on two lines and is not cut short.", Kind.Play, Kind.Play),
        ShotOf("lore-notice", "85_lore_notice.png", "SampleScene", "New Lore Added notice over the Kharûn market. The card reads New Lore Added and Living Lumber. It is a palestone face with one plain dark edge and an amber accent.", Kind.Play, Kind.Play),
    };

    // Store capture, editor-only. Not part of the review walk.
    static readonly Shot[] StoreShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("store-market-buy", "store_01_market_buy.png", "SampleScene", "Kharûn market, a shop row selected, the trade strip ready to buy, caravan partly loaded.", Kind.Play, Kind.Play),
        ShotOf("store-market-sell", "store_02_market_sell.png", "SampleScene", "Draven market, a caravan row selected, ready to sell at a profit.", Kind.Play, Kind.Play),
        ShotOf("store-living-lumber", "store_03_market_living_lumber.png", "SampleScene", "Zamath market, Living Lumber selected, its eyes clear.", Kind.Play, Kind.Play),
        ShotOf("store-tavern-agents", "store_04_tavern_agents.png", "SampleScene", "Kharûn tavern hire board, no entry card.", Kind.Play, Kind.Play),
        ShotOf("store-tavern-rumours", "store_05_tavern_rumours.png", "SampleScene", "Kharûn tavern with the rumours board, no entry card.", Kind.Play, Kind.Play),
        ShotOf("store-gates-route", "store_06_gates_route.png", "SampleScene", "Kharûn Gates, the dotted ink route lit, rival tokens on the map.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("store-road-day-riders", "store_07_road_day_riders.png", "SampleScene", "Day road, the duzhu with its rider.", Kind.Play, Kind.Play),
        ShotOf("store-rival-pass", "store_08_rival_pass.png", "SampleScene", "Rival passing, fully faded in, facing its way of travel.", Kind.Play, Kind.Play),
        ShotOf("store-stables", "store_09_stables.png", "SampleScene", "Kharûn Stables, the owned duzhu and the monthly list.", Kind.Play, Kind.Play),
        ShotOf("store-house-apartment", "store_10_house_apartment.png", "SampleScene", "House apartment at Kharûn, no Gesh slip over it.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] JuiceShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("juice-buy-stack", "juice_01_buy_stack.png", "SampleScene", "Kharûn market after quick buys, rising coin numbers stacked.", Kind.Play, Kind.Play),
        ShotOf("juice-sale-profit", "juice_02_sale_profit.png", "SampleScene", "Draven sale with a profit line and a rising sale number.", Kind.Play, Kind.Play),
        ShotOf("juice-sale-loss", "juice_03_sale_loss.png", "SampleScene", "Draven sale with a loss line and a rising sale number.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] TravelShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("travel-midday", "travel_01_dune_day.png", "SampleScene", "Dune Sea road, day. The mount walks behind the near strip, lower quarter covered by the near ground, contact shadow visible.", Kind.Play, Kind.Play),
        ShotOf("travel-night", "travel_02_dune_night.png", "SampleScene", "Dune Sea road, night. The mount walks behind the near strip, lower quarter covered by the near ground, contact shadow visible.", Kind.Play, Kind.Play),
        ShotOf("travel-draven", "travel_03_draven.png", "SampleScene", "Draven road. The mount stands on the near ground behind that edge, lower quarter covered by the near ground, contact shadow visible.", Kind.Play, Kind.Play),
        ShotOf("travel-rival", "travel_04_rival_pass.png", "SampleScene", "Rival pass. The rival is fully faded in and clear of the player.", Kind.Play, Kind.Play),
        ShotOf("travel-flag", "travel_05_flag.png", "SampleScene", "Dune Sea road with a gold flag ahead of the marker on the travel bar, and the tell line in the road log.", Kind.Play, Kind.Play),
        ShotOf("travel-pace", "travel_06_pace.png", "SampleScene", "Travel panel showing Camp, Steady, and Fast, with no Push.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] AgentEscortShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("agent-escorts-one", "agent_escorts_one.png", "SampleScene", "Dune Sea road with the Guard hired and travelling, one escort thrask behind the player.", Kind.Play, Kind.Play),
        ShotOf("agent-escorts-two", "agent_escorts_two.png", "SampleScene", "Dune Sea road with the Guard and the Haggler hired and travelling, two escort thrasks staggered behind the player.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] WeatherShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("weather-storm-a", "weather_01_storm.png", "SampleScene", "Dune Sea road inside a sandstorm. Fine blowing sand covers the travel view.", Kind.Play, Kind.Play),
        ShotOf("weather-storm-b", "weather_02_storm.png", "SampleScene", "The same sandstorm a moment later, with the sand blown on.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] RoadPanelShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("road-panel-full", "road_panel_01_full.png", "SampleScene", "Dune Sea road, clear weather, full hold. Cargo tiles fill the right of the travel panel.", Kind.Play, Kind.Play),
        ShotOf("road-panel-storm", "road_panel_02_storm.png", "SampleScene", "Dune Sea road in a sandstorm. At-risk goods show an orange outline and a bang.", Kind.Play, Kind.Play),
        ShotOf("road-panel-empty", "road_panel_03_empty.png", "SampleScene", "Dune Sea road with empty packs. The cargo area reads Packs empty.", Kind.Play, Kind.Play),
    };

    static readonly Shot[] EventApShots =
    {
        ShotOf("show-play", null, null, null, Kind.Title, Kind.Play),
        ShotOf("event-ap-paid", "event_ap_01_paid.png", "SampleScene", "Slipface on the Draven road with a paid choice showing 1 action point, and action points above 0.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("event-ap-none", "event_ap_02_none.png", "SampleScene", "Slipface on the Draven road at 0 action points. The paid choice is greyed and reads 1 action point. You have none.", Kind.PlayMap, Kind.PlayMap),
        ShotOf("event-ap-guard", "event_ap_03_guard.png", "SampleScene", "Eyes at Night on the Draven road with the Guard hired and travelling. The waived choice reads Free with your guard.", Kind.PlayMap, Kind.PlayMap),
    };

    const string Notes =
        "The encounter card shows a title, a scene, and two or three choices. A hint can sit under a choice. 33_encounter.png is Soft Ground with hints under both choices. 33b_event_card.png is Dagh Counts Packs, mid-leg on the Draven road, with three choices and their hints. 34_camp.png is the Draven road, opening on Highlands, with Camp pressed on the travel panel and Forage visible. 35_resume_pace.png is that road after camp, opening on Highlands, with the clock advanced and Steady available on the panel. Forage is hidden there. Push sits on the travel panel. The capture holds two of four action pips until camp refills the pool to four. Hovering a good names it and how it fades. On a shop cell, a caravan cell, and the selected name, that line also names the town role in the role colour. On a travel-scene road the weather badge sits on the lower band of the taller top bar and reads Day or Night and the weather. Play has no separate dialog type.\n\n"
        + "21_plaza_gates.png is the gates with no road lit. The painted map is the whole region, from Rukh and Sarn's Rest at the top down to Sorel, letterboxed above the band. 30_travel_map.png is those same gates with the Kharûn to Draven road lit. That gates view is the travel map the player opens, and the neighbour road buttons stay on its panel.\n\n"
        + "31_road_choice.png is the gates panel with the Draven road lit. Fill water and Fill food sit above Embark. The pace plates are not on that panel. Embark leaves. No card covers the map. On a travel-scene road, Camp and the paces sit on the travel panel. On a painted-map leg Camp is on the pace bar, and the pace card opens after camp. The Make camp card stays off.\n\n"
        + "The House seal shows at Kharûn and opens the apartment, the 1920 by 1080 picture for that rank, ranks 1 through 10, day art by day and dusk art at night, filling the screen under the top bar and behind the speaker band and the dock. Hovering a furnishing that is in the room at this rank names it and tells what it is. 44_house.png is that room in the morning at rank 4 with the packs empty, the combined first slip open over it, and the band names Gesh, your servant. The Stables seal shows at Kharûn, Zamath, Thalor, Veythar, and Ghorath. 75_stables.png is that room, with the duzhu owned. The right-hand list is the five mounts drawn for the month, each one short row under a column header, with the name, the type, the price, and Buy. All five rows show above the speaker band. The House seal at every other city stays off while ShowUnfinishedFeatures is off. The Tavern is on at every dock. Rest and Socialize sit side by side, then Wait an hour, Wait until dawn, and Wait until dusk. The first open in a visit shows a wood entry card for the hour, and the tavern shots here already have that card closed. Fill water and Fill food sit on the Gates. At Kharûn the hire board sits beside those waits, and Tamsa sells one Sarn Heirloom. Each of the five city taverns sells its own Sarn Heirloom, with no rank gate and no lead discount. The logbook lists owned fragments under Sarn Heirlooms. Westmark's Gates always offer the road to Sarn's Rest. Embark stays locked until all five fragments are held. The run ends on the Embarked ledger. Options stays on the top bar and opens the pause menu, which is part of play. The title menu is a compact wood panel under the tagline. The title, title Options, and the pause menu use that wood panel and text-only items, with a warm gold label, #E0B070, on a selected or checked row, and a hover strip only while a row is hovered. Title Options includes Show intro again and Show hints again. A click on the dimmer closes Options. Moving a volume slider leaves it open.\n\n"
        + "03_intro_card.png is the intro card, one wood panel over the House at Kharûn. It opens when Show intro again is on. It shows the header, the body, the tagline, and BEGIN as a menu row. The body names the caravan and the purse of scrubstone. Play input is locked.\n\n"
        + "68_factor_hint.png is the first Gesh slip, and a new game opens on it at the House. Hide with a shimmer edge, his portrait, header Gesh, your servant, and the line Master, your packs are empty. Start at the Market: click its seal below. His introduction sits above that line when it has not been seen. Continue and Skip the hints are text rows. The Market seal is marked. Away from Kharûn the same slip is the sealed letter, headed A letter from Gesh. The slips do not depend on the intro-seen flag. Show hints again starts off. Skip the hints ends them.\n\n"
        + "15_market_ridgewatch.png is the long dock name. Sarn's Rest is a landmark. House and Stables are off the bar in this capture. The Tavern is on at Ridgewatch, with Rest and Socialize side by side, then the waits, and without the Kharûn board. Fill water and Fill food are on the Gates.\n\n"
        + "The caravan is House Kharûn. This run buys the first goods Kharûn will sell until four units are aboard, and it records the buy and sale figures the market would show. The clock stays at the new-game hour until the camp shot on the Draven road. A new game cargo cap is 4 slots and 10 weight. This capture owns the duzhu, so the pictures show 8 slots and 20 weight, a full kit of 75 litres and 30 kilograms, and coin a few hundred above the start. Two rumours are active. 76_tavern_rumours.png lists them on the Kharûn board. Heard rumours are kept in the logbook, and the top bar does not list them. 81_gates_sand_swift_slip.png is the sand swift slip for Draven. 40_logbook.png includes one messenger report and one rumour heard. The top bar shows water and rations beside the coin. On the road those supply lines use days.\n\n"
        + "36_supplies_hud.png is the market with one water skin aboard, so the top bar reads 1/4. Water and rations sit side by side, and the pack count is the water hover. 37_skins_low.png is The Skins Run Low. 38_departure_short.png is You will run dry before Brineford. 39_rescue.png is Dry and the first highlands line. Each of those cards is one frame.\n\n"
        + "The market panel shows standing with House Kharûn and progress to the next rank, and beside it Patron: with the house, or Patron: none. That line stays off the top bar. Hovering the patron line explains a city seat, or a rival patron's cut on a village or a post. 42_standing_ranks.png is Rank 5 with 40 / 100 still to go inside the rank. 43_standing_rankup.png is the short toast, Your standing with House Kharûn has risen to rank 1. A rank-up fires that toast. It is not the wood pause panel.\n\n"
        + "45_tavern_locked.png shows Tamsa's Sarn Heirloom at 600 coin with Buy grey. Tamsa, Kharûn tavern keeper, is named under Sarn Heirlooms. 46_tavern_buy.png shows 600 coin with a live Buy. 47_tavern_owned.png shows that Sarn Heirloom owned, its caption, and Read the fragment. 77_tavern_leaf.png is that leaf open on a hide sheet, titled Fragment, torn at the fold, with the last line unfinished at At forty paces the. 48_westmark_gate.png is the Westmark road to Sarn's Rest, offered with or without the five fragments. Leaving is a 12 hour fade, with no travel scene. 49_sarns_rest.png is the arrival card after that fade, with all five held, so Embark is live and the ready line is on the card. There is no travel scene. 69_tavern_entry.png is the Kharûn tavern at midday with the entry card still up. The card shows the place line under Kharûn Tavern, then the two midday paragraphs. 70_sarns_rest_locked.png is the arrival card after the fade with two fragments, Embark greyed, and the locked line. There is no travel scene. 50_end_screen.png is the Embarked ledger. 71_tavern_zamath.png, 72_tavern_thalor.png, 73_tavern_veythar.png, and 74_tavern_ghorath.png are the tavern at those cities, with the entry card already closed, the hire list off, and that city's Sarn Heirloom on a small board. Each uses that city's location picture. Khârûn, the villages, the posts, and Sarn's Rest keep the generic settlement picture, so 20_plaza_inn.png stays the Kharûn tavern on that picture.\n\n"
        + "Kharûn's Tavern hires a haggler and a guard. 51_tavern_agents.png lists them unhired at rank 1, with Hire live. 52_tavern_agents_hired.png shows the haggler's dawn wage, Dismiss, and Park, and the guard still on Hire. 67_tavern_park.png shows the haggler parked here, with Recall, and the guard's Park grey.\n\n"
        + "The run autosaves one slot on arrival in a town, at dawn, on the road, right after an action-point spend, and on quit. The title shows CONTINUE above NEW GAME only when a valid save exists. NEW GAME over a save asks first. The Embarked ending clears the save.\n\n"
        + "Weather is drawn statically. On a travel-scene road the side-scroller takes the band, and a sandstorm grades that view ochre while heat or wind pale it. On the gates map, a sea opening, or the final run, a sandstorm grades the painted map ochre and adds a dust haze darker at the edges, and heat or wind pale the map. The change fades in about 0.8 s. Each weather mass shows as a soft haze patch at its real place and size, under the roads and tokens, and the fog hides patches past the vision circle. Nothing on the map animates.\n\n"
        + "The travel map and the Gates map use static caravan tokens drawn as two layers, the bare mount underneath and the rider on top. The player token follows the owned mount variant and survives Continue. Each rival has a fixed mount variant and rider look. Hovering a token names its master and house. Tokens sit above weather mass patches and the sight circle, and remain readable under the view-space haze. 57_travel_duzhu.png, 58_travel_pincer.png, and 59_travel_npcs.png show the other mounts and the rival looks.\n\n"
        + "62_travel_road.png is the Kharûn to Kaleth road in play. The side-scroller sits between the taller top bar and the 180 px travel panel, with the middle stretch, Dune Sea, in view between the Dry Scrub ends. The bar is 40 percent taller than in town, and that extra height is sky cropped from the top. The weather badge on the lower band of the bar reads Day or Night and the weather. Cargo on the panel is a strip of goods icons with a condition bar under each, or the words Packs empty. Camp is live. Steady and Fast are live. There is no Careful plate. The owned duzhu walks behind the near strip and in front of the mid layer, at full opacity, 1.1 times the thrask height. The top bar shows two of four action pips. The painted map and the pace bar stay hidden on that road.\n\n"
        + "63_travel_dawn.png, 64_travel_midday.png, 65_travel_dusk.png, and 66_travel_night.png are that same road with the owned duzhu walking behind the near strip and in front of the mid layer, at 1.1 times the thrask height, and the clock pinned near 5.5, 13.5, 17.5, and 21. The weather badge reads Night at 5.5 and at 21, and Day at 13.5 and 17.5. The painted sky, the haze strip, and the ground tint follow the hour. At 21 the day-part is Night. Camp, Steady, and Fast stay on the panel. Forage stays hidden. The top bar shows two of four action pips.\n\n"
        + "80_travel_rival_pass.png is that same road with a slip for Sela, House Kharûn, naming Shimmersteel Jars and Lurkthorn Flesh, and Sela's sturdy duzhu with rider D held mid-slide in the opposite lane.\n\n"
        + "Lore Book sits on the top bar beside Logbook and opens the palestone face with one plain dark edge on all four sides. Goods and Places are the tabs on the left. A good's entry unlocks the first time that good is bought. A locked good reads Not yet bought in full ink, with a locked tint. The selected row is an amber highlight with an umber bar. An open good shows its name, the place that makes it when there is one, a framed picture filled by the artwork, the entry, and the trade facts in one tight block with dark labels. A city tag uses that house's dark colour. A village or a post stays in dark neutral ink. A place always lists its name. The entry shows Tier N of 3 once the tavern has been visited enough times, and a locked tier adds Visit the tavern here again to learn more. 78_lore_book_goods.png is the goods tab with Living Lumber open. 79_lore_book_places.png is Kharûn at Tier 2 of 3. 85_lore_notice.png is the New Lore Added notice for Living Lumber, a palestone card with one plain dark edge and an amber accent. A click opens that entry. It closes after a few seconds. Starting goods and a continued save do not raise it.\n\n"
        + "Market, Tavern, Gates, Stables, and the Kharûn House share a fixed bottom speaker band: a square bone frame, the name in gold caps, the role in cream, and one talk line of at most two lines, at 36 points, and the line is not cut short. It replaces the floating speaker panel. 82_speaker_intro.png is Sadek's intro at the Kharûn Market. 83_speaker_repeat.png is a later line from Lothe at the Zamath tavern. 84_speaker_tavern_keeper.png is the Thalor tavern, and the name line is Tavern keeper with no role. The band hides on the road and while the logbook, the Lore Book, or Options is open. A card or a slip may cover it.\n";

    static bool updateHooked;
    static bool modeHooked;
    static int step;
    static Phase phase;
    static double stepStart;
    static int anchorFrame;
    static string pendingFile;
    static long pendingLength;
    static int pendingStable;

    [InitializeOnLoadMethod]
    static void Boot()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key == "enter" || key == "walk" || key == "exit" || key == "done")
            Hook();
    }

    [MenuItem("Caravans/Capture UI Screenshots")]
    static void Capture()
    {
        ClearStoreKeys();
        SessionState.SetBool(SkipPrepareKey, false);
        BeginCaptureRun("");
    }

    public static void CaptureSarnFragments()
    {
        ClearStoreKeys();
        SessionState.SetBool(SkipPrepareKey, true);
        BeginCaptureRun("45_tavern_locked.png,47_tavern_owned.png,71_tavern_zamath.png");
    }

    public static void CaptureHouseStill()
    {
        ClearStoreKeys();
        SessionState.SetBool(SkipPrepareKey, true);
        BeginCaptureRun("44_house.png");
    }

    public static void CaptureTitleGold()
    {
        ClearStoreKeys();
        SessionState.SetBool(SkipPrepareKey, true);
        BeginCaptureRun("01_title.png,02_title_options.png");
    }

    public static void CaptureMapLabels()
    {
        ClearStoreKeys();
        SessionState.SetBool(SkipPrepareKey, true);
        BeginCaptureRun("21_plaza_gates.png,30_travel_map.png,56_gates_storm_road.png");
    }

    [MenuItem("Caravans/Store/Capture Store Screenshots")]
    public static void CaptureStore()
    {
        CaptureStoreSubset("");
    }

    // only is a comma-separated list of still filenames. Empty captures the whole store set.
    public static void CaptureStoreSubset(string only)
    {
        SessionState.SetString(ListKey, "store");
        SessionState.SetString(FolderKey, "Screenshots/Store_Dec22");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/Store_Dec22"));
        BeginCaptureRun(only ?? "");
    }

    [MenuItem("Caravans/Capture Juice Screenshots")]
    public static void CaptureJuice()
    {
        SessionState.SetString(ListKey, "juice");
        SessionState.SetString(FolderKey, "Screenshots/Juice_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/Juice_Dec23"));
        BeginCaptureRun("");
    }

    [MenuItem("Caravans/Capture Travel Screenshots")]
    public static void CaptureTravel()
    {
        CaptureTravelSubset("");
    }

    public static void CaptureTravelSubset(string only)
    {
        SessionState.SetString(ListKey, "travel");
        SessionState.SetString(FolderKey, "Screenshots/Travel_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/Travel_Dec23"));
        BeginCaptureRun(only ?? "");
    }

    [MenuItem("Caravans/Capture Agent Escort Screenshots")]
    public static void CaptureAgentEscorts()
    {
        CaptureAgentEscortSubset("");
    }

    public static void CaptureAgentEscortSubset(string only)
    {
        SessionState.SetString(ListKey, "agentescorts");
        SessionState.SetString(FolderKey, "Screenshots/AgentEscorts_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/AgentEscorts_Dec23"));
        BeginCaptureRun(only ?? "");
    }

    public static void CaptureWeatherSubset(string only)
    {
        SessionState.SetString(ListKey, "weather");
        SessionState.SetString(FolderKey, "Screenshots/WeatherStart_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/WeatherStart_Dec23"));
        BeginCaptureRun(only ?? "");
    }

    public static void CaptureRoadPanelSubset(string only)
    {
        SessionState.SetString(ListKey, "roadpanel");
        SessionState.SetString(FolderKey, "Screenshots/RoadPanel_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/RoadPanel_Dec23"));
        BeginCaptureRun(only ?? "");
    }

    public static void CaptureEventAP()
    {
        CaptureEventAPSubset("");
    }

    public static void CaptureEventAPSubset(string only)
    {
        SessionState.SetString(ListKey, "eventap");
        SessionState.SetString(FolderKey, "Screenshots/EventAP_Dec23");
        SessionState.SetBool(SkipPrepareKey, true);
        Directory.CreateDirectory(Path.Combine(ProjectRoot(), "Screenshots/EventAP_Dec23"));
        BeginCaptureRun(only ?? "");
    }

    static void ClearStoreKeys()
    {
        SessionState.SetString(ListKey, "");
        SessionState.SetString(FolderKey, "");
    }

    static bool StoreList
    {
        get { return SessionState.GetString(ListKey, "") == "store"; }
    }

    static bool JuiceList
    {
        get { return SessionState.GetString(ListKey, "") == "juice"; }
    }

    static bool TravelList
    {
        get { return SessionState.GetString(ListKey, "") == "travel"; }
    }

    static bool EventApList
    {
        get { return SessionState.GetString(ListKey, "") == "eventap"; }
    }

    static bool AgentEscortList
    {
        get { return SessionState.GetString(ListKey, "") == "agentescorts"; }
    }

    static bool WeatherList
    {
        get { return SessionState.GetString(ListKey, "") == "weather"; }
    }

    static bool RoadPanelList
    {
        get { return SessionState.GetString(ListKey, "") == "roadpanel"; }
    }

    static Shot[] ActiveShots()
    {
        if (RoadPanelList)
            return RoadPanelShots;
        if (WeatherList)
            return WeatherShots;
        if (AgentEscortList)
            return AgentEscortShots;
        if (EventApList)
            return EventApShots;
        if (TravelList)
            return TravelShots;
        if (JuiceList)
            return JuiceShots;
        return StoreList ? StoreShots : Shots;
    }

    static void BeginCaptureRun(string only)
    {
        Hook();
        string key = SessionState.GetString(RunKey, "");
        if (key == "enter" || key == "walk" || key == "exit")
        {
            UnityEngine.Debug.LogError("UI screenshot capture is already running.");
            return;
        }

        SessionState.SetString(OnlyKey, only ?? "");
        if (EditorApplication.isPlaying)
        {
            SessionState.SetString(RunKey, "exit");
            EditorApplication.isPlaying = false;
            return;
        }

        Begin();
    }

    static void Begin()
    {
        try
        {
            if (!SessionState.GetBool(SkipPrepareKey, false))
                PrepareFolder();
            BeginSaveSandbox();
            step = 0;
            phase = Phase.Wait;
            SessionState.SetString(RunKey, "enter");
            SessionState.SetBool(PrevOk, false);
            ForceGameView();
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
            if (scene == null)
            {
                Abort("TitleScreen scene is missing.");
                return;
            }

            EditorSceneManager.playModeStartScene = scene;
            Environment.SetEnvironmentVariable(SteamOffVariable, "1");
            EditorApplication.isPlaying = true;
        }
        catch (Exception error)
        {
            Abort(error.Message);
        }
    }

    static void Hook()
    {
        if (!updateHooked)
        {
            EditorApplication.update += Tick;
            updateHooked = true;
        }

        if (!modeHooked)
        {
            EditorApplication.playModeStateChanged += OnMode;
            modeHooked = true;
        }
    }

    static void Unhook()
    {
        if (updateHooked)
        {
            EditorApplication.update -= Tick;
            updateHooked = false;
        }

        if (modeHooked)
        {
            EditorApplication.playModeStateChanged -= OnMode;
            modeHooked = false;
        }
    }

    static void OnMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            if (SessionState.GetString(RunKey, "") != "enter")
                return;
            string folder = SessionState.GetString(SandboxKey, "");
            if (!string.IsNullOrEmpty(folder))
            {
                SaveSlot.DirectoryOverride = folder;
                SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
            }
            SessionState.SetString(RunKey, "walk");
            step = 0;
            phase = Phase.Wait;
            stepStart = EditorApplication.timeSinceStartup;
            if (!SessionState.GetBool(BackgroundOk, false))
            {
                SessionState.SetBool(BackgroundKey, Application.runInBackground);
                SessionState.SetBool(BackgroundOk, true);
            }

            Application.runInBackground = true;
            try
            {
                ForceGameView();
            }
            catch (Exception error)
            {
                Abort(error.Message);
            }

            return;
        }

        if (change != PlayModeStateChange.EnteredEditMode)
            return;

        // Capture sets this and leaves Play mode. Domain reload may be off.
        HoverTooltip.SuppressPointer = false;

        string key = SessionState.GetString(RunKey, "");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        if (key == "exit")
        {
            EndSaveSandbox();
            Begin();
            return;
        }

        EndSaveSandbox();
        ReleaseSteamOff();

        if (SessionState.GetBool(PrevOk, false))
            RestoreSize();
        SessionState.SetString(RunKey, "");
        Unhook();
    }

    static void Tick()
    {
        string key = SessionState.GetString(RunKey, "");
        if (key != "walk")
            return;
        if (EditorApplication.isCompiling || !EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
                Abort("Play mode ended before the capture finished.");
            return;
        }

        EditorApplication.isPaused = false;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            Advance();
        }
        catch (Exception error)
        {
            Abort(error.Message);
        }
    }

    static void Advance()
    {
        if (step >= ActiveShots().Length)
        {
            Finish();
            return;
        }

        Shot shot = ActiveShots()[step];
        if (!Listed(shot))
        {
            Next();
            return;
        }

        if (phase == Phase.Wait)
        {
            if (TimedOut(shot))
                return;
            if (!Ready(shot.Need))
                return;
            phase = Phase.Apply;
        }

        if (phase == Phase.Apply)
        {
            if (!DoApply(shot))
            {
                if (WaitsForRoad(shot))
                {
                    TimedOut(shot);
                    return;
                }

                Abort("Could not apply " + shot.Apply + " in " + SceneManager.GetActiveScene().name + ".");
                return;
            }

            phase = Phase.Settle;
            anchorFrame = -1;
            stepStart = EditorApplication.timeSinceStartup;
        }

        if (phase == Phase.Settle)
        {
            if (TimedOut(shot))
                return;
            if (!Ready(shot.Until))
            {
                anchorFrame = -1;
                return;
            }

            if (anchorFrame < 0)
                anchorFrame = Time.frameCount;
            if (Time.frameCount < anchorFrame + 3)
                return;
            if (string.IsNullOrEmpty(shot.File))
            {
                Next();
                return;
            }

            phase = Phase.Refresh;
        }

        if (phase == Phase.Refresh)
        {
            if (!DoApply(shot))
            {
                Abort("Could not refresh " + shot.Apply + ".");
                return;
            }

            phase = Phase.AfterRefresh;
            anchorFrame = Time.frameCount;
        }

        if (phase == Phase.AfterRefresh)
        {
            if (Time.frameCount < anchorFrame + 2)
                return;
            phase = Phase.Capture;
        }

        if (phase == Phase.Capture)
        {
            BeginCapture(shot.File);
            phase = Phase.WaitFile;
            anchorFrame = Time.frameCount;
            pendingLength = -1;
            pendingStable = 0;
        }

        if (phase == Phase.WaitFile)
        {
            if (Time.frameCount > anchorFrame + 240)
            {
                Abort("Screenshot was not written: " + pendingFile + ".");
                return;
            }

            if (!FileSettled(pendingFile))
                return;
            int w;
            int h;
            if (!ReadPngSize(pendingFile, out w, out h) || w != Width || h != Height)
            {
                Abort("Picture " + shot.File + " is " + w + "x" + h
                    + " with the game view at " + Screen.width + "x" + Screen.height
                    + ". Expected " + Width + "x" + Height + ".");
                return;
            }

            Next();
        }
    }

    static void Next()
    {
        step++;
        phase = Phase.Wait;
        stepStart = EditorApplication.timeSinceStartup;
        anchorFrame = -1;
        if (step >= ActiveShots().Length)
            Finish();
    }

    static bool WaitsForRoad(Shot shot)
    {
        return shot.Apply == "travel-road" || shot.Apply == "camp" || shot.Apply == "resume"
            || shot.Apply == "travel-dawn" || shot.Apply == "travel-midday"
            || shot.Apply == "travel-dusk" || shot.Apply == "travel-night"
            || shot.Apply == "travel-rival"
            || shot.Apply == "travel-draven"
            || shot.Apply == "travel-flag"
            || shot.Apply == "travel-pace"
            || shot.Apply == "agent-escorts-one"
            || shot.Apply == "agent-escorts-two"
            || shot.Apply == "weather-storm-a"
            || shot.Apply == "weather-storm-b"
            || shot.Apply == "road-panel-full"
            || shot.Apply == "road-panel-storm"
            || shot.Apply == "road-panel-empty"
            || shot.Apply == "event-card"
            || shot.Apply == "event-ap-paid"
            || shot.Apply == "event-ap-none"
            || shot.Apply == "event-ap-guard"
            || shot.Apply == "store-road-day" || shot.Apply == "store-road-night"
            || shot.Apply == "store-event" || shot.Apply == "store-rival"
            || shot.Apply == "store-road-day-riders" || shot.Apply == "store-rival-pass";
    }

    static bool TimedOut(Shot shot)
    {
        double budget = WaitsForRoad(shot) ? 90d : StepSeconds;
        if (EditorApplication.timeSinceStartup - stepStart < budget)
            return false;
        Abort("Timed out on " + shot.Apply + " in " + SceneManager.GetActiveScene().name + ".");
        return true;
    }

    static void Finish()
    {
        Shot[] shots = ActiveShots();
        int count = 0;
        for (int i = 0; i < shots.Length; i++)
        {
            if (!string.IsNullOrEmpty(shots[i].File) && Listed(shots[i]))
                count++;
        }

        if (!StoreList && !JuiceList && !TravelList && !EventApList && !AgentEscortList && !WeatherList && !RoadPanelList)
            WriteIndex();
        string folder = RoadPanelList ? "Screenshots/RoadPanel_Dec23/." : WeatherList ? "Screenshots/WeatherStart_Dec23/." : AgentEscortList ? "Screenshots/AgentEscorts_Dec23/." : EventApList ? "Screenshots/EventAP_Dec23/." : TravelList ? "Screenshots/Travel_Dec23/." : JuiceList ? "Screenshots/Juice_Dec23/." : StoreList ? "Screenshots/Store_Dec22/." : "Screenshots/.";
        UnityEngine.Debug.Log("Captured " + count + " screenshots to " + folder);
        SessionState.SetString(OnlyKey, "");
        SessionState.SetBool(SkipPrepareKey, false);
        ClearStoreKeys();
        SessionState.SetString(RunKey, "done");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        RestoreBackground();
        RestoreSize();
        if (EditorApplication.isPlaying)
            EditorApplication.isPlaying = false;
    }

    static void Abort(string reason)
    {
        UnityEngine.Debug.LogError("UI screenshot capture failed. " + reason);
        SessionState.SetString(OnlyKey, "");
        SessionState.SetBool(SkipPrepareKey, false);
        ClearStoreKeys();
        SessionState.SetString(RunKey, "");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath);
        RestoreBackground();
        RestoreSize();
        if (EditorApplication.isPlaying)
            EditorApplication.isPlaying = false;
        else
        {
            EndSaveSandbox();
            ReleaseSteamOff();
        }
    }

    static void ReleaseSteamOff()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        Environment.SetEnvironmentVariable(SteamOffVariable, null);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void RestoreSaveSandbox()
    {
        string phase = SessionState.GetString(RunKey, "");
        if (phase != "enter" && phase != "walk" && phase != "exit")
            return;
        string folder = SessionState.GetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder))
            return;
        SaveSlot.DirectoryOverride = folder;
        SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
    }

    static void BeginSaveSandbox()
    {
        string folder = Path.Combine(Application.temporaryCachePath, "caravans-ui-shots");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        SessionState.SetString(SandboxKey, folder);
        SaveSlot.DirectoryOverride = folder;
        SaveSlot.FileNameOverride = SaveSlot.CaptureFileName;
    }

    static void EndSaveSandbox()
    {
        string folder = SessionState.GetString(SandboxKey, "");
        SaveSlot.DirectoryOverride = null;
        SaveSlot.FileNameOverride = null;
        SessionState.SetString(SandboxKey, "");
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            return;
        try
        {
            Directory.Delete(folder, true);
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogWarning("UI screenshot save folder was not removed. " + error.Message);
        }
    }

    static bool DoApply(Shot shot)
    {
        switch (shot.Apply)
        {
            case "title":
                return TitleShot(false, false);
            case "title-options":
                return TitleShot(false, false) && TitleOptions(true);
            case "title-continue":
                return TitleShot(true, false);
            case "title-new-confirm":
                return TitleShot(true, true);
            case "show-play":
                if (!TitleShot(false, false))
                    return false;
                Gate.ConfirmRun();
                return true;
            default:
                PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
                return play != null && play.Shot(shot.Apply);
        }
    }

    static bool TitleShot(bool hasSave, bool confirm)
    {
        TitleScreen title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
        if (title == null || !title.ShotReady)
            return false;
        title.ShotOptions(false);
        title.ShotSaveState(hasSave);
        title.ShotConfirm(confirm);
        return true;
    }

    static bool TitleOptions(bool open)
    {
        TitleScreen title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
        if (title == null || !title.ShotReady)
            return false;
        title.ShotOptions(open);
        return true;
    }

    static bool Ready(Kind kind)
    {
        if (!FadeIdle())
            return false;
        string scene = SceneManager.GetActiveScene().name;
        switch (kind)
        {
            case Kind.Title:
                TitleScreen title = UnityEngine.Object.FindAnyObjectByType<TitleScreen>();
                return title != null && title.ShotReady && scene == Gate.TitleScene;
            case Kind.Play:
                return scene == Gate.PlayScene && UnityEngine.Object.FindAnyObjectByType<PlayPresenter>() != null;
            case Kind.PlayMap:
                PlayPresenter play = UnityEngine.Object.FindAnyObjectByType<PlayPresenter>();
                return scene == Gate.PlayScene && play != null && play.ShotMapReady;
            default:
                return false;
        }
    }

    static bool FadeIdle()
    {
        // A spare director left by a domain reload has no fade. Any live one is enough.
        StormDirector[] storms = UnityEngine.Object.FindObjectsByType<StormDirector>(FindObjectsInactive.Exclude);
        if (storms == null || storms.Length == 0)
            return false;
        for (int i = 0; i < storms.Length; i++)
        {
            if (storms[i] != null && storms[i].ShotFadeIdle)
                return true;
        }

        return false;
    }

    static void BeginCapture(string file)
    {
        string path = PicturePath(file);
        if (File.Exists(path))
            File.Delete(path);
        pendingFile = path;
        ScreenCapture.CaptureScreenshot(path, 1);
    }

    static bool FileSettled(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;
        long length;
        try
        {
            length = new FileInfo(path).Length;
        }
        catch (IOException)
        {
            return false;
        }

        if (length < 24)
            return false;
        if (length == pendingLength)
            pendingStable++;
        else
        {
            pendingLength = length;
            pendingStable = 0;
        }

        return pendingStable >= 2;
    }

    static bool ReadPngSize(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        byte[] header = new byte[24];
        using (FileStream stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            if (stream.Read(header, 0, header.Length) < header.Length)
                return false;
        }

        if (header[0] != 137 || header[1] != 80 || header[2] != 78 || header[3] != 71)
            return false;
        width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
        return true;
    }

    static void PrepareFolder()
    {
        string dir = Folder();
        Directory.CreateDirectory(dir);
        if (!string.IsNullOrEmpty(SessionState.GetString(OnlyKey, "")))
            return;
        string[] pngs = Directory.GetFiles(dir, "*.png");
        for (int i = 0; i < pngs.Length; i++)
            File.Delete(pngs[i]);
        string index = Path.Combine(dir, "index.md");
        if (File.Exists(index))
            File.Delete(index);
    }

    static bool Listed(Shot shot)
    {
        string only = SessionState.GetString(OnlyKey, "");
        if (string.IsNullOrEmpty(only))
            return true;
        if (string.IsNullOrEmpty(shot.File))
            return true;
        return only.IndexOf(shot.File, StringComparison.Ordinal) >= 0;
    }

    static void WriteIndex()
    {
        var text = new StringBuilder();
        text.Append("# UI screenshots\n\nCaptured ");
        text.Append(DateTime.Now.ToString("yyyy-MM-dd"));
        text.Append(" at commit ");
        text.Append(CommitLine());
        text.Append(".\n\n| File | Scene | State |\n| --- | --- | --- |\n");
        Shot[] shots = ActiveShots();
        for (int i = 0; i < shots.Length; i++)
        {
            Shot shot = shots[i];
            if (string.IsNullOrEmpty(shot.File))
                continue;
            text.Append("| ");
            text.Append(shot.File);
            text.Append(" | ");
            text.Append(shot.Scene);
            text.Append(" | ");
            text.Append(shot.State);
            text.Append(" |\n");
        }

        text.Append("\n");
        text.Append(Notes);
        File.WriteAllText(Path.Combine(Folder(), "index.md"), text.ToString());
    }

    static string CommitLine()
    {
        string root = ProjectRoot();
        string hash = Git(root, "rev-parse --short HEAD");
        if (string.IsNullOrEmpty(hash))
            return "unknown";
        string dirty = Git(root, "status --porcelain");
        if (!string.IsNullOrEmpty(dirty))
            return hash + " (working tree)";
        return hash;
    }

    static string Git(string root, string args)
    {
        try
        {
            var start = new ProcessStartInfo();
            start.FileName = "git";
            start.Arguments = "-C \"" + root + "\" " + args;
            start.UseShellExecute = false;
            start.RedirectStandardOutput = true;
            start.CreateNoWindow = true;
            using (Process process = Process.Start(start))
            {
                if (process == null)
                    return "";
                string output = process.StandardOutput.ReadToEnd();
                if (!process.WaitForExit(5000))
                    return "";
                if (process.ExitCode != 0)
                    return "";
                return output.Trim();
            }
        }
        catch (Exception)
        {
            return "";
        }
    }

    static string Folder()
    {
        string rel = SessionState.GetString(FolderKey, "");
        if (string.IsNullOrEmpty(rel))
            rel = "Screenshots";
        return Path.Combine(ProjectRoot(), rel);
    }

    static string PicturePath(string file)
    {
        return Path.Combine(Folder(), file);
    }

    static string ProjectRoot()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    }

    static Shot ShotOf(string apply, string file, string scene, string state, Kind need, Kind until)
    {
        Shot shot;
        shot.Apply = apply;
        shot.File = file;
        shot.Scene = scene;
        shot.State = state;
        shot.Need = need;
        shot.Until = until;
        return shot;
    }

    static void ForceGameView()
    {
        EditorWindow view = GameView();
        int current = SelectedSize(view);
        int target = FindOrAddSize(view);
        if (!SessionState.GetBool(PrevOk, false))
        {
            SessionState.SetInt(PrevKey, current);
            SessionState.SetBool(PrevOk, true);
        }

        SelectSize(view, target);
        view.Repaint();
    }

    static void RestoreSize()
    {
        if (!SessionState.GetBool(PrevOk, false))
            return;
        try
        {
            SelectSize(GameView(), SessionState.GetInt(PrevKey, 0));
        }
        catch (Exception)
        {
        }

        SessionState.SetBool(PrevOk, false);
    }

    static void RestoreBackground()
    {
        if (!SessionState.GetBool(BackgroundOk, false))
            return;
        Application.runInBackground = SessionState.GetBool(BackgroundKey, false);
        SessionState.SetBool(BackgroundOk, false);
    }

    static EditorWindow GameView()
    {
        Type type = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        if (type == null)
            throw new InvalidOperationException("Game view type is missing.");
        return EditorWindow.GetWindow(type);
    }

    static int SelectedSize(EditorWindow view)
    {
        PropertyInfo property = FindProperty(view.GetType(), "selectedSizeIndex");
        if (property == null)
            throw new InvalidOperationException("Game view selectedSizeIndex is missing.");
        return (int)property.GetValue(view, null);
    }

    static void SelectSize(EditorWindow view, int index)
    {
        PropertyInfo property = FindProperty(view.GetType(), "selectedSizeIndex");
        if (property != null && property.CanWrite)
            property.SetValue(view, index, null);
        MethodInfo callback = view.GetType().GetMethod(
            "SizeSelectionCallback",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (callback != null)
            callback.Invoke(view, new object[] { index, null });
    }

    static int FindOrAddSize(EditorWindow view)
    {
        object sizes = SizesInstance();
        object group = CurrentGroup(sizes, view);
        MethodInfo getSize = group.GetType().GetMethod("GetGameViewSize");
        MethodInfo totalMethod = group.GetType().GetMethod("GetTotalCount");
        if (getSize == null || totalMethod == null)
            throw new InvalidOperationException("Game view size group is missing its lookup.");
        int total = (int)totalMethod.Invoke(group, null);
        for (int i = 0; i < total; i++)
        {
            object size = getSize.Invoke(group, new object[] { i });
            int w;
            int h;
            string kind;
            ReadSize(size, out w, out h, out kind);
            if (kind == "FixedResolution" && w == Width && h == Height)
                return i;
        }

        Type sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
        Type enumType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
        if (sizeType == null || enumType == null)
            throw new InvalidOperationException("Game view size type is missing.");
        object fixedResolution = Enum.Parse(enumType, "FixedResolution");
        ConstructorInfo ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
        if (ctor == null)
            throw new InvalidOperationException("Game view size constructor is missing.");
        object custom = ctor.Invoke(new object[] { fixedResolution, Width, Height, "1920x1080" });
        MethodInfo add = group.GetType().GetMethod("AddCustomSize");
        if (add == null)
            throw new InvalidOperationException("Game view AddCustomSize is missing.");
        add.Invoke(group, new object[] { custom });
        return (int)totalMethod.Invoke(group, null) - 1;
    }

    static void ReadSize(object size, out int width, out int height, out string kind)
    {
        Type type = size.GetType();
        width = (int)type.GetProperty("width").GetValue(size, null);
        height = (int)type.GetProperty("height").GetValue(size, null);
        kind = type.GetProperty("sizeType").GetValue(size, null).ToString();
    }

    static object SizesInstance()
    {
        Type sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        if (sizesType == null)
            throw new InvalidOperationException("GameViewSizes is missing.");
        Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        PropertyInfo instance = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (instance == null)
            throw new InvalidOperationException("GameViewSizes instance is missing.");
        return instance.GetValue(null, null);
    }

    static object CurrentGroup(object sizes, EditorWindow view)
    {
        object groupType = null;
        PropertyInfo current = FindProperty(view.GetType(), "currentSizeGroupType");
        if (current != null)
        {
            MethodInfo getter = current.GetGetMethod(true);
            groupType = getter.IsStatic ? current.GetValue(null, null) : current.GetValue(view, null);
        }

        if (groupType == null)
        {
            PropertyInfo onSizes = sizes.GetType().GetProperty(
                "currentGroupType",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (onSizes != null)
                groupType = onSizes.GetValue(sizes, null);
        }

        if (groupType == null)
            throw new InvalidOperationException("Game view size group is missing.");
        MethodInfo getGroup = sizes.GetType().GetMethod("GetGroup");
        if (getGroup == null)
            throw new InvalidOperationException("GameViewSizes.GetGroup is missing.");
        return getGroup.Invoke(sizes, new object[] { groupType });
    }

    static PropertyInfo FindProperty(Type type, string name)
    {
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        while (type != null)
        {
            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null)
                return property;
            type = type.BaseType;
        }

        return null;
    }
}
