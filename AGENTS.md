# Session

The user posts a build instruction written on grok.com. Build that instruction. Check it against the game in code before changing code. Do not add work beyond the instruction. Do not keep a task list.

When the build changes how the game runs, update `Vision.md` so it still describes the game as it runs. `Vision.md` is a description for grok.com to read. It does not add features.

`Caravans_Goods.md`, `Name_List.md`, `Naming.md`, `data/markets.md`, the JSON sheets, and the economy sheets under `Docs/` are game data.

Do not use chrome, mint, plate, mark, or stall for systems, screens, or currency. Settlement names that already contain mark stay.

Tunable numbers live in `data/config/`.

Visual work is reviewed with the `Caravans/Capture UI Screenshots` tool, which writes `Screenshots/` at the project root. Work is one set and one item. Read `Art_Vision.md` before making a picture. Pictures are made with Imagine. After a picture is generated, run the structural check below before it is shown. Sound is made with the audio subagent below, and that subagent starts before the other work when a new or revised clip is needed. A goods picture is placed at `Assets/Resources/Goods/<GoodId>.png` so the play market can show it. A mount picture is placed at `Assets/Resources/Mounts/<Name>`. A mount call lands at `Assets/Resources/Audio/mount-<name>.wav`. A user-interface picture is placed at `Assets/Resources/Ui/`. An accepted look is written back into `Art_Vision.md`. When how the game looks changes, update `Vision.md`.

Play panels are the approved dark hide, `Assets/Art/Approved/ui_hide_panel.png`. The play top bar and the play bottom bar are `Assets/Art/Approved/ui_hide_bar.png`. The place name is Unity text on that top bar. Plain parchment, `Ui/parchment-plain.png`, is for documents only. The scrollwork sheet `Ui/parchment.png` stays on disk and is not shown. `Ui/duzhu-hide-panel.png` and the shimmersteel rail `Ui/banner.png` stay on disk and are not shown. Zamath, Thalor, Veythar, and Ghorath use their own backgrounds in `Assets/Resources/Ui/Locations/` (`bg_city_zamath.png`, `bg_city_thalor.png`, `bg_city_veythar.png`, `bg_city_ghorath.png`). Khârûn, the villages, the posts, and Sarn's Rest keep `Assets/Art/Approved/bg_settlement_generic.png`. `bg_settlement_generic_sharp.png` stays out of the game. The title uses `FrontDoor/title_screen.png`.

Goods pictures are in the play market, the caravan cargo, and the logbook. A missing picture keeps the name and does not break the row. Encounters, kit figures, and Fill buttons do not show goods pictures.

After generating a picture, do not present it yet. Perform a silent structural check for physical continuity and topology.

- Connectivity: every strap, rope, cable, harness, or handle must attach to something. No floating rings, loose ends, or disconnected hardware.
- Continuity: rolls, coils, tubes, belts, and ropes must be single continuous forms, a true spiral or a true length. Not stacked concentric rings, separate segments, or broken loops.
- Contact and support: objects must rest on or attach to a surface. No unexplained floating parts.
- Completeness: the intended object is whole and coherent. No missing section where continuity is expected.
- Geometry: no impossible intersections, melted edges where parts should meet cleanly, or obvious perspective breaks on the main object.

If any of these fail, describe the exact problem in one sentence, regenerate with a corrected prompt that forces the fix, and only then present the result. A roll that has broken into separate rings is corrected with a prompt such as "continuous single spiral of leather, ends properly tucked, no separate rings." If the picture passes, present it normally.

When a build needs new or revised music, ambience, or sound effects, spawn one subagent for that audio and keep the rest of the build here. Start it before the other work. Skip the subagent when the instruction needs no new sound, or when an existing clip only needs to be wired in.

The subagent does not see this conversation. Put the sound in its prompt: the user's wording, what to make, length, and the landing rule below. It calls the audio-studio tools `generate_audio`, `edit_audio`, and `process_audio`. Those tools write only to `C:\Stability\audio-studio-mcp\outputs\`. Music and ambience stay instrumental. Sound effects use `audio_type` `sfx` with `sound_source`, `sound_action`, `sound_material`, and `sound_space`. Generation writes a 44.1 kHz wav and a json sidecar in that outputs folder. `process_audio` then writes the usable clip as wav in that same folder and leaves the generated wav and sidecar there. The subagent copies only that processed wav into `Assets/Resources/Audio/`. A requested sound effect ends as that one wav. The game loads it with `Resources.Load`. Call `unload_models` when the set is done. One subagent owns the set. Variations of one cue go in one `generate_audio` call. Do not run a second audio subagent at the same time. The local model holds several gigabytes.

Before wiring sound into the game, confirm the wav is in `Assets/Resources/Audio/`. If the copy is missing, copy the processed wav there. Wire that file.

## Build tasks

The user (or the director) stages one `Task_*.md` file in the repo root. Build that instruction and nothing else. When the work is finished, delete **every** `Task_*.md` from the repo root and commit the deletions. Do not leave a finished task file in the root; Grok Build will pick it up as the next instruction.

## Unity project

This is Unity **6000.6.4f1**. Play UI is **uGUI**, not UI Toolkit. Name uGUI when the work is a UI change.

The official Unity plugin and the Unity CLI are installed on this machine. Use the `unity-cli` and `ui-ugui` skills. When a shell is available, drive a connected Editor with `unity command`; do not fall back to a Unity MCP server for the same job.

Play scripts live in `Assets/Scripts/Play/` (`Caravans.Play`). Front-door scripts live in `Assets/Scripts/FrontDoor/` (`Caravans.FrontDoor`). Editor menus live in `Assets/Editor/`. EditMode tests live in `Assets/Tests/EditMode/` (`Caravans.Play.EditModeTests`). Do not add a new assembly definition unless the task says to. One public type per file, file name matches the type.

Do not hand-edit `.unity`, `.prefab`, or `.asset` YAML while an Editor is reachable. Run `unity status` first. If an Editor is connected (state `ready`), change scenes, prefabs, import settings, and serialized assets through `unity command` or an existing Editor importer. Never invent fileIDs or GUIDs.

Every asset keeps its `.meta` beside it. Move and rename in the Editor, or move the `.meta` with the file. Never delete or regenerate `.meta` files. Commit each `.meta` with its asset.

Do not edit `Library/`, `Temp/`, `Logs/`, `obj/`, or `UserSettings/`. Do not edit `ProjectSettings.asset` unless the task names the setting.

The game loads shipped art and audio with `Resources.Load` from the folders already named above. Do not introduce Addressables, and do not add packages the task does not name.

Config is flat JSON under `data/config/`, loaded with `JsonUtility`. Use `[Serializable]` classes and arrays only (no dictionaries, nulls, or polymorphism).

## Verification

A task is not done until the project compiles, the Editor Console has no error-level entries from the work, and all EditMode tests (`PlayTests` and `FrontDoorTests`) are green.

If an Editor is connected, check the Console with `unity command console status` and read errors with `unity command console get -- --since --level error`. If the project is not open, run `unity test --mode EditMode`. If the Editor is open, use the Test Runner inside it. Do not close the user's Editor to start a batchmode run. There is no PlayMode test folder; do not add one unless the task asks for it.

Recapture `Screenshots/` only when the task is a UI task and tells you to run `Caravans/Capture UI Screenshots`. Otherwise leave that folder alone.

## Words

In new prose, never call the caravan a wagon. If a starter bird is named, call it a thrask. If a style word is needed, use painterly, never hand-painted. The place west of Kharûn is Westmark; do not rename it. Settlement names that already contain mark stay, as already stated above.
