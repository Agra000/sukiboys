using System.Collections.Generic;
using UnityEngine;

namespace Sukiboys.Core
{
    public enum SampleShapeType
    {
        Circle,
        Square,
        Triangle,
        Ring,
        Capsule,
        Diamond,
        BowArc,
        SoftGlow,
        Plus
    }

    /// <summary>
    /// Creates simple geometric sprites purely in code without external or generative assets.
    /// </summary>
    public static class SampleSpriteFactory
    {
        private static readonly Dictionary<SampleShapeType, Sprite> Cache = new Dictionary<SampleShapeType, Sprite>();
        private static Material _unlitSpriteMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Cache.Clear();
            _unlitSpriteMaterial = null;
        }

        public static Material GetDefaultSpriteMaterial()
        {
            if (_unlitSpriteMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                }
                _unlitSpriteMaterial = new Material(shader);
            }
            return _unlitSpriteMaterial;
        }

        public static Sprite GetSprite(SampleShapeType shape)
        {
            if (Cache.TryGetValue(shape, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite created = shape switch
            {
                SampleShapeType.Circle => CreateCircleSprite(64),
                SampleShapeType.Square => CreateSquareSprite(32),
                SampleShapeType.Triangle => CreateTriangleSprite(64),
                SampleShapeType.Ring => CreateRingSprite(64, 0.72f, 0.96f),
                SampleShapeType.Capsule => CreateCapsuleSprite(64, 32),
                SampleShapeType.Diamond => CreateDiamondSprite(64),
                SampleShapeType.BowArc => CreateBowArcSprite(64),
                SampleShapeType.SoftGlow => CreateSoftGlowSprite(64),
                SampleShapeType.Plus => CreatePlusSprite(32),
                _ => CreateSquareSprite(32)
            };

            Cache[shape] = created;
            return created;
        }

        public static SpriteRenderer ConfigureRenderer(GameObject target, SampleShapeType shape, Color color, int sortingOrder)
        {
            SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = target.AddComponent<SpriteRenderer>();
            }
            sr.sprite = GetSprite(shape);
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            sr.sharedMaterial = GetDefaultSpriteMaterial();
            return sr;
        }

        private static Sprite CreateSquareSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    pixels[y * size + x] = border ? new Color(0.88f, 0.88f, 0.88f, 1f) : Color.white;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float radius = half - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= radius)
                    {
                        float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                        float shade = dist > radius - 2f ? 0.82f : 1f;
                        pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateRingSprite(int size, float innerRatio, float outerRatio)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float inner = half * innerRatio;
            float outer = half * outerRatio;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[y * size + x] = (dist >= inner && dist <= outer) ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateTriangleSprite(int size)
        {
            // Points toward +X so angle 0 aligns cleanly with Vector2.right.
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float maxHalfHeight = 1f - nx;
                    pixels[y * size + x] = Mathf.Abs(ny) <= maxHalfHeight ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// Horizontal pill shape (1 x 0.5 world units at scale 1).
        /// </summary>
        private static Sprite CreateCapsuleSprite(int width, int height)
        {
            Texture2D tex = CreateTexture(width, height);
            Color[] pixels = new Color[width * height];
            float radius = height * 0.5f - 1f;
            float cy = (height - 1) * 0.5f;
            float leftCx = radius + 0.5f;
            float rightCx = width - 1 - radius - 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float cx = Mathf.Clamp(x, leftCx, rightCx);
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= radius)
                    {
                        float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                        float shade = dist > radius - 2f ? 0.82f : 1f;
                        pixels[y * width + x] = new Color(shade, shade, shade, alpha);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                    float edge = half - 1f;
                    if (d <= edge)
                    {
                        float alpha = Mathf.Clamp01(edge - d + 0.5f);
                        float shade = d > edge - 2.5f ? 0.82f : 1f;
                        pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// Curved bow limb bulging toward +X (aim direction), spanning roughly +/-75 degrees.
        /// </summary>
        private static Sprite CreateBowArcSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float inner = half * 0.66f;
            float outer = half * 0.90f;
            float minCos = Mathf.Cos(75f * Mathf.Deg2Rad);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inBand = dist >= inner && dist <= outer;
                    bool inArc = dist > 0.001f && dx / dist >= minCos;
                    pixels[y * size + x] = inBand && inArc ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSoftGlowSprite(int size)
        {
            Texture2D tex = CreateTexture(size, size);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float falloff = Mathf.Clamp01(1f - dist);
                    float alpha = falloff * falloff;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreatePlusSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];

            // Sleek, unmistakable "+" cross proportions with a crisp dark outline and completely clear corners.
            int half = size / 2;
            int halfThick = Mathf.Max(2, size / 11); // ~3px half-thickness (6px arms out of 32px)
            int armPad = Mathf.Max(3, size / 8);     // 4px margin around tips for clean outline
            int outlinePx = Mathf.Max(1, size / 16); // 2px dark outline at 32x32

            bool IsCore(int x, int y)
            {
                bool inVert = x >= half - halfThick && x < half + halfThick && y >= armPad && y < size - armPad;
                bool inHoriz = y >= half - halfThick && y < half + halfThick && x >= armPad && x < size - armPad;
                return inVert || inHoriz;
            }

            Color outlineCol = new Color(0.05f, 0.14f, 0.07f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (IsCore(x, y))
                    {
                        pixels[y * size + x] = Color.white;
                        continue;
                    }

                    bool touchesCore = false;
                    for (int dy = -outlinePx; dy <= outlinePx && !touchesCore; dy++)
                    {
                        for (int dx = -outlinePx; dx <= outlinePx; dx++)
                        {
                            if ((dx != 0 || dy != 0) && IsCore(x + dx, y + dy))
                            {
                                touchesCore = true;
                                break;
                            }
                        }
                    }

                    pixels[y * size + x] = touchesCore ? outlineCol : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Texture2D CreateTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }
    }
}
