# Title Screen: Launch Shaft — Design

## Intent
The game opens on a title screen that is also a cutscene, inspired by the Hunger Games scene where tributes rise into the arena on a launch platform. The player's character stands on a grass platform rising endlessly up a steel machinery shaft, with the title shown over it. Pressing Start fades into the arena and the match begins. This is the first step of a later progression update; progression itself is out of scope.

## Goals
- The title shows over a looping "rising" cutscene: shaft walls scroll downward past a still, centred platform, like Sonic-style parallax but vertical.
- Our normal camera angle, our normal character sprite.
- Start → title fades → fade to black → fade in on the player at their spawn spot → grace period starts.

## Non-goals
- Progression system, menus, settings, character select.
- A separate title scene (approach B was considered and not picked).

## Anti-goals
- No generated art. Only the 0x72 industrial tileset (CC0, `Assets/Resources/Title/Industrial.png`, used unmodified) and the existing Cute Fantasy grass.
- Bots and timers must not run behind the title: nothing happens in the arena until Start.

## Approaches
- **A. Title overlays the arena scene (picked).** The match is built as usual but held frozen. The shaft is drawn full-screen on top of it and removed on Start. Small change, no load hitch, reuses `GameplayState`.
- **B. Separate title scene.** Cleanest split, but the fader must survive a scene load, build settings change, and the load can show. Deferred until a real menu is needed.

## Decided
- Approach A.
- Start fades straight to the arena (title fades, black, fade in on spawn).
- Shaft art: 0x72 industrial tileset. Far layer: dark wall panels and machinery, slow. Near layer: steel girder pillars down both sides, faster. Grass platform: Cute Fantasy grass tiles.
- The rise loops forever until Start.
- Title text is "Untitled Starving Game".
- Keep it simple. Title font is Comic Sans: loaded at runtime from the player's installed fonts (`Font.CreateDynamicFontFromOSFont("Comic Sans MS", ...)`), not shipped with the game, since Comic Sans is Microsoft's and can't be redistributed. Falls back to the HUD's built-in font where it isn't installed (non-Windows).

## My calls (correct any)
- **Title shows once per launch.** After a game over, "play again" skips straight into the arena.
- **Start input:** Enter, Space or left click, with a blinking "Press Start" under the title.
- **Title text:** "UNTITLED STARVING GAME" in Comic Sans, dropped in from above with a small bounce when the screen opens. "Press Start" uses the same font.
- **Character:** the player's own Boy sprite in its idle animation, facing the camera, on a roughly 3x3-tile grass platform with a thin steel rim from the tileset.
- **Motion extras:** a slight platform shake and a few falling dust specks (code-drawn single pixels) to sell the climb. No new sound for now.
- **Timings:** title fade 0.5s, black hold 0.3s, fade in 0.8s. Grace period starts when the fade-in finishes.
- **Where it lives:** `TitleScreenController` and `TitleShaftView` in `Scripts/UI`, shown by `Milestone1RuntimeBootstrap` after setup. `StartMatch` still runs first (everyone is placed on the ring); the title freezes the match with `GameplayState` until the fade-in ends, so the grace period starts then. Drawn on a screen-space overlay canvas above the HUD, so the arena camera is untouched.
- **Tests:** stay local (EditMode), covering: match does not start while title is up; Start triggers the fade and then `StartMatch`; title skipped on reload.

## Left to the builder
- Exact sub-rects of the tileset for wall panels and pillars.
- Parallax speeds and tile tiling sizes, tuned by eye.
