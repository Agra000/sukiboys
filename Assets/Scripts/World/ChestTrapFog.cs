using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Localized purple smoke/fog cloud emitted from a trapped LootChest when opened.
    /// Reuses StormZone's purple fog palette and Resources/Zone/Fog texture without SpriteMask
    /// so it never interferes with StormZone's global safe-zone mask. Damages every living
    /// entity (Player & Bots) inside its radius until it dissipates.
    /// </summary>
    public class ChestTrapFog : MonoBehaviour
    {
        public const string DamageCause = "ChestTrap";
        public const float DefaultMaxRadius = 5.5f;
        public const float DefaultExpandDuration = 0.65f;
        public const float DefaultDuration = 8.0f;
        public const float DefaultFadeOutDuration = 1.5f;
        public const float DefaultDamagePerSecond = 4.5f;
        public const float DefaultHungerDrainPerSecond = 3.0f;
        public const int FogSortingOrder = StormZone.StormSortingOrder - 10;

        private const int SmokePuffCount = 12;

        private static readonly List<ChestTrapFog> Active = new List<ChestTrapFog>();
        private static Texture2D _cachedFogTexture;
        private static Sprite _cachedFogSprite;

        [SerializeField] private float maxRadius = DefaultMaxRadius;
        [SerializeField] private float expandDuration = DefaultExpandDuration;
        [SerializeField] private float totalDuration = DefaultDuration;
        [SerializeField] private float fadeOutDuration = DefaultFadeOutDuration;
        [SerializeField] private float damagePerSecond = DefaultDamagePerSecond;
        [SerializeField] private float hungerDrainPerSecond = DefaultHungerDrainPerSecond;
        [SerializeField] private Color fogColor = new Color(0.50f, 0.28f, 0.82f, 0.62f);
        [SerializeField] private Color secondaryFogColor = new Color(0.58f, 0.30f, 0.88f, 0.42f);
        [SerializeField] private Color edgeColor = new Color(0.78f, 0.52f, 1f, 0.68f);

        private Transform _diskATransform;
        private SpriteRenderer _diskARenderer;
        private Transform _diskBTransform;
        private SpriteRenderer _diskBRenderer;
        private Transform _ringTransform;
        private SpriteRenderer _ringRenderer;
        private readonly List<SmokePuff> _puffs = new List<SmokePuff>(SmokePuffCount);

        private float _elapsed;
        private float _currentRadius;
        private bool _expired;
        private bool _built;

        private class SmokePuff
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Angle;
            public float Phase;
            public float Speed;
            public float MaxDistanceRatio;
            public float BaseScale;
        }

        public static IReadOnlyList<ChestTrapFog> ActiveFogs
        {
            get
            {
                Active.RemoveAll(f => f == null || f._expired);
                return Active;
            }
        }

        public float MaxRadius => maxRadius;
        public float CurrentRadius => _currentRadius;
        public float TotalDuration => totalDuration;
        public float Elapsed => _elapsed;
        public float RemainingTime => Mathf.Max(0f, totalDuration - _elapsed);
        public float DamagePerSecond => damagePerSecond;
        public float HungerDrainPerSecond => hungerDrainPerSecond;
        public bool IsExpired => _expired;
        public int SmokePuffVisualCount => _puffs.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Active.Clear();
            _cachedFogSprite = null;
            _cachedFogTexture = null;
        }

        public static ChestTrapFog Spawn(
            Vector2 position,
            float radius = DefaultMaxRadius,
            float duration = DefaultDuration,
            float dps = DefaultDamagePerSecond,
            Transform parent = null,
            float hungerDps = DefaultHungerDrainPerSecond)
        {
            GameObject go = new GameObject("ChestTrapFog");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);

            ChestTrapFog fog = go.AddComponent<ChestTrapFog>();
            fog.Configure(radius, duration, dps, hungerDps);
            return fog;
        }

        public static bool IsPointInAnyFog(Vector2 point, float margin = 0f)
        {
            IReadOnlyList<ChestTrapFog> fogs = ActiveFogs;
            for (int i = 0; i < fogs.Count; i++)
            {
                if (fogs[i].ContainsPoint(point, margin))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool TryGetEscapeDirection(Vector2 point, out Vector2 escapeDir, float margin = 0.5f)
        {
            IReadOnlyList<ChestTrapFog> fogs = ActiveFogs;
            Vector2 sum = Vector2.zero;
            int hits = 0;

            for (int i = 0; i < fogs.Count; i++)
            {
                ChestTrapFog fog = fogs[i];
                if (!fog.ContainsPoint(point, margin))
                {
                    continue;
                }

                Vector2 diff = point - (Vector2)fog.transform.position;
                Vector2 dir = diff.sqrMagnitude > 0.0001f ? diff.normalized : Vector2.right;
                sum += dir;
                hits++;
            }

            if (hits > 0)
            {
                escapeDir = sum.sqrMagnitude > 0.0001f ? sum.normalized : Vector2.right;
                return true;
            }

            escapeDir = Vector2.zero;
            return false;
        }

        private void Awake()
        {
            Register();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        private void Register()
        {
            if (!_expired && !Active.Contains(this))
            {
                Active.Add(this);
            }
        }

        public void Configure(float radius, float duration, float dps, float hungerDps = DefaultHungerDrainPerSecond)
        {
            maxRadius = Mathf.Max(0.8f, radius);
            totalDuration = Mathf.Max(0.5f, duration);
            damagePerSecond = Mathf.Max(0f, dps);
            hungerDrainPerSecond = Mathf.Max(0f, hungerDps);
            fadeOutDuration = Mathf.Min(DefaultFadeOutDuration, totalDuration * 0.4f);
            expandDuration = Mathf.Min(DefaultExpandDuration, totalDuration * 0.35f);
            _elapsed = 0f;
            _expired = false;
            _currentRadius = Mathf.Min(0.4f, maxRadius);
            Register();
            BuildVisuals();
            RefreshVisuals();
        }

        public bool ContainsPoint(Vector2 point, float margin = 0f)
        {
            if (_expired)
            {
                return false;
            }
            float r = _currentRadius + margin;
            return ((Vector2)transform.position - point).sqrMagnitude <= r * r;
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances expansion, smoke animation, dissipation, and entity damage. Public for EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (_expired || deltaTime <= 0f)
            {
                return;
            }

            if (!GameplayState.IsActive)
            {
                return;
            }

            _elapsed += deltaTime;
            float expandT = expandDuration > 0.001f ? Mathf.Clamp01(_elapsed / expandDuration) : 1f;
            float eased = 1f - (1f - expandT) * (1f - expandT); // ease-out burst from chest
            _currentRadius = Mathf.Lerp(Mathf.Min(0.4f, maxRadius), maxRadius, eased);

            if (_elapsed >= totalDuration)
            {
                _expired = true;
                Active.Remove(this);
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            DamageEntitiesInside(deltaTime);
            RefreshVisuals();
        }

        private void DamageEntitiesInside(float deltaTime)
        {
            float damage = damagePerSecond * deltaTime;
            float hungerDrain = hungerDrainPerSecond * deltaTime;
            if (damage <= 0f && hungerDrain <= 0f)
            {
                return;
            }

            Vector2 center = transform.position;
            float rSq = _currentRadius * _currentRadius;

            MatchController match = MatchController.Instance;
            if (match != null && match.Combatants != null && match.Combatants.Count > 0)
            {
                IReadOnlyList<HealthSystem> combatants = match.Combatants;
                for (int i = 0; i < combatants.Count; i++)
                {
                    HealthSystem h = combatants[i];
                    if (h != null && !h.IsDead && ((Vector2)h.transform.position - center).sqrMagnitude <= rSq)
                    {
                        ApplyFogTickToEntity(h, damage, hungerDrain);
                    }
                }
                return;
            }

            // Fallback for isolated scenes or EditMode tests without a MatchController.
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, _currentRadius, GameLayers.CombatantMask);
            HashSet<HealthSystem> damaged = null;
            for (int i = 0; i < hits.Length; i++)
            {
                HealthSystem h = Projectile.FindHealth(hits[i]);
                if (h == null || h.IsDead)
                {
                    continue;
                }
                if (damaged == null)
                {
                    damaged = new HashSet<HealthSystem>();
                }
                if (damaged.Add(h))
                {
                    ApplyFogTickToEntity(h, damage, hungerDrain);
                }
            }
        }

        private static void ApplyFogTickToEntity(HealthSystem health, float damage, float hungerDrain)
        {
            if (hungerDrain > 0f)
            {
                HungerSystem hunger = health.GetComponent<HungerSystem>();
                if (hunger != null)
                {
                    hunger.Spend(hungerDrain);
                }
            }
            if (damage > 0f)
            {
                health.TakeDamage(damage, null, DamageCause, false);
            }
        }

        // ---------------------------------------------------------------- Visuals

        private void BuildVisuals()
        {
            if (_built)
            {
                return;
            }

            Sprite cloudSprite = GetOrCreateCircularFogSprite();

            GameObject diskA = new GameObject("FogDiskPrimary");
            diskA.transform.SetParent(transform, false);
            _diskATransform = diskA.transform;
            _diskARenderer = CreateFogRenderer(diskA, cloudSprite, fogColor, FogSortingOrder);

            GameObject diskB = new GameObject("FogDiskSwirl");
            diskB.transform.SetParent(transform, false);
            _diskBTransform = diskB.transform;
            _diskBRenderer = CreateFogRenderer(diskB, cloudSprite, secondaryFogColor, FogSortingOrder + 1);

            GameObject ringGo = new GameObject("TrapEdgeRing");
            ringGo.transform.SetParent(transform, false);
            _ringTransform = ringGo.transform;
            _ringRenderer = SampleSpriteFactory.ConfigureRenderer(ringGo, SampleShapeType.Ring, edgeColor, FogSortingOrder + 3);
            _ringRenderer.maskInteraction = SpriteMaskInteraction.None;

            // Billowing purple smoke puffs pouring out from inside the chest opening.
            _puffs.Clear();
            for (int i = 0; i < SmokePuffCount; i++)
            {
                GameObject puffGo = new GameObject($"SmokePuff_{i}");
                puffGo.transform.SetParent(transform, false);
                SpriteRenderer sr = CreateFogRenderer(puffGo, cloudSprite, fogColor, FogSortingOrder + 2);

                _puffs.Add(new SmokePuff
                {
                    Transform = puffGo.transform,
                    Renderer = sr,
                    Angle = (i / (float)SmokePuffCount) * Mathf.PI * 2f + (i % 2) * 0.25f,
                    Phase = i / (float)SmokePuffCount,
                    Speed = 0.65f + (i % 3) * 0.16f,
                    MaxDistanceRatio = 0.62f + (i % 3) * 0.14f,
                    BaseScale = 0.85f + (i % 4) * 0.18f
                });
            }

            _built = true;
        }

        private static SpriteRenderer CreateFogRenderer(GameObject go, Sprite sprite, Color color, int order)
        {
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
            sr.maskInteraction = SpriteMaskInteraction.None;
            return sr;
        }

        private void RefreshVisuals()
        {
            if (!_built)
            {
                return;
            }

            float fadeAlpha = 1f;
            float fadeStart = Mathf.Max(0f, totalDuration - fadeOutDuration);
            if (fadeOutDuration > 0.001f && _elapsed > fadeStart)
            {
                fadeAlpha = Mathf.Clamp01(1f - (_elapsed - fadeStart) / fadeOutDuration);
            }

            float pulse = 0.92f + 0.08f * Mathf.Sin(_elapsed * 4.5f);
            float diameter = _currentRadius * 2f;

            if (_diskATransform != null && _diskARenderer != null)
            {
                _diskATransform.localScale = new Vector3(diameter * 1.04f, diameter * 1.04f, 1f);
                _diskATransform.localRotation = Quaternion.Euler(0f, 0f, _elapsed * 14f);
                Color c = fogColor;
                c.a = fogColor.a * fadeAlpha;
                _diskARenderer.color = c;
            }

            if (_diskBTransform != null && _diskBRenderer != null)
            {
                _diskBTransform.localScale = new Vector3(diameter * 0.88f * pulse, diameter * 0.88f * pulse, 1f);
                _diskBTransform.localRotation = Quaternion.Euler(0f, 0f, -_elapsed * 22f);
                Color c = secondaryFogColor;
                c.a = secondaryFogColor.a * fadeAlpha;
                _diskBRenderer.color = c;
            }

            if (_ringTransform != null && _ringRenderer != null)
            {
                _ringTransform.localScale = new Vector3(diameter, diameter, 1f);
                Color rc = edgeColor;
                rc.a = edgeColor.a * fadeAlpha * (0.78f + 0.22f * Mathf.Sin(_elapsed * 5f));
                _ringRenderer.color = rc;
            }

            for (int i = 0; i < _puffs.Count; i++)
            {
                SmokePuff puff = _puffs[i];
                if (puff.Transform == null || puff.Renderer == null)
                {
                    continue;
                }

                float cycle = Mathf.Repeat(_elapsed * puff.Speed + puff.Phase, 1f);
                float dist = Mathf.Lerp(0.12f, _currentRadius * puff.MaxDistanceRatio, cycle);
                float angle = puff.Angle + _elapsed * 0.35f;
                // Slight upward lift (+Y) so smoke visually billows out of the chest opening.
                float liftY = cycle * 0.55f;
                puff.Transform.localPosition = new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist + liftY, 0f);

                float scale = puff.BaseScale * Mathf.Lerp(0.45f, 1.45f, cycle) * (_currentRadius / DefaultMaxRadius);
                puff.Transform.localScale = new Vector3(scale, scale, 1f);

                float puffAlpha = Mathf.Sin(cycle * Mathf.PI) * 0.72f * fadeAlpha;
                Color pc = Color.Lerp(fogColor, edgeColor, 0.35f);
                pc.a = puffAlpha;
                puff.Renderer.color = pc;
            }
        }

        /// <summary>
        /// Builds a cached 1-unit circular fog cloud sprite by tiling StormZone's FogFillRect
        /// inside a soft, organic feathered circle. Avoids SpriteMask entirely so it cannot clash with StormZone.
        /// </summary>
        private static Sprite GetOrCreateCircularFogSprite()
        {
            if (_cachedFogSprite != null)
            {
                return _cachedFogSprite;
            }

            Texture2D source = Resources.Load<Texture2D>(StormZone.FogResourcePath);
            if (source == null || !source.isReadable)
            {
                return SampleSpriteFactory.GetSprite(SampleShapeType.SoftGlow);
            }

            Rect rect = StormZone.FogFillRect;
            int tileX = Mathf.Clamp(Mathf.RoundToInt(rect.x), 0, source.width - 1);
            int tileY = Mathf.Clamp(Mathf.RoundToInt(rect.y), 0, source.height - 1);
            int tileW = Mathf.Clamp(Mathf.RoundToInt(rect.width), 1, source.width - tileX);
            int tileH = Mathf.Clamp(Mathf.RoundToInt(rect.height), 1, source.height - tileY);
            Color[] tilePixels = source.GetPixels(tileX, tileY, tileW, tileH);

            const int size = 96;
            _cachedFogTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ChestTrapFogCloudTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float outerRadius = half - 1f;

            for (int y = 0; y < size; y++)
            {
                int sy = y % tileH;
                for (int x = 0; x < size; x++)
                {
                    int sx = x % tileW;
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    // Subtle organic cloud wobble around the rim.
                    float wobble = 1f + 0.06f * Mathf.Sin(angle * 5f) + 0.04f * Mathf.Cos(angle * 8f);
                    float normalized = dist / (outerRadius * wobble);

                    if (normalized >= 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Dense core with smooth feathered cloud rim.
                    float edgeFade = 1f - Mathf.SmoothStep(0.58f, 1.0f, normalized);
                    Color srcCol = tilePixels[sy * tileW + sx];
                    pixels[y * size + x] = new Color(srcCol.r, srcCol.g, srcCol.b, srcCol.a * edgeFade);
                }
            }

            _cachedFogTexture.SetPixels(pixels);
            _cachedFogTexture.Apply(false, true);
            _cachedFogSprite = Sprite.Create(_cachedFogTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _cachedFogSprite.name = "ChestTrapFogCloud";
            return _cachedFogSprite;
        }
    }
}
