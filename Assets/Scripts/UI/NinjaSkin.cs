using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Art from the Ninja Adventure pack (CC0, Pixel-Boy &amp; AAA) under Resources/UI/Ninja and Resources/FX/Ninja:
    /// wood 9-slice frames and buttons, the pixel font, and effect sheets cut into frames.
    /// Every helper is a no-op (or returns null) when the art is missing, so callers keep their code-drawn look.
    /// </summary>
    public static class NinjaSkin
    {
        /// <summary>Canvas units per sprite pixel on the 1920x1080 HUD.</summary>
        public const float UIPixelScale = 3f;
        private const float SpritePixelsPerUnit = 16f;

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite[]> SheetCache = new Dictionary<string, Sprite[]>();
        private static Font _font;

        public static Sprite Panel => Load("UI/Ninja/Panel");
        public static Sprite Cell => Load("UI/Ninja/Cell");
        public static Sprite LifeBarUnder => Load("UI/Ninja/LifeBarUnder");
        public static Sprite LifeBarProgress => Load("UI/Ninja/LifeBarProgress");
        public static Sprite StarvingEmote => Load("UI/Ninja/StarvingEmote");
        public static Sprite HealIcon => Load("FX/Ninja/HealIcon");

        /// <summary>One light beam (the first of the three in Raylight.png), pivot at its foot.</summary>
        public static Sprite LightBeam => Crop("FX/Ninja/Raylight", new Rect(0f, 0f, 72f, 102f), new Vector2(0.5f, 0f));

        public static Sprite[] SparkFrames => Frames("FX/Ninja/Spark", 9);
        public static Sprite[] HealFrames => Frames("FX/Ninja/Boost", 8);
        public static Sprite[] SmokeFrames => Frames("FX/Ninja/Smoke", 6);
        public static Sprite[] SmokeRingFrames => Frames("FX/Ninja/SmokeRing", 8);

        /// <summary>The pack's pixel font, or Unity's built-in font if it is missing.</summary>
        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("UI/Ninja/NormalFont");
                    if (_font == null)
                    {
                        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return _font;
            }
        }

        public static Sprite Load(string path)
        {
            if (!SpriteCache.TryGetValue(path, out Sprite sprite) || sprite == null)
            {
                sprite = Resources.Load<Sprite>(path);
                SpriteCache[path] = sprite;
            }
            return sprite;
        }

        /// <summary>Cuts a horizontal strip into <paramref name="count"/> equal frames. Empty if the sheet is missing.</summary>
        public static Sprite[] Frames(string path, int count)
        {
            if (SheetCache.TryGetValue(path, out Sprite[] frames) && frames.Length > 0 && frames[0] != null)
            {
                return frames;
            }
            Texture2D tex = Resources.Load<Texture2D>(path);
            frames = new Sprite[tex != null ? count : 0];
            for (int i = 0; i < frames.Length; i++)
            {
                float w = tex.width / (float)count;
                frames[i] = Sprite.Create(tex, new Rect(i * w, 0f, w, tex.height), new Vector2(0.5f, 0.5f), SpritePixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            SheetCache[path] = frames;
            return frames;
        }

        private static Sprite Crop(string path, Rect rect, Vector2 pivot)
        {
            string key = path + rect;
            if (!SpriteCache.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(path);
                sprite = tex != null ? Sprite.Create(tex, rect, pivot, SpritePixelsPerUnit, 0, SpriteMeshType.FullRect) : null;
                SpriteCache[key] = sprite;
            }
            return sprite;
        }

        /// <summary>Makes <paramref name="image"/> a pixel-scaled 9-slice of <paramref name="sprite"/>.</summary>
        public static void Slice(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 100f / (sprite.pixelsPerUnit * UIPixelScale);
        }

        /// <summary>
        /// Lays a hollow wood frame over <paramref name="target"/> (last child, so it sits on top of its backgrounds;
        /// text near the edge may be overlapped by the border). Returns the frame image, or null without the art.
        /// </summary>
        public static Image AddFrame(RectTransform target, Sprite sprite = null)
        {
            sprite = sprite != null ? sprite : Panel;
            if (sprite == null)
            {
                return null;
            }
            GameObject go = new GameObject("NinjaFrame", typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(target, false);
            GameHUD.Stretch(rect);
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            Slice(image, sprite);
            image.fillCenter = false;
            return image;
        }

        /// <summary>Gives a button the wood button sprites (hover and pressed swap in). No-op without the art.</summary>
        public static void SkinButton(Button button, Image image)
        {
            Sprite normal = Load("UI/Ninja/Button");
            if (normal == null)
            {
                return;
            }
            Slice(image, normal);
            image.color = Color.white;
            Sprite hover = Load("UI/Ninja/ButtonHover");
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = hover,
                selectedSprite = hover,
                pressedSprite = Load("UI/Ninja/ButtonPressed")
            };
        }
    }
}
