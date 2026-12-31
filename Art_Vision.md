# Artistic vision

This is the visual reference for pictures. It is refined when an asset is accepted. It does not describe how the game runs, and it does not add features.

After a picture is generated, do not present it yet. Perform a silent structural check for physical continuity and topology.

- Connectivity: every strap, rope, cable, harness, or handle must attach to something. No floating rings, loose ends, or disconnected hardware.
- Continuity: rolls, coils, tubes, belts, and ropes must be single continuous forms, a true spiral or a true length. Not stacked concentric rings, separate segments, or broken loops.
- Contact and support: objects must rest on or attach to a surface. No unexplained floating parts.
- Completeness: the intended object is whole and coherent. No missing section where continuity is expected.
- Geometry: no impossible intersections, melted edges where parts should meet cleanly, or obvious perspective breaks on the main object.

If any of these fail, describe the exact problem in one sentence, regenerate with a corrected prompt that forces the fix, and only then present the result. A roll that has broken into separate rings is corrected with a prompt such as "continuous single spiral of leather, ends properly tucked, no separate rings." If the picture passes, present it normally. A picture that fails this check is not an accepted look.

A goods picture is a full-size painting with no background. The delivered file is a transparent PNG. The object is painted on a flat chroma-key green field only so that green can be removed. The whole object sits inside the frame with a clear margin on every side, so the cell grid contains it. Unity scales the picture into the cell. Do not deliver a small sprite.

## UI paper

The paper target is the mockup `Npz0d.jpg` in the project root. It is a reference for a document sheet. It is not a screen to copy, and the words on it are not game text.

A document is aged cream parchment: visible fiber, foxing, faint cracks, and a torn deckled edge. There is no ink corner and no medallion. The fill is the paper itself. Text is never painted on the sheet. The picture is `Assets/Resources/Ui/parchment-plain.png`. It is for documents. The logbook uses the warm palestone slate `Assets/Resources/Ui/Locked/ui_palestone_slate.png`: a cream face, a little lighter than the earlier sheet, and a warm stone rim with no teal, filling the screen below the top bar. The lore book draws only that centre face and keeps its own plain dark edge, filling the same screen below the top bar. The older scrollwork sheet `Assets/Resources/Ui/parchment.png` stays on disk and is not shown.

The world is the background. In town the ground is the repeating grain `Assets/Resources/Ui/ui_town_grain.png`, tiled edge to edge. Khârûn, the villages, the posts, and Sarn's Rest keep the blurred picture `Assets/Art/Approved/bg_settlement_generic.png` on disk. The sharp file beside it stays out of the game. On the road the painted map is the view. The accepted play sheet is `Assets/Art/Approved/ui_hide_panel.png`: dark tanned Giant Duzhu hide. Play draws that hide with a shimmer edge, `Assets/Resources/Ui/Locked/ui_shimmer_edge_line.png`. A rectangle carries one decorative border. The market body is the plain interior of that hide, `Assets/Resources/Ui/ui_hide_fill.png`, so the hide reaches the rect and the shimmer edge is its only border. The gates list, the tavern panels, the cards, the sort menu, and the market rank toast use that same plain fill, so those panels show no bone corners or sinew. `ui_hide_panel.png` stays the approved hide and is not drawn on those panels. The top bar and the travel panel share `Assets/Art/Approved/ui_hide_bar.png`, 900×187, drawn tiled so the bone caps and studded trim never stretch. The leather behind that frame is `Assets/Resources/Ui/ui_hide_fill.png`, tiled at one grain across the whole bar behind the bone border, so the top bar and the bottom panel read as one even surface and the border stays on top on every edge and corner. The top bar is about 106 reference pixels tall in town and on the road. The travel panel uses the same frame, with trim the same thickness as the road bar. Town locations use that same top bar and that same bottom panel. The keeper portrait keeps its bone frame in the bottom panel and uses most of that panel's inner height, with the name, title, and line beside it. Town seals sit in a 2 by 2 grid on the right of that panel, each about 64 points, with the word beside the seal. The grain shows behind the location panels. Text on the hide is cream, about `#EADCC0`. At 1080p the minimum is 22, body and menu lines are 27, dock labels and Buy and Sell are 26, the market detail name is 28, its price line and a logbook row are 24, the HUD values are 30, and headers are 38. A header or a selected line is shimmer, `#E0E4F0`. Day hours are `#C5BED6`. Steel `#686778` is for lines only. Text on the painted sand keeps a dark shadow. The title menu, the title Options sheet, the in-game pause menu, and the Embarked ledger use one living-lumber wood panel, `Assets/Resources/FrontDoor/ui_wood_panel.png`, with the carved edge tucked to about 40 reference pixels. The title panel is compact and sits under the tagline, with the desert around it. Those items are text only. `Assets/Resources/Ui/Locked/menu_tick_shimmer.png` marks a selected or checked row and that label brightens. `Assets/Resources/FrontDoor/ui_hover_strip.png` sits behind a hovered row. The older bone tick `ui_bone_tick.png` stays on disk and is not shown. The older even-grain hide `Assets/Resources/Ui/duzhu-hide-panel.png` and the shimmersteel rail `Assets/Resources/Ui/banner.png` stay on disk and are not shown.

