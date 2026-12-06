# Title Screen: Launch Shaft Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Open the game on an "UNTITLED STARVING GAME" title over an endlessly rising grass platform in a steel shaft. Start fades into the arena, and the grace period begins.

**Architecture:** The arena scene builds exactly as today; `StartMatch` still places everyone on the ring. The title then flips the existing global freeze `GameplayState.SetActive(false)`. That one switch already stops movement, hunger, bots, the match clock, the grace timer and the storm. A screen-space overlay canvas draws the shaft and title above the HUD. Start runs a fade sequence, destroys the overlay and unfreezes. A static flag skips the title on Game Over reloads.

**Tech Stack:** Unity 6000.3, uGUI (legacy `Text`/`Image`, as `GameHUD` uses), new Input System (`Keyboard.current`, `Mouse.current`), NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-06-title-launch-shaft-design.md`

## Global Constraints

- No generated art.
  - Shaft art: `Assets/Resources/Title/Industrial.png` (0x72, CC0, already imported, readable, point filter, 16 PPU), used unmodified.
  - Grass: Cute Fantasy `Grass_Middle.png`.
  - Dust specks may be code-drawn single pixels.
- Title text is exactly `UNTITLED STARVING GAME`. The prompt is exactly `Press Start`.
- Font: `Font.CreateDynamicFontFromOSFont("Comic Sans MS", 64)` only when `Font.GetOSInstalledFontNames()` contains `"Comic Sans MS"`. Otherwise use `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`. Never ship a font file.
- Start inputs: Enter (`enterKey` or `numpadEnterKey`), Space, left mouse button.
- Timings: title fade 0.5 s, black hold 0.3 s, fade-in 0.8 s. The game unfreezes only when the fade-in ends.
- Title shows once per launch. A Game Over restart (scene reload) skips it.
- Tests stay local. Add `Assets/Tests/EditMode/TitleScreenTests.cs*` to `.git/info/exclude`. Commits stage explicit game paths only, never `git add -A`.

## Review Focus

1. **Start pressed again during the fade** (mashing Enter): the sequence must not restart, and `GameplayState` must turn active exactly once.
2. **Game Over → Restart:** the title does not reappear, and gameplay is active immediately after the reload.
3. **Comic Sans not installed** (Linux/macOS, stripped Windows): no exception, falls back to the built-in font.
4. **The click that pressed Start:** must not swing a weapon. Gameplay stays frozen until the fade-in ends (1.6 s), so a held mouse button only acts after that.
5. **Odd screen shapes** (4:3, ultrawide, tall windowed): the shaft covers the whole screen with no gaps at the top or bottom while scrolling.

Items 1–3 are pinned by tests in Task 1. Items 4–5 are manual checks in Task 3.

---

### Task 1: Title flow, freeze and fade logic

**Files:**
- Create: `Assets/Scripts/UI/TitleScreenController.cs`
- Test: `Assets/Tests/EditMode/TitleScreenTests.cs` (local only)
- Modify: `.git/info/exclude` (add `Assets/Tests/EditMode/TitleScreenTests.cs*`)

**Interfaces:**
- Produces, all in namespace `Sukiboys.UI`:
  - `public enum TitlePhase { Showing, FadingTitle, Black, FadingIn, Done }`
  - `public class TitleScreenController : MonoBehaviour`
    - `public const float TitleFadeSeconds = 0.5f, BlackHoldSeconds = 0.3f, FadeInSeconds = 0.8f;`
    - `public const string TitleText = "UNTITLED STARVING GAME", PromptText = "Press Start";`
    - `public static bool HasShownThisLaunch { get; }`: reset to false in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method, the same pattern as `GameplayState.ResetOnPlay`.
    - `public static TitleScreenController ShowIfFirstLaunch(GameObject player)`: returns null and does nothing when `HasShownThisLaunch` is true. Otherwise it:
      - creates the controller on a new GameObject `"TitleScreen"`;
      - sets `HasShownThisLaunch = true`;
      - calls `GameplayState.SetActive(false)`;
      - builds the view (Task 2), passing `player`.
    - `public TitlePhase Phase { get; }`
    - `public float TitleAlpha { get; }`: 1 while Showing, 1→0 over FadingTitle, 0 afterwards.
    - `public float BlackAlpha { get; }`:
      - 0 while Showing;
      - 0→1 linearly over FadingTitle (the screen darkens while the title fades);
      - 1 during Black;
      - 1→0 over FadingIn;
      - 0 when Done.
    - `public void RequestStart()`: moves Showing → FadingTitle. It is ignored in every other phase.
    - `public void Tick(float deltaTime)`:
      - advances the phases and alphas;
      - at the end of Black, calls the view's `HideShaft()`, so the arena is visible under the black;
      - on reaching Done, calls `GameplayState.SetActive(true)` once, then `Destroy(gameObject)`. Use `DestroyImmediate` when `!Application.isPlaying`, so the EditMode tests can run it.
    - `public static Font ResolveTitleFont()`: the Comic Sans or LegacyRuntime rule from Global Constraints.
    - `Update()`: polls the Start inputs (null-safe on `Keyboard.current` and `Mouse.current`), calls `RequestStart()`, then `Tick(Time.unscaledDeltaTime)`.
- Test helper: `public static void ResetLaunchFlagForTests()`. It's public because the runtime assembly has no `InternalsVisibleTo`, and adding one isn't worth it for a single helper.

- [ ] **Step 1: Write the failing tests** in `TitleScreenTests`. Each test calls `ResetLaunchFlagForTests()` and `GameplayState.SetActive(true)` in `[SetUp]`, and destroys leftover objects in `[TearDown]`.

```csharp
[Test] public void Show_FreezesGameplay_AndMarksShown() {
    var player = new GameObject("P");
    var t = TitleScreenController.ShowIfFirstLaunch(player);
    Assert.IsNotNull(t);
    Assert.IsFalse(GameplayState.IsActive);
    Assert.IsTrue(TitleScreenController.HasShownThisLaunch);
    Assert.AreEqual(TitlePhase.Showing, t.Phase);
}
[Test] public void SecondShow_ThisLaunch_ReturnsNull_AndLeavesGameplayActive() {
    TitleScreenController.ShowIfFirstLaunch(new GameObject("P"));  // first launch
    GameplayState.SetActive(true);                                 // simulate reload
    Assert.IsNull(TitleScreenController.ShowIfFirstLaunch(new GameObject("P2")));
    Assert.IsTrue(GameplayState.IsActive);
}
[Test] public void Ticking_WithoutStart_StaysOnTitle() {
    var t = TitleScreenController.ShowIfFirstLaunch(new GameObject("P"));
    for (int i = 0; i < 600; i++) t.Tick(0.05f);   // 30 s
    Assert.AreEqual(TitlePhase.Showing, t.Phase);
    Assert.IsFalse(GameplayState.IsActive);
}
[Test] public void Start_RunsFadeSequence_ThenUnfreezes() {
    var t = TitleScreenController.ShowIfFirstLaunch(new GameObject("P"));
    t.RequestStart();
    t.Tick(0.25f); Assert.AreEqual(TitlePhase.FadingTitle, t.Phase); Assert.AreEqual(0.5f, t.TitleAlpha, 0.01f);
    t.Tick(0.30f); Assert.AreEqual(TitlePhase.Black, t.Phase);       Assert.AreEqual(1f, t.BlackAlpha, 0.01f);
    t.Tick(0.30f); Assert.AreEqual(TitlePhase.FadingIn, t.Phase);    Assert.IsFalse(GameplayState.IsActive);
    t.Tick(0.80f); Assert.AreEqual(TitlePhase.Done, t.Phase);        Assert.IsTrue(GameplayState.IsActive);
}
[Test] public void MashingStart_DuringFade_DoesNotRestartIt() {
    var t = TitleScreenController.ShowIfFirstLaunch(new GameObject("P"));
    t.RequestStart(); t.Tick(0.4f);
    t.RequestStart(); t.Tick(0.2f);
    Assert.AreEqual(TitlePhase.Black, t.Phase);
}
[Test] public void ResolveTitleFont_NeverNull() {
    Assert.IsNotNull(TitleScreenController.ResolveTitleFont());
}
```

The mashing test works like this: after 0.4 s, the second `RequestStart` must be ignored. Another 0.2 s takes the total past 0.5 s, so the phase is Black. A restart would leave it in FadingTitle.

- [ ] **Step 2: Run them and confirm they fail.** Unity → Window → General → Test Runner → EditMode → `TitleScreenTests`. Expected: compile error, because `TitleScreenController` doesn't exist yet.

- [ ] **Step 3: Implement `TitleScreenController` per the Interfaces block.** Until Task 2 exists, the view calls go to a `TitleShaftView` field that may be null. Guard them with explicit `if (_view != null)` checks, not `?.`, because it's a Unity object.

- [ ] **Step 4: Run the tests and confirm they pass.** Test Runner → `TitleScreenTests`. Expected: 6/6 pass. Also check `%LOCALAPPDATA%/Unity/Editor/Editor.log` for `error CS`: there should be none.

- [ ] **Step 5: Commit** (game code only).

```bash
git add Assets/Scripts/UI/TitleScreenController.cs Assets/Scripts/UI/TitleScreenController.cs.meta
git commit -m "feat(title): title screen flow that freezes the match until Start"
```

---

### Task 2: The shaft view (parallax, platform, character, title text)

**Files:**
- Create: `Assets/Scripts/UI/TitleShaftView.cs`
- Create: `Assets/Resources/Title/Grass.png`, a byte-for-byte copy of `Assets/Art/Map/CuteFantasy/Tiles/Grass_Middle.png`. Its `.meta` comes from the `Assets/Resources/Title/Industrial.png.meta` template with a new `guid` and a new `spriteID`.
- Modify: `Assets/Scripts/UI/TitleScreenController.cs` (build the view in `ShowIfFirstLaunch`; drive alphas in `Tick`)
- Modify: `CREDITS.txt`: note that `Title/Grass.png` is a copy of the Cute Fantasy tile (same pack, same license as the map).
- Test: `Assets/Tests/EditMode/TitleScreenTests.cs`

**Interfaces:**
- Consumes: `TitleScreenController.TitleText`, `PromptText` and `ResolveTitleFont()` from Task 1.
- Produces: `public class TitleShaftView : MonoBehaviour` (namespace `Sukiboys.UI`):
  - `public static TitleShaftView Build(Transform parent, GameObject player)`: creates a screen-space overlay `Canvas` with `sortingOrder = 100`, above `GameHUD`'s 10, and a `CanvasScaler` (ScaleWithScreenSize, reference 1920×1080, match 0.5). Children:
    1. An opaque dark background `Image` that fills the screen. It sits behind everything so gaps never show (Review Focus 5).
    2. **Far wall layer**, scrolling down at `FarSpeed`: a full-width grid of wall-panel tiles cut from `Industrial.png`.
    3. **Near pillar layers**, left and right, scrolling down at `NearSpeed`: steel girder pillar tiles.
    4. **Platform:** a 3×3 grid of `Grass.png` in the centre, with a thin steel rim from the tileset under its bottom edge. It shakes ±1 texel at random every 0.08 s.
    5. **Character:** an `Image` standing on the platform. Every `LateUpdate` it copies `sprite` from the player's body `SpriteRenderer` (the first `SpriteRenderer` in `player.GetComponentsInChildren` whose GameObject is active), so it shows the real idle animation. It keeps `preserveAspect`.
    6. **Dust:** about 12 single-texel white `Image`s at random x, falling at `NearSpeed × 1.3`, alpha 0.5, wrapping at the bottom.
    7. **Title** `Text`: `TitleText`, size 96, centred near the top. It drops in from 300 px above over 0.6 s with an ease-out-back bounce.
    8. **Prompt** `Text`: `PromptText`, size 40, under the title. Its alpha blinks between 0.25 and 1 with a 1 s period.
    9. A full-screen black `Image` for the fade, kept last.
  - Every texel is drawn at `PixelScale = 4` reference pixels, so a 16 px tile is 64 units. Each scrolling layer holds enough rows to cover `1080 / 64 + 2` tiles. It wraps its offset with `Mathf.Repeat(offset, tileHeight)`, so the loop is seamless.
  - `public void SetTitleAlpha(float a)`: applies to the title and the prompt.
  - `public void SetBlackAlpha(float a)`
  - `public void HideShaft()`: deactivates every child except the black fade image.
  - `public const float FarSpeed = 40f, NearSpeed = 140f;` (reference pixels per second; tune by eye).
  - Tileset sub-rects are `static readonly Rect` constants: `WallPanelRect`, `PillarRect`, `RimRect`. Pick them by eye from the sheet: the girder column near the top-right and the dark riveted panels. Unity rects start from the bottom-left of the 512×512 sheet. Sprites are made with `Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 16)` and cached in statics.

- [ ] **Step 1: Write the failing tests.**

```csharp
[Test] public void Build_CreatesOverlayAboveHud_WithTitleAndPrompt() {
    var t = TitleScreenController.ShowIfFirstLaunch(new GameObject("P"));
    var canvas = t.GetComponentInChildren<Canvas>();
    Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
    Assert.Greater(canvas.sortingOrder, 10);
    var texts = t.GetComponentsInChildren<UnityEngine.UI.Text>(true).Select(x => x.text).ToList();
    CollectionAssert.Contains(texts, "UNTITLED STARVING GAME");
    CollectionAssert.Contains(texts, "Press Start");
}
[Test] public void ShaftArt_LoadsFromResources() {
    Assert.IsNotNull(Resources.Load<Texture2D>("Title/Industrial"));
    Assert.IsNotNull(Resources.Load<Sprite>("Title/Grass"));
}
[Test] public void CharacterImage_MirrorsPlayerSprite() {
    var player = new GameObject("P");
    var body = new GameObject("Body"); body.transform.SetParent(player.transform);
    var sr = body.AddComponent<SpriteRenderer>();
    sr.sprite = Resources.Load<Sprite>("Title/Grass");   // any sprite
    var t = TitleScreenController.ShowIfFirstLaunch(player);
    var view = t.GetComponentInChildren<TitleShaftView>();
    view.SendMessage("LateUpdate");
    Assert.IsTrue(view.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(i => i.sprite == sr.sprite));
}
```

- [ ] **Step 2: Run them and confirm they fail.** Test Runner → `TitleScreenTests`. Expected: the 3 new tests fail or don't compile, because `TitleShaftView` doesn't exist yet.

- [ ] **Step 3: Copy the grass tile and write its meta.** Run `cp Assets/Art/Map/CuteFantasy/Tiles/Grass_Middle.png Assets/Resources/Title/Grass.png`, then write the meta from the `Industrial.png.meta` template with a new guid and spriteID. Add the credits line.

- [ ] **Step 4: Implement `TitleShaftView` per the Interfaces block, and wire it into `TitleScreenController`.**
  - `ShowIfFirstLaunch` calls `TitleShaftView.Build(transform, player)`.
  - `Tick` pushes `SetTitleAlpha` and `SetBlackAlpha` each frame, and calls `HideShaft()` at the end of Black.

- [ ] **Step 5: Run the tests and confirm they pass.** All 9 `TitleScreenTests` pass, and `Editor.log` shows no `error CS`.

- [ ] **Step 6: Commit.**

```bash
git add Assets/Scripts/UI/TitleShaftView.cs Assets/Scripts/UI/TitleShaftView.cs.meta Assets/Scripts/UI/TitleScreenController.cs Assets/Resources/Title.meta Assets/Resources/Title/Industrial.png Assets/Resources/Title/Industrial.png.meta Assets/Resources/Title/Grass.png Assets/Resources/Title/Grass.png.meta CREDITS.txt
git commit -m "feat(title): rising launch-shaft title view with parallax and Comic Sans title"
```

---

### Task 3: Hook into the match start, then verify by playing

**Files:**
- Modify: `Assets/Scripts/Core/Milestone1RuntimeBootstrap.cs`, at the very end of `EnsureSceneObjects()`, after `GameOverController` setup.
- Test: `Assets/Tests/EditMode/TitleScreenTests.cs`

**Interfaces:**
- Consumes: `TitleScreenController.ShowIfFirstLaunch(GameObject player)` from Task 1.
- Change: append `TitleScreenController.ShowIfFirstLaunch(playerGo);`. Nothing else in the bootstrap changes. The `GameplayState.SetActive(true)` at the top of `EnsureSceneObjects` stays, so a reload starts unfrozen.

- [ ] **Step 1: Write the failing test.**

```csharp
[Test] public void MatchClock_DoesNotAdvance_WhileTitleIsUp() {
    var mc = new GameObject("MC").AddComponent<MatchController>();
    var player = new GameObject("P");
    mc.StartMatch(player, null, false);
    TitleScreenController.ShowIfFirstLaunch(player);
    mc.Tick(3f);
    Assert.AreEqual(mc.GracePeriodSeconds, mc.GraceTimeRemaining, 0.001f);
}
```

This test passes once Task 1 exists. It pins the freeze contract the bootstrap relies on.

- [ ] **Step 2: Run it.** Test Runner → `MatchClock_DoesNotAdvance_WhileTitleIsUp`. Expected: pass. If it fails, the match clock ignores `GameplayState`. Fix it in `MatchController.Tick` rather than in the title.

- [ ] **Step 3: Add the one-line hook to `Milestone1RuntimeBootstrap.EnsureSceneObjects()`.**

- [ ] **Step 4: Play-test in the editor** (Play in `SampleScene`) and check each item:
  - The title drops in, Comic Sans shows, "Press Start" blinks, and the walls and pillars scroll down at two speeds with no seams. The grass platform shakes slightly, your Boy idles on it, and dust falls.
  - Wait 30 s: still on the title, no bot moved (check the minimap after Start), and hunger didn't drop.
  - Mash Enter: one smooth fade (title out, black, fade in on your spawn spot). The grace banner counts from 5.
  - Click to start while holding the button: no swing until the screen is fully visible (Review Focus 4).
  - In the Game view, try 4:3 and 21:9 aspect ratios: no gaps in the shaft (Review Focus 5).
  - Die (F9 debug kill), then press Restart: straight into the arena with no title (Review Focus 2).

- [ ] **Step 5: Commit.**

```bash
git add Assets/Scripts/Core/Milestone1RuntimeBootstrap.cs
git commit -m "feat(title): show launch-shaft title on first match of each launch"
```
