# Sukiboys

A top-down 2D survival battle royale made in Unity for the **Gamitech Game Jam 2026** (48 hours, Dec 4–6 2026).
Loot chests in the forest, keep your hunger up, outlast the bots and the shrinking storm, and spend the skill
points you earn on permanent upgrades.

## Running it

- Unity **6000.3.9f1** (Universal Render Pipeline, 2D).
- Open `Assets/Scenes/SampleScene.unity` and press Play.

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Shift | Sprint |
| Mouse | Aim |
| Left mouse | Attack / eat the held food |
| 1–5 (up to 0 with Utility Belt) / scroll | Select hotbar slot |
| E | Open chest / swap item |
| G | Drop item |
| U | Upgrades (title screen and Game Over) |
| Esc | Pause |

## No generative AI

No art, audio or text in this game was made with generative AI. Every asset is either from the packs listed
below or drawn in code from simple shapes (shadows, minimap dots, weapon outlines, the starving vignette and the
storm edge). AI was only used to help write and debug code, which the jam allows.

## Assets and credits

Everything below is used unmodified unless the note says otherwise. Cropping a sheet, cutting it into frames or
tinting a sprite in code is noted.

### Art

| What | Where in the project | Pack and author | License |
|---|---|---|---|
| Player and bot characters (27 skins, walk/idle animations) | `Assets/Art/Characters/`, `Assets/Resources/Characters/` | [Ninja Adventure - Asset Pack](https://pixel-boy.itch.io/ninja-adventure-asset-pack) by Pixel-Boy & AAA | CC0 1.0 |
| HUD frames, buttons, health bar frame, pixel font, starving "!" emote | `Assets/Resources/UI/Ninja/` | [Ninja Adventure - Asset Pack](https://pixel-boy.itch.io/ninja-adventure-asset-pack) by Pixel-Boy & AAA | CC0 1.0 |
| Light beams, loot sparkles, heal sparkles and icon, smoke, slam dust ring | `Assets/Resources/FX/Ninja/` | [Ninja Adventure - Asset Pack](https://pixel-boy.itch.io/ninja-adventure-asset-pack) by Pixel-Boy & AAA | CC0 1.0 |
| Map tiles (grass, farmland, trees, props) | `Assets/Art/Map/CuteFantasy/` | [Cute Fantasy RPG](https://kenmi-art.itch.io/cute-fantasy-rpg) (free version) by Kenmi | Free version: non-commercial use, may be modified, no redistribution or resale |
| Title screen dirt platform (`FarmLand_Tile.png`) | `Assets/Resources/Title/Dirt.png` | [Cute Fantasy RPG](https://kenmi-art.itch.io/cute-fantasy-rpg) by Kenmi | As above |
| Forest tilemap (ground, rule tiles, trees, props) | `Assets/Art/Map/ChibiForest/` | Chibi Forest Free (Rubys2DWorlds) by Ruby's Game Studio — **source link not recorded, please add** | See the pack's own notices in that folder |
| Weapon sprites (sword, spear, longsword, bow, mace, axe, arrow and 13 variants) | `Assets/Resources/Weapons/` | "Weapons Asset 16x16" — **author and link not recorded, please add** | Not recorded |
| Chest, locked chest, coin, key | `Assets/Art/Props/ChestsAndCoins/` | **Source not recorded, please add** | Not recorded |
| Air drop supply crate (cut from the sheet) | `Assets/Resources/AirDrop/SupplyCrate.png` | [16x16 boxes, crates, chests](https://opengameart.org/content/16x16-boxes-crates-chests) by kutejnikov | CC0 1.0 |
| Food icons (berry, apple, meat) | `Assets/Resources/Food/` | [64 16x16 food sprites](https://opengameart.org/content/64-16x16-food-sprites) by Henry Software ([original](https://henrysoftware.itch.io/pixel-food)) | CC0 1.0 |
| Storm fog | `Assets/Resources/Zone/Fog.png` | [16x16 Cartoon Fog Tileset](https://ouba.itch.io/cartoon-fog-tileset) by OuBa | CC0 1.0, with the author's requests: no reselling/redistributing the asset itself, no game-making templates, no AI training, no crypto/NFT |
| Title screen launch shaft | `Assets/Resources/Title/Industrial.png` | [16x16 Industrial Tileset](https://0x72.itch.io/16x16-industrial-tileset) by 0x72 | CC0 1.0 |
| Poison icon and bubble (bubble cut from `poison.png`) | `Assets/Resources/Status/` | [RPG UI Icons](https://opengameart.org/content/rpg-ui-icons) by OwlishMedia | CC0 1.0 |
| Skill upgrade icons (mouth, Heal, charm, pouch, boots, knuckle-duster, renamed) | `Assets/Resources/Progression/` | [RPG UI Icons](https://opengameart.org/content/rpg-ui-icons) by OwlishMedia | CC0 1.0 |

Ninja Adventure files, renamed: Theme Wood `nine_path_panel_2` (Panel), `inventory_cell` (Cell),
`button_normal/hover/pressed`, `LifeBarMiniUnder/Progress`, `emote22` (StarvingEmote), `NormalFont.ttf`,
`Raylight` (first beam used), `Magic/Spark`, `Magic/Boost`, `Items/Symbol/Heal` (HealIcon), `Smoke`,
`SmokeCircular` (SmokeRing).

### Fonts

| What | Source | License |
|---|---|---|
| HUD, name tags and labels | `NormalFont.ttf` from [Ninja Adventure](https://pixel-boy.itch.io/ninja-adventure-asset-pack) | CC0 1.0 |
| Title screen and upgrade window | Comic Sans MS, loaded from the player's operating system (not included in the project), falling back to Unity's built-in font | System font |

### Sound effects (`Assets/Resources/Audio/`)

| File | Source | License |
|---|---|---|
| 02 melee hit, 08 dummy hit, 12 footsteps, 19 forest ambience, 20 water ambience, 21 leaf rustle, 22 loot shimmer, 23 dummy respawn | [Mixkit free sound effects](https://mixkit.co/free-sound-effects/) (preview MP3s) | [Mixkit License](https://mixkit.co/license/) (free, commercial use allowed) |
| 03 bow release, 04 arrow hit, 05 arrow hit obstacle (stand-ins) | [Fantasy Weapons and Apparel SFX Library](https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library) | CC0 1.0 |
| 06 player hurt | [Hurt sound effects](https://opengameart.org/content/hurt-sound-effects) | CC0 1.0 |
| 07 player death (and the 18 files in `alts/`) | [OpenGameArt node 66933](https://opengameart.org/node/66933) | CC0 1.0 |
| 09 chest open | [Open chest SFX](https://opengameart.org/content/open-chest-sfx) | CC0 1.0 |
| 11 eating | [Apple bite](https://opengameart.org/content/apple-bite) | CC0 1.0 |
| 14 slot switch, 18 button click | [Click](https://opengameart.org/content/click) | CC0 1.0 |
| 17 game over sting | [Game Over](https://opengameart.org/content/game-over-0) | CC0 1.0 |
| 24 prompt tick and buzz | [Interface Sounds](https://opengameart.org/content/interface-sounds) by Kenney | CC0 1.0 |
| 25 trap gas hiss | [Compressed Gas Leak SFX](https://opengameart.org/content/compressed-gas-leak-sfx) by 0new4y | CC0 1.0 |
| 26 poison bubble (`bubbles-single1.wav`) | [Bubble Sound Effects](https://opengameart.org/node/118339) by BMacZero | CC0 1.0 |

More detail on how the sounds were picked is in `Assets/Resources/Audio/README.md`, and the original credit notes
are in `CREDITS.txt`.