Town action buttons use `Assets/Resources/Ui/Buttons/ui_button_scrubstone.png`, sliced with a 32 border on every side. Hover, press, and disabled use a colour tint on that one face. The word is Cutting Sands, fill `#6B290B`, with a `#2B0F04` outline, and it stays inside the carved border. The top bar, travel, and menus keep the shared plate, `Assets/Resources/Ui/Locked/ui_button_plate_normal.png` and its hover, pressed, selected, and disabled faces. The slice border is 28, 36, 28, 36, and the multiplier is 112 divided by the drawn height. Logbook and Options are 40 points tall. Pace and Camp are 164 by 60. Fast is 176 by 60. A dialog choice is 472 by 56. The word is Unity text on the plate. A chosen pace uses the selected face. The older plates in `Assets/Resources/Ui/Buttons/` stay on disk and are not shown. The town seals use the resin seals in `Assets/Resources/Ui/Locked/Seals/`, drawn at about 64 points. The seal and its word are the button, with no plate behind them. A hover brightens the seal, a press darkens it, and the open room keeps a shimmersteel select line under the seal. `ui_seal_recess.png` stays on disk and is not shown. The approved scrubcast resin seals in `Assets/Art/Approved/` and the blank seal `ui_seal_base.png` stay on disk and are not drawn on buttons. A goods slot uses `ui_goods_cell.png`, and a selected slot uses `ui_goods_cell_selected.png`. The wagon capacity frame is `ui_meter_frame.png`, sliced just inside the talons, and the fill is `ui_meter_fill.png`. The older resin seals, one drip and a bead, stay on disk and are not shown.

These older seals stay on disk and are not shown. The market seal is `Assets/Resources/Ui/resin-seal.png`. Hover is `Assets/Resources/Ui/resin-seal-hover.png`. Selected is `Assets/Resources/Ui/resin-seal-selected.png`. The market device is a thick upright, a level beam, and two pans joined to the beam.

The gate device is two thick uprights joined by a beam across the top, with one opening between the uprights. The picture is `Assets/Resources/Ui/resin-seal-gate.png`. Hover is `Assets/Resources/Ui/resin-seal-gate-hover.png`. The pressed line is `Assets/Resources/Ui/resin-seal-gate-selected.png`.

Play shows the plain hide fill as the in-world panel, the palestone slate as the logbook, the hide bar as the top bar and the travel panel, town grain behind the town UI, scrubstone on the town action buttons, and a shimmer edge on the other hide panels. The torn edge of the document sheet sits inside the slice border.

The accepted header is ash-ivory scraped Giant Duzhu hide, `Assets/Resources/Ui/hide-header.png`. It is not this sheet. The centre is blank. Each end is one short curl of the same sheet, the end tucked. It replaces the sand stand-in.

The accepted road frame is `Assets/Resources/Ui/bone-frame.png`. It is four Hulv bone beams, one continuous Zar'Kun sinew lashing at each corner, honeycomb at the cut ends. The center is empty. It stays on disk and is not shown. Play uses the shimmer edge on the hide. Text on those cards is Unity text.

A physical UI piece uses a material from this world. Bone is Hulv bone: porous ivory beams. Wood is living lumber: faceted grain, bark, moss, a grain-eye, dark sap. Metal hardware is shimmersteel, sand-bronze crystal with grit in the crevices, or frost iron, dark iron under a pale rime, when the piece is cold. Cord is Zar'Kun sinew. Do not paint bronze, generic timber, or polished ivory.

## Starter mount

