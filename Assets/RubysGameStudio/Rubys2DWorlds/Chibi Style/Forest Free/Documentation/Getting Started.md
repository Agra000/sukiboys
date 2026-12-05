# Chibi Forest Free

A 2D top-down environment for Unity Tilemaps with one seamless 128 × 128 px ground tile, three Rule Tiles, a Terrain Palette, 20 props and two demo scenes. The art uses 128 pixels per Unity unit. Prop textures include smooth alpha edges.

A woodland dirt track, dark blue water with narrow currents, a rocky ledge, and four tall timber trees.

The additional props include two young trees, a fallen log, hazel and elder shrubs, three leaf-litter decals, and two ferns.

## Set up your project

Create a **Universal 2D** project in Unity Hub, or use a project with Universal Render Pipeline (URP) and its 2D Renderer. The reference project uses Unity 6000.5.9f1 and 2D Tilemap Extras 8.0.3.

1. In **Window > Package Management > Package Manager**, use **Add package by name** to install `com.unity.2d.tilemap.extras` before importing. Use version **8.0.3** for Unity 6000.5 or **9.0.1** for Unity 6000.6.
2. In the Package Manager, open **My Assets** and import the world pack. For a local `.unitypackage`, use **Assets > Import Package > Custom Package**.
3. Open the **Terrain Demo** to inspect the tile layers and paint with the palette. Open the **World Demo** to explore the map in Play mode.

## Paint wide roads, lakes and ledges

Open **Chibi Forest Terrain Demo** and select **Chibi Forest Terrain Palette** via **Window → 2D → Tile Palette**. The first row contains the ground and three brushes. The Rule Tiles require Unity's **2D Tilemap Extras** package.

1. Paint the ground on the bottom Tilemap. Use a separate Tilemap for each material you want to layer.
2. With **Road**, use the Box Brush or paint adjacent cells to make a wide road, junction or plaza. The brush uses a full interior tile and selects straight edges, concave inner corners and convex outer corners from its neighbors.
3. Use **Water** to paint a lake. Shorelines share their rim and rock colors with the biome's ledge. The decorative Pond remains available in the palette.
4. Use **Ledge** for raised ground. Add a separate Tilemap above it for ramps. Paint the corresponding **Ramp North/East/South/West** on the raised boundary cell. Its named side must face the lower ground. Use the standard ramp for an open foot on grass or sand. To connect a road, paint the road across the ledge as a single Rule Tile layer above the ledge and use the matching **Ramp Connected** tile on the ramp layer. The road layer shapes the curve and outer edges, and the ramp adds the change in level.
5. Place decorations on a Tilemap above the terrain or drag their sprites into the scene. The pond sprite uses a centered pivot. Other prop sprites use bottom-center pivots.

The sprites use Bilinear filtering, uncompressed textures and no mipmaps. A terrain tile covers one 1 × 1 world-unit cell. The Terrain Demo uses standard unlit sprite materials and is set up for a 3:2 Game view.

## Explore the world demo

Open **Chibi Forest World Demo** and use **Play**. Walk with **WASD** or the **arrow keys**. Scroll up for a close-up and down for the full map. Press **Home** to return to the overview. The 21 × 12 map uses an orthographic camera with size 6. Elevation changes require one of the four ramps. Water or quicksand and solid props block the explorer. A few plants sway and highlights brighten and fade on the surface.

The World Demo includes two Monster Atelier guests, Dragon and Slime, with their demo animation clips. The demo runs with the included samples. The full Monster Atelier packs are optional, and the shared samples use the original asset paths and GUIDs.

## Troubleshooting

- **Rule Tiles are missing or blank.** Install **2D Tilemap Extras**, then reopen the scene and Tile Palette.
- **Props turn pink in Play mode.** Verify that the URP asset in **Project Settings > Graphics** uses a 2D Renderer. Check the active quality level for a render pipeline override.
- **The explorer does not respond.** Click inside the Game view. The demo supports both Unity input backends. If **Active Input Handling** uses the Input System, install `com.unity.inputsystem` and restart the editor if prompted.

See `Third-Party Notices.txt` at the root of `Rubys2DWorlds` for package notices.
