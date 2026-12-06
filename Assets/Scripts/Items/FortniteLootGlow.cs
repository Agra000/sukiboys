using Sukiboys.Core;
using Sukiboys.UI;
using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>
    /// Fortnite-style glowing loot presentation: vertical gradient light beam,
    /// pulsing ground aura, and rising light sparkles colored by item rarity.
    /// The beam and sparkles use Ninja Adventure art (Raylight, Spark) when it is present.
    /// </summary>
    public class FortniteLootGlow : MonoBehaviour
    {
        public static readonly Color UncommonGreen = new Color(0.23f, 0.89f, 0.45f, 1f);
        public static readonly Color RareBlue = new Color(0.22f, 0.71f, 1.00f, 1f);
        public static readonly Color EpicPurple = new Color(0.77f, 0.42f, 0.94f, 1f);
        public static readonly Color LegendaryGold = new Color(1.00f, 0.83f, 0.16f, 1f);

        [SerializeField] private Color glowColor = new Color(0.23f, 0.89f, 0.45f, 1f);
        [SerializeField] private float beamHeight = 2.15f;
        [SerializeField] private float beamBaseWidth = 0.56f;
        [SerializeField] private float beamTopWidth = 0.22f;
        [SerializeField] private float pulseSpeed = 3.0f;
        [SerializeField] private int sparkleCount = 4;

        private Mesh _beamMesh;
        private MeshFilter _beamFilter;
        private MeshRenderer _beamRenderer;
        private SpriteRenderer _beamSprite;
        private Sprite[] _sparkFrames;
        private SpriteRenderer _auraRenderer;
        private Transform[] _sparkles;
        private SpriteRenderer[] _sparkleRenderers;
        private float[] _sparklePhases;
        private float[] _sparkleXOffsets;
        private float _phaseOffset;
        private bool _built;

        public Color GlowColor => glowColor;

        private void OnDestroy()
        {
            if (_beamMesh != null)
            {
                if (Application.isPlaying) Destroy(_beamMesh);
                else DestroyImmediate(_beamMesh);
            }
        }

        public static Color GetRarityColor(ItemData item)
        {
            if (item == null)
            {
                return UncommonGreen;
            }
            if (item is WeaponData weapon)
            {
                return weapon.legendary ? LegendaryGold : EpicPurple;
            }
            if (item is FoodData food)
            {
                if (food.healthRestore >= 35f || food.itemId.Contains("meat"))
                {
                    return EpicPurple;
                }
                if (food.healthRestore >= 22f || food.itemId.Contains("apple"))
                {
                    return RareBlue;
                }
            }
            return UncommonGreen;
        }

        public void Configure(ItemData item)
        {
            Configure(GetRarityColor(item));
        }

        public void Configure(Color color)
        {
            glowColor = color;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            BuildVisuals();
            UpdateColors(0.5f);
        }

        private void BuildVisuals()
        {
            if (!_built)
            {
                // Ground radial aura
                Transform auraT = FindOrCreateChild("GroundAura");
                auraT.localPosition = new Vector3(0f, -0.05f, 0f);
                auraT.localScale = new Vector3(1.55f, 1.05f, 1f);
                _auraRenderer = SampleSpriteFactory.ConfigureRenderer(
                    auraT.gameObject,
                    SampleShapeType.SoftGlow,
                    new Color(glowColor.r, glowColor.g, glowColor.b, 0.55f),
                    SortingOrders.LootRing - 1
                );

                Transform beamT = FindOrCreateChild("LightBeam");
                beamT.localPosition = new Vector3(0f, -0.04f, 0f);
                _sparkFrames = NinjaSkin.SparkFrames;
                Sprite beamArt = NinjaSkin.LightBeam;
                if (beamArt != null)
                {
                    // Raylight's beam leans right; its foot sits left of the sprite's centre, so shift it back over the item.
                    float scale = beamHeight / beamArt.bounds.size.y;
                    beamT.localScale = new Vector3(scale, scale, 1f);
                    beamT.localPosition = new Vector3(1.4f * scale, -0.04f, 0f);
                    _beamSprite = SampleSpriteFactory.ConfigureRenderer(beamT.gameObject, SampleShapeType.Square, glowColor, SortingOrders.LootItem + 2);
                    _beamSprite.sprite = beamArt;
                }
                else
                {
                // Vertical gradient beam quad (clockwise winding facing -Z camera)
                _beamFilter = beamT.GetComponent<MeshFilter>();
                if (_beamFilter == null) _beamFilter = beamT.gameObject.AddComponent<MeshFilter>();
                _beamRenderer = beamT.GetComponent<MeshRenderer>();
                if (_beamRenderer == null) _beamRenderer = beamT.gameObject.AddComponent<MeshRenderer>();

                _beamMesh = new Mesh { name = "FortniteLootBeamMesh" };
                _beamMesh.MarkDynamic();
                _beamMesh.vertices = BuildBeamVertices(1f);
                _beamMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _beamMesh.colors = BuildBeamColors(1f);
                _beamFilter.sharedMesh = _beamMesh;

                _beamRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
                _beamRenderer.sortingOrder = SortingOrders.LootItem + 2;
                _beamRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _beamRenderer.receiveShadows = false;
                }

                // Rising sparkles
                Transform sparkleRoot = FindOrCreateChild("Sparkles");
                _sparkles = new Transform[sparkleCount];
                _sparkleRenderers = new SpriteRenderer[sparkleCount];
                _sparklePhases = new float[sparkleCount];
                _sparkleXOffsets = new float[sparkleCount];

                for (int i = 0; i < sparkleCount; i++)
                {
                    Transform sp = FindOrCreateChild($"Sparkle_{i}", sparkleRoot);
                    sp.localScale = _sparkFrames.Length > 0 ? new Vector3(0.3f, 0.3f, 1f) : new Vector3(0.11f, 0.11f, 1f);
                    _sparkles[i] = sp;
                    _sparkleRenderers[i] = SampleSpriteFactory.ConfigureRenderer(
                        sp.gameObject,
                        SampleShapeType.Diamond,
                        Color.white,
                        SortingOrders.LootItem + 3
                    );
                    _sparklePhases[i] = i / (float)Mathf.Max(1, sparkleCount);
                    _sparkleXOffsets[i] = Mathf.Lerp(-0.22f, 0.22f, (i + 0.5f) / sparkleCount);
                }

                _built = true;
            }
        }

        private void Update()
        {
            if (!_built)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + _phaseOffset);
            UpdateColors(pulse);

            if (_auraRenderer != null)
            {
                float s = Mathf.Lerp(1.35f, 1.72f, pulse);
                _auraRenderer.transform.localScale = new Vector3(s, s * 0.68f, 1f);
            }

            if (_beamMesh != null)
            {
                float widthScale = Mathf.Lerp(0.90f, 1.12f, pulse);
                _beamMesh.vertices = BuildBeamVertices(widthScale);
            }

            if (_sparkles != null)
            {
                for (int i = 0; i < _sparkles.Length; i++)
                {
                    if (_sparkles[i] == null) continue;
                    float cycle = Mathf.Repeat(Time.time * 0.65f + _sparklePhases[i], 1f);
                    float y = Mathf.Lerp(0.05f, beamHeight * 0.85f, cycle);
                    float x = _sparkleXOffsets[i] + Mathf.Sin(Time.time * 2.5f + i) * 0.05f;
                    _sparkles[i].localPosition = new Vector3(x, y, 0f);

                    float alpha = Mathf.Sin(cycle * Mathf.PI) * 0.9f;
                    Color sc = Color.Lerp(glowColor, Color.white, 0.6f);
                    sc.a = alpha;
                    _sparkleRenderers[i].color = sc;
                    if (_sparkFrames.Length > 0)
                    {
                        _sparkleRenderers[i].sprite = _sparkFrames[Mathf.Min((int)(cycle * _sparkFrames.Length), _sparkFrames.Length - 1)];
                    }
                }
            }
        }

        private void UpdateColors(float pulse)
        {
            if (_auraRenderer != null)
            {
                Color a = glowColor;
                a.a = Mathf.Lerp(0.40f, 0.68f, pulse);
                _auraRenderer.color = a;
            }

            if (_beamMesh != null)
            {
                _beamMesh.colors = BuildBeamColors(Mathf.Lerp(0.85f, 1.15f, pulse));
            }
            if (_beamSprite != null)
            {
                Color b = Color.Lerp(glowColor, Color.white, 0.25f);
                b.a = Mathf.Lerp(0.45f, 0.75f, pulse);
                _beamSprite.color = b;
            }
        }

        private Vector3[] BuildBeamVertices(float widthMult)
        {
            float baseHalf = beamBaseWidth * 0.5f * widthMult;
            float topHalf = beamTopWidth * 0.5f * widthMult;
            return new[]
            {
                new Vector3(-baseHalf, 0f, 0f),
                new Vector3(baseHalf, 0f, 0f),
                new Vector3(topHalf, beamHeight, 0f),
                new Vector3(-topHalf, beamHeight, 0f)
            };
        }

        private Color[] BuildBeamColors(float alphaMult)
        {
            Color bottom = Color.Lerp(glowColor, Color.white, 0.25f);
            bottom.a = Mathf.Clamp01(0.62f * alphaMult);

            Color top = glowColor;
            top.a = 0f;

            return new[] { bottom, bottom, top, top };
        }

        private Transform FindOrCreateChild(string childName, Transform parent = null)
        {
            Transform targetParent = parent != null ? parent : transform;
            Transform existing = targetParent.Find(childName);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(childName);
            go.transform.SetParent(targetParent, false);
            return go.transform;
        }
    }
}
