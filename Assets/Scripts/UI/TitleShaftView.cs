using System.Collections.Generic;
using Sukiboys.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// The title screen's picture: a dirt platform on a steel pillar with the player on it, rising endlessly up a steel
    /// shaft. The platform stays still; the shaft walls scroll down in two parallax layers.
    /// Art: 0x72's CC0 industrial tileset (Resources/Title/Industrial) and the Cute Fantasy farmland dirt patch.
    /// </summary>
    public class TitleShaftView : MonoBehaviour
    {
        public const float FarSpeed = 40f;   // reference pixels per second
        public const float NearSpeed = 140f;
        public const float PixelScale = 4f;  // reference pixels per texel: a 16 px tile is 64 units

        private const string TilesetPath = "Title/Industrial";
        private const string DirtPath = "Title/Dirt";
        private const float Tile = 16f * PixelScale;

        // Sub-rects of the 512x512 tileset (Unity rects start bottom-left).
        private static readonly RectInt WallPanelRect = new RectInt(96, 400, 16, 16);  // riveted machinery strip
        private static readonly RectInt PillarRect = new RectInt(320, 448, 16, 16);    // steel column segment
        private static readonly RectInt RimRect = new RectInt(288, 480, 16, 16);       // ledge under the platform
        private static readonly RectInt GirderRect = new RectInt(304, 496, 48, 16);    // lattice crossbeam

        private static readonly Dictionary<RectInt, Texture2D> TileCache = new Dictionary<RectInt, Texture2D>();

        private RawImage _far;
        private readonly List<RawImage> _pillars = new List<RawImage>();
        private RawImage _girder;
        private RectTransform _platform;
        private Image _character;
        private Text _title;
        private Text _prompt;
        private Text _upgradeHint;
        private Image _black;
        private readonly List<RectTransform> _dust = new List<RectTransform>();

        private SpriteRenderer _playerBody;
        private float _time;
        private float _farOffset;
        private float _nearOffset;
        private float _girderTravel;
        private float _shakeTimer;
        private float _titleAlpha = 1f;

        public static TitleShaftView Build(Transform parent, GameObject player)
        {
            GameObject root = new GameObject("TitleShaftCanvas", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // above GameHUD (10)
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            TitleShaftView view = root.AddComponent<TitleShaftView>();
            view.BuildChildren(root.transform, player);
            return view;
        }

        private void BuildChildren(Transform root, GameObject player)
        {
            // Opaque backdrop so no gap ever shows the arena behind the shaft.
            Image backdrop = Stretch(NewChild<Image>(root, "Backdrop"));
            backdrop.color = new Color(0.06f, 0.07f, 0.09f, 1f);

            _far = Stretch(NewChild<RawImage>(root, "FarWall"));
            _far.texture = TileTexture(WallPanelRect);
            _far.color = new Color(0.62f, 0.62f, 0.7f, 1f); // pushed back

            _girder = NewChild<RawImage>(root, "Girder");
            _girder.texture = TileTexture(GirderRect);
            RectTransform gr = _girder.rectTransform;
            gr.anchorMin = new Vector2(0f, 0.5f);
            gr.anchorMax = new Vector2(1f, 0.5f);
            gr.sizeDelta = new Vector2(0f, Tile);

            foreach (float x in new[] { -820f, -460f, 460f, 820f })
            {
                RawImage pillar = NewChild<RawImage>(root, "Pillar");
                pillar.texture = TileTexture(PillarRect);
                RectTransform pr = pillar.rectTransform;
                pr.anchorMin = new Vector2(0.5f, 0f);
                pr.anchorMax = new Vector2(0.5f, 1f);
                pr.sizeDelta = new Vector2(Tile, 0f);
                pr.anchoredPosition = new Vector2(x, 0f);
                _pillars.Add(pillar);
            }

            // Platform: a 3x3-tile dirt patch on a steel ledge, held up by a steel pillar, character in the middle.
            _platform = NewChild<RectTransform>(root, "Platform");
            _platform.sizeDelta = new Vector2(Tile * 3f, Tile * 3f);
            _platform.anchoredPosition = new Vector2(0f, -150f);

            // Support pillar: drawn first so it sits behind the ledge; runs off the bottom of the screen.
            RawImage support = NewChild<RawImage>(_platform, "SupportPillar");
            support.texture = TileTexture(PillarRect);
            const float supportWidth = Tile * 2f;   // pillar art at 2x so it reads as the main column
            const float supportHeight = 1400f;
            support.uvRect = new Rect(0f, 0f, 1f, supportHeight / supportWidth);
            support.rectTransform.pivot = new Vector2(0.5f, 1f);
            support.rectTransform.sizeDelta = new Vector2(supportWidth, supportHeight);
            support.rectTransform.anchoredPosition = new Vector2(0f, -Tile * 2f);

            Image dirt = NewChild<Image>(_platform, "Dirt");
            dirt.sprite = Resources.Load<Sprite>(DirtPath);
            dirt.rectTransform.sizeDelta = new Vector2(Tile * 3f, Tile * 3f);
            RawImage rim = NewChild<RawImage>(_platform, "Rim");
            rim.texture = TileTexture(RimRect);
            rim.uvRect = new Rect(0f, 0f, 3f, 1f);
            rim.rectTransform.sizeDelta = new Vector2(Tile * 3f, Tile);
            rim.rectTransform.anchoredPosition = new Vector2(0f, -Tile * 2f);

            _character = NewChild<Image>(_platform, "Character");
            _character.preserveAspect = true;
            _character.enabled = false; // until the player's sprite is copied in LateUpdate
            _character.rectTransform.pivot = new Vector2(0.5f, 0f);
            _character.rectTransform.anchoredPosition = new Vector2(0f, -Tile * 0.6f);
            _playerBody = FindBody(player);

            for (int i = 0; i < 12; i++)
            {
                Image speck = NewChild<Image>(root, "Dust");
                speck.color = new Color(1f, 1f, 1f, 0.5f);
                speck.rectTransform.sizeDelta = new Vector2(PixelScale, PixelScale);
                speck.rectTransform.anchoredPosition = new Vector2(Random.Range(-900f, 900f), Random.Range(-560f, 560f));
                _dust.Add(speck.rectTransform);
            }

            Font font = TitleScreenController.ResolveTitleFont();
            _title = NewText(root, "Title", TitleScreenController.TitleText, font, 96);
            _title.rectTransform.anchorMin = _title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _prompt = NewText(root, "Prompt", TitleScreenController.PromptText, font, 40);
            _prompt.rectTransform.anchorMin = _prompt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _prompt.rectTransform.anchoredPosition = new Vector2(0f, -340f);
            _upgradeHint = NewText(root, "UpgradeHint", "Press U for upgrades", font, 26);
            _upgradeHint.rectTransform.anchorMin = _upgradeHint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _upgradeHint.rectTransform.anchoredPosition = new Vector2(0f, -400f);

            _black = Stretch(NewChild<Image>(root, "Fade"));
            _black.color = new Color(0f, 0f, 0f, 0f);

            Animate(0f);
        }

        public void SetTitleAlpha(float a)
        {
            _titleAlpha = Mathf.Clamp01(a);
        }

        public void SetBlackAlpha(float a)
        {
            if (_black != null)
            {
                _black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(a));
            }
        }

        /// <summary>Removes the shaft so only the black fade remains over the arena.</summary>
        public void HideShaft()
        {
            foreach (Transform child in transform)
            {
                if (_black == null || child != _black.transform)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void Update()
        {
            Advance(Time.unscaledDeltaTime);
        }

        /// <summary>Advances the animation, capped so a load hitch can't skip the title drop-in.</summary>
        public void Advance(float deltaTime)
        {
            Animate(Mathf.Min(deltaTime, TitleScreenController.MaxFrameStep));
        }

        /// <summary>
        /// How many 64-unit tiles fit across and down the canvas. Uses the real size so tiles stay square
        /// on any aspect ratio; falls back to 1920x1080 before the canvas has been laid out.
        /// </summary>
        public static Vector2 ScreenTileCounts(Vector2 canvasSize)
        {
            float width = canvasSize.x > 1f ? canvasSize.x : 1920f;
            float height = canvasSize.y > 1f ? canvasSize.y : 1080f;
            return new Vector2(width / Tile, height / Tile);
        }

        private void LateUpdate()
        {
            if (_playerBody != null && _character != null && _playerBody.sprite != null)
            {
                Sprite s = _playerBody.sprite;
                _character.sprite = s;
                _character.enabled = true;
                _character.rectTransform.sizeDelta = s.rect.size * PixelScale;
                _character.rectTransform.localScale = new Vector3(_playerBody.flipX ? -1f : 1f, 1f, 1f);
            }
        }

        private void Animate(float dt)
        {
            _time += dt;
            Vector2 tiles = ScreenTileCounts(((RectTransform)transform).rect.size);
            float width = tiles.x * Tile;
            float height = tiles.y * Tile;

            // Moving the UV up makes the art slide down: the platform appears to rise.
            _farOffset = Mathf.Repeat(_farOffset + FarSpeed * dt / Tile, 1f);
            _nearOffset = Mathf.Repeat(_nearOffset + NearSpeed * dt / Tile, 1f);
            _far.uvRect = new Rect(0f, _farOffset, tiles.x, tiles.y);
            foreach (RawImage p in _pillars)
            {
                p.uvRect = new Rect(0f, _nearOffset, 1f, tiles.y);
            }

            // One crossbeam passes top to bottom, then a 700 px gap before the next.
            float girderPeriod = height + Tile + 700f;
            _girderTravel = Mathf.Repeat(_girderTravel + NearSpeed * dt, girderPeriod);
            _girder.rectTransform.anchoredPosition = new Vector2(0f, height * 0.5f + Tile - _girderTravel);
            _girder.uvRect = new Rect(0f, 0f, width / (Tile * 3f), 1f);

            _shakeTimer -= dt;
            if (_shakeTimer <= 0f)
            {
                _shakeTimer = 0.08f;
                _platform.anchoredPosition = new Vector2(Random.Range(-1, 2) * PixelScale, -150f + Random.Range(-1, 2) * PixelScale);
            }

            foreach (RectTransform speck in _dust)
            {
                Vector2 p = speck.anchoredPosition;
                p.y -= NearSpeed * 1.3f * dt;
                if (p.y < -height * 0.5f)
                {
                    p = new Vector2(Random.Range(-width * 0.5f, width * 0.5f), height * 0.5f);
                }
                speck.anchoredPosition = p;
            }

            // Title drops in from 300 px above with a small overshoot (ease-out-back) over 0.6 s.
            float t = Mathf.Clamp01(_time / 0.6f);
            const float c1 = 1.70158f;
            float back = 1f + (c1 + 1f) * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
            _title.rectTransform.anchoredPosition = new Vector2(0f, -220f + 300f * (1f - back));
            _title.color = new Color(1f, 1f, 1f, _titleAlpha);

            float blink = Mathf.Lerp(0.25f, 1f, 0.5f + 0.5f * Mathf.Cos(_time * Mathf.PI * 2f));
            _prompt.color = new Color(1f, 1f, 1f, _titleAlpha * blink);
            _upgradeHint.color = new Color(1f, 0.84f, 0.22f, _titleAlpha * 0.85f);
        }

        private static SpriteRenderer FindBody(GameObject player)
        {
            if (player == null)
            {
                return null;
            }
            SampleCharacterVisual visual = player.GetComponent<SampleCharacterVisual>();
            if (visual != null && visual.BodyRenderer != null)
            {
                return visual.BodyRenderer;
            }
            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr.gameObject.activeInHierarchy)
                {
                    return sr;
                }
            }
            return null;
        }

        /// <summary>A repeat-wrapped copy of one tileset cell, so RawImage.uvRect can tile and scroll it.</summary>
        /// <summary>The riveted machinery wall tile, repeat-wrapped (also the upgrade window's backdrop).</summary>
        public static Texture2D WallPanelTexture() => TileTexture(WallPanelRect);

        private static Texture2D TileTexture(RectInt rect)
        {
            if (TileCache.TryGetValue(rect, out Texture2D cached) && cached != null)
            {
                return cached;
            }
            Texture2D sheet = Resources.Load<Texture2D>(TilesetPath);
            Texture2D tile = new Texture2D(rect.width, rect.height, TextureFormat.RGBA32, false);
            tile.filterMode = FilterMode.Point;
            tile.wrapMode = TextureWrapMode.Repeat;
            if (sheet != null && sheet.isReadable)
            {
                tile.SetPixels(sheet.GetPixels(rect.x, rect.y, rect.width, rect.height));
            }
            tile.Apply();
            TileCache[rect] = tile;
            return tile;
        }

        private static T NewChild<T>(Transform parent, string name) where T : Component
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return typeof(T) == typeof(RectTransform) ? go.GetComponent<T>() : go.AddComponent<T>();
        }

        private static T Stretch<T>(T graphic) where T : Graphic
        {
            RectTransform rt = graphic.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static Text NewText(Transform parent, string name, string text, Font font, int size)
        {
            Text label = NewChild<Text>(parent, name);
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(1600f, 140f);
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(4f, -4f);
            return label;
        }
    }
}