The duzhu is the starter mount, an eight-legged reptile. The giant is the oversized animal the hide comes from. These prompts are the mount a rider uses.

The bare picture is `Assets/Resources/Mounts/Duzhu.jpg`. The hide is small scales of even size and even spacing across the body, legs, and tail, with a row of larger plates along the spine. Each bronze ring sits where leather straps meet, and those straps run into the girth. The near side shows four legs. The second leg of each pair is not separated in this picture.

### Bare

Stylized painterly 2D illustration, side view, soft even lighting, plain muted sand background, no scenery.
A single large eight-legged reptile, standing in three-quarter side view, large enough to carry a rider and cargo.
Proportions: body length roughly twice a human's height, low and broad, eight sturdy legs (four pairs) evenly spaced along the torso, short thick neck, heavy tail for balance.
Materials: matte scaled hide in muted sand and ochre tones, subtle bronze harness rings at the shoulders and mid-body.
Load points: simple harness only, no saddle, no rider, no cargo.
Clear silhouette, matte painted texture, no wagon, no scenery, no text.

### Travel

The same animal, with gear and baggage and a saddle, packed for several days of desert travel. No rider.

Add gear and baggage plus a saddle (no rider) appropriate for several days desert travel.

## Market goods

All 41 goods icons were replaced with final art on Nov 19, 2026. The PNG is the reference wherever an older per-good description disagrees with it.

A cord in a goods picture is Zar'Kun sinew: one continuous pale grey cord, suckers visible, the end tucked or joined to what it binds. A sack, pouch, or wrap is Clack Fiend molt-skin, pale and thin enough that the contents almost show. A crate, haft, or wooden body is living lumber, planed, with moss along the edges, as on the Shimmersteel Jars crate. A liquid vessel is low-grade shimmersteel: thick faceted crystal, a sand-bronze lip, grit in the crevices. The mouth is closed by a scrubcast resin plug pressed into it, and the drips stay joined to the lip. An off-list trade item may appear only as packaging. The water bladder is that package. Glass, cork, hemp, burlap, generic rope, generic timber, and bronze are not used.

### Giant Duzhu Hide

A bulky rolled hide from the giant, the oversized animal. The picture is `Assets/Resources/Goods/GiantDuzhuHide.png`. It is the file on the Giant Duzhu Hide cell. The leather is matte sand with ochre patches and a fine grain over the whole roll. The open end is one continuous sheet wound in a spiral, the inner end tucked at the center. No animal, no harness.

Scraped Giant Duzhu hide is a writing surface. The large plates are worn down to a faint grain, and the centre of the sheet is flat and blank. The accepted header is ash-ivory, not the matte sand of the cargo roll. Each end is one short curl of that same sheet, the end tucked. The picture is `Assets/Resources/Ui/hide-header.png`. The rolled cargo picture is the sand hide on the Giant Duzhu Hide cell.

`Assets/Resources/Ui/banner.png` is a pale honey faceted shimmersteel bar between two sand-bronze knobs. There is no living lumber and no moss. Play does not draw it. The place name is Unity text on the top bar. The title uses `Assets/Resources/FrontDoor/title_screen.png`, which has no baked lettering.

### Shimmersteel

Raw cargo is two stacked bars. The picture is `Assets/Resources/Goods/Shimmersteel.png`. It is the file on the Shimmersteel cell. Sand and grit sit in the crevices. Broken faces are translucent crystal with a hard metal edge, sand-bronze, dull where the grit covers them.

A plain vessel of the same metal is a thick pot, cut into facets, with one lip. That pot is the vessel in `Assets/Resources/Goods/ScrubcastResin.png`, on the Scrubcast Resin cell. The resin in that pot is dark amber, and the drips stay joined to the lip.

Work refines the same metal. The jars are the low grade: thick, sand-bronze, grit dulling the crystal. Cookware sits between that and the high grade. Fineware is the high grade: the metal reads as gold, and each piece carries a different precious crystal.

### Living Lumber

One beam of living wood. The picture is `Assets/Resources/Goods/LivingLumber.png`. It is the file on the Living Lumber cell. The beam lies on its side. One cut end holds a narrow eye, and dark sap drips from that cut. A row of rounded knots runs along the top, with moss on the upper edge and along the lower side. The grain runs the length of the beam.

### Zar'Kun Sinew

