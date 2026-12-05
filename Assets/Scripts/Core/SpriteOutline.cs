using System.Collections.Generic;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Builds a 1-pixel outline sprite traced from an existing sprite's alpha (a mask of the
    /// supplied art, not new art). Rendered white behind held weapons so they read on any ground.
    /// Needs the source texture to be Read/Write enabled; returns null otherwise.
    /// </summary>
    public static class SpriteOutline
    {
        private static readonly Dictionary<Sprite, Sprite> Cache = new Dictionary<Sprite, Sprite>();

        public static Sprite Get(Sprite source)
        {
            if (source == null)
            {
                return null;
            }
            if (Cache.TryGetValue(source, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = source.texture;
            if (tex == null || !tex.isReadable)
            {
                return null;
            }

            Rect r = source.textureRect;
            int w = Mathf.RoundToInt(r.width);
            int h = Mathf.RoundToInt(r.height);
            Color[] src = tex.GetPixels(Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), w, h);

            int ow = w + 2;
            int oh = h + 2;
            Color[] dst = new Color[ow * oh];
            for (int y = 0; y < oh; y++)
            {
                for (int x = 0; x < ow; x++)
                {
                    bool solid = IsSolid(src, w, h, x - 1, y - 1);
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge && !solid; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if ((dx != 0 || dy != 0) && IsSolid(src, w, h, x - 1 + dx, y - 1 + dy))
                            {
                                edge = true;
                                break;
                            }
                        }
                    }
                    dst[y * ow + x] = edge ? Color.white : Color.clear;
                }
            }

            Texture2D outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false)
            {
                name = source.name + "_Outline",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            outTex.SetPixels(dst);
            outTex.Apply(false, false);

            Vector2 pivot = new Vector2((source.pivot.x + 1f) / ow, (source.pivot.y + 1f) / oh);
            Sprite outline = Sprite.Create(outTex, new Rect(0f, 0f, ow, oh), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            outline.name = outTex.name;
            Cache[source] = outline;
            return outline;
        }

        private static bool IsSolid(Color[] px, int w, int h, int x, int y)
        {
            return x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a > 0.1f;
        }
    }
}