The rope is one pale grey cord in a loose overlapping coil. The picture is `Assets/Resources/Goods/ZarKunSinew.png`. It is the file on the Zar'Kun Sinew cell. The near part of the cord crosses in front of the part behind it. Small round suckers run along the cord. The free end is a wrapped plug.

### Hulv Bone

Four porous ivory beams, lashed with one pale grey cord. The picture is `Assets/Resources/Goods/HulvBone.png`. It is the file on the Hulv Bone cell. Small round suckers run along the cord. The free end is a wrapped plug hanging below the bundle.

### Mor Root

Kindling is a stack of black lengths, each resting on the ones below. The picture is `Assets/Resources/Goods/MorRoot.png`. It is the file on the Mor Root cell. The ends are open cuts. Red and purple splotches mark the skin, and fine rootlets run along the lengths.

### Clack Fiend Molt

Sack cloth is one broad folded sheet of pale oily gossamer. The picture is `Assets/Resources/Goods/ClackFiendMoltSkin.png`. It is the file on the Clack Fiend Molt-skin cell. Where the sheet folds, the under layer shows through.

### Frost Iron

One small bar under a thick pale rime of ice crystals. The picture is `Assets/Resources/Goods/FrostIron.png`. It is the file on the Frost Iron cell. Dark iron shows through along the side.

### Titan's Heart-rock

One dark heat-scarred rock. The picture is `Assets/Resources/Goods/TitansHeartRock.png`. It is the file on the Titan's Heart-rock cell. Red seams run through the faces, with scorch along them.

### Shimmersteel Jars

A crate of thick faceted pots. The picture is `Assets/Resources/Goods/ShimmersteelJars.png`. It is the file on the Shimmersteel Jars cell. The faces are crystal with a sand-bronze lip, and grit sits in the crevices. The crate boards are planed timber with moss along the edges.

### Shimmersteel Cookware

One lidded pot. The picture is `Assets/Resources/Goods/ShimmersteelCookware.png`. It is the file on the Shimmersteel Cookware cell. The body and the lid are pale honey crystal. The rim, the knob, and both handles are warm bronze. Each handle meets the body at a bracket, and the lid sits in the rim.

### Shimmersteel Fineware

A ruby cup, an emerald bowl, and a sapphire dish. The picture is `Assets/Resources/Goods/ShimmersteelFineware.png`. It is the file on the Shimmersteel Fineware cell. Gold sits on the rim and the foot of each piece. A few chips mark the inner rim of the emerald bowl.

### Moon Soaked Zethi-Bulb

A gathered sack of pale oily gossamer. The picture is `Assets/Resources/Goods/MoonSoakedZethiBulb.png`. It is the file on the Moon Soaked Zethi-Bulb cell. The tubers show through the cloth. The neck is tied with a pale cord. The suckers sit on a braided strap beside that cord, and the free end is a wrapped plug.

### Sarn's Bane Liver

A slightly warped living cask. The picture is `Assets/Resources/Goods/SarnsBaneLiver.png`. It is the file on the Sarn's Bane Liver cell. Moss covers the bark, with short pale filaments in the moss. Dark veins branch through the wood of the head and join the oil at the bung.

## Pincer beast

The pincer beast is the larger mount, a giant hairy docile land crab. It carries more than the duzhu. Kelkris eat its molt. There is no pack system yet.

The mount picture is `Assets/Resources/Mounts/PincerBeast.jpg`. A howdah, a small cloth shelter, sits on the saddle. Its poles and straps run into the shell. The claws are held low. Coarse hair grows from the legs and the rim of the shell. No rider.

### Pincer Beast Fur

The cargo is a stack of separate pelts, bulky more than dense. The picture is `Assets/Resources/Goods/PincerBeastFur.png`. It is the file on the Pincer Beast Fur cell. Four pelts of a similar size lie flat, each resting on the one below it. The hair is dense and dusty tan.

### Brine Scrub

A heavy pale sack of coarse salt. The picture is `Assets/Resources/Goods/BrineScrub.png`. It is the file on the Brine Scrub cell. The cloth is thin enough that the salt shows through. The neck is gathered and held by a band of that same cloth. The sack rests on its base. The existing file was kept.

### Water

One large swollen beast bladder of fresh water. The picture is `Assets/Resources/Goods/Water.png`. It is the file on the Water cell. The hide is pale and taut. One pale grey suckered cord knots the neck shut and continues as the carrying sling around the body, returning to that knot.

### Sea water

The same bladder. The picture is `Assets/Resources/Goods/SeaWater.png`. It is the file on the Sea water cell. A dry salt crust covers the hide, and the gathered neck carries a paler brine stain. The cord is the same sling and knot.

### Lurkthorn Flesh

A wedge of dense, juicy crimson fruit-like pulp with glistening cells, pale branching fibre veins and dark glossy seeds, under a thick olive-green rind studded with hooked brown thorns, on a scrap of dark brown hide. There is no wrap, cord, or plug. The picture is `Assets/Resources/Goods/LurkthornFlesh.png`. It is the file on the Lurkthorn Flesh cell.

### Khor Crafted Tools

A road-worn bundle of a heavy pick-adze, a broad scraping blade, and a short pry-bar. The picture is `Assets/Resources/Goods/KhorCraftedTools.png`. It is the file on the Khor Crafted Tools cell. Each head is dull gritty faceted shimmersteel, joined to a living-lumber haft with moss along the wood. One suckered cord binds the three hafts, and the free end is a wrapped plug.

### Vek Kilned Pottery

A moss-edged living-lumber crate of kiln-dark clay. The picture is `Assets/Resources/Goods/VekKilnedPottery.png`. It is the file on the Vek Kilned Pottery cell. A tall jug, a bowl, and a lidded pot sit in the crate. Fine geometric lines are incised in the clay. The jug handle joins the neck and the body.

### Kelkris Feathers

A light bundle of soft feathers in mixed lengths. The picture is `Assets/Resources/Goods/KelkrisFeathers.png`. It is the file on the Kelkris Feathers cell. One suckered cord binds the quills, and the free end is a wrapped plug.

### Sweet Bliss

A handful of whole pomegranates in a loose molt-skin gather. The picture is `Assets/Resources/Goods/SweetBliss.png`. It is the file on the Sweet Bliss cell. One suckered cord closes the gather, and the ends are tucked into the knot.

### Finger Fungus

A light cluster of pale hand-like blooms. The picture is `Assets/Resources/Goods/FingerFungus.png`. It is the file on the Finger Fungus cell. The fingers are readable. One suckered cord gathers them, and the ends run into the cluster.

### Terrorshriek Talons

A few oversized hooked talons, partly folded in pale molt-skin. The picture is `Assets/Resources/Goods/TerrorshriekTalons.png`. It is the file on the Terrorshriek Talons cell. One suckered cord ties the wrap, and the free end is a wrapped plug.

### Dune Mollusk Pearls

A small molt-skin pouch. The picture is `Assets/Resources/Goods/DuneMolluskPearls.png`. It is the file on the Dune Mollusk Pearls cell. Irregular matte sand-toned pearls show through the sheet. One suckered cord ties the neck, and the free end is a wrapped plug.

### Fire Salt

A dense rust-red flecked salt cake. The picture is `Assets/Resources/Goods/FireSalt.png`. It is the file on the Fire Salt cell. Pale molt-skin wraps the middle. One suckered cord ties it, and the free end is a wrapped plug.

### Sweetrock

A molt-skin pouch of pale honey-white salt crystals. The picture is `Assets/Resources/Goods/Sweetrock.png`. It is the file on the Sweetrock cell. The crystals show through the sheet. One suckered cord ties the neck, and the free end is a wrapped plug.

### Eyes of Arkhul

A small molt-skin pouch, slightly open. The picture is `Assets/Resources/Goods/EyesOfArkhul.png`. It is the file on the Eyes of Arkhul cell. A few irregular smooth dark gems show in the mouth. One suckered cord ties the pouch, and the free end is a wrapped plug.

### Reth's Blood

One small thick faceted vial of dark ink. The picture is `Assets/Resources/Goods/RethsBlood.png`. It is the file on the Reth's Blood cell. The body is grey crystal with a sand-bronze lip. A dark amber resin plug sits in the mouth, and the drips stay joined to the lip.

### Clack Fiend Larvae

A moss-edged living-lumber crate lined with pale molt-skin. The picture is `Assets/Resources/Goods/ClackFiendLarvae.png`. It is the file on the Clack Fiend Larvae cell. Large chitinous eggs rest in the lining.

### Kel Eel Flesh

Cured sides of dark brine meat in an open moss-edged living-lumber crate. The picture is `Assets/Resources/Goods/KelEelFlesh.png`. It is the file on the Kel Eel Flesh cell. One suckered cord binds the meat, and the free end is a wrapped plug.
