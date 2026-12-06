using System;
using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// PUBG/Fortnite-style shrinking safe zone. Starts when the grace period ends, then runs through
    /// phases (wait, then shrink toward a random smaller circle inside the current one). Everyone
    /// outside the current circle takes damage. Outside is covered with OuBa's CC0 fog tile, tinted.
    /// </summary>
    public class StormZone : MonoBehaviour
    {
        [Serializable]
        public struct Phase
        {
            public float waitSeconds;
            public float shrinkSeconds;
            public float endRadius;
            public float damagePerSecond;

            public Phase(float wait, float shrink, float radius, float dps)
            {
                waitSeconds = wait;
                shrinkSeconds = shrink;
                endRadius = radius;
                damagePerSecond = dps;
            }
        }

        public const string DamageCause = "Storm";
        public const string FogResourcePath = "Zone/Fog";
        // Bottom-left solid fog tile of the OuBa sheet (135x237, 16px tiles + 1px gaps; Unity rects start bottom-left).
        public static readonly Rect FogFillRect = new Rect(0f, 17f, 16f, 16f);
        public const float FogPixelsPerUnit = 8f; // each 16px tile covers 2 world units
        public const int StormSortingOrder = 5500; // above y-sorted characters (max ~4920), below world UI (6000)
        private const int CircleSegments = 128;

        [SerializeField] private Phase[] phases = DefaultPhases();
        [SerializeField] private Color fogColor = new Color(0.50f, 0.28f, 0.82f, 0.55f);
        [SerializeField] private Color edgeColor = new Color(0.78f, 0.52f, 1f, 0.95f);
        [SerializeField] private Color nextEdgeColor = new Color(1f, 1f, 1f, 0.70f);
        [SerializeField] private float fogDriftSpeed = 0.35f;

        private Vector2 _arenaSize = new Vector2(192f, 192f);
        private System.Random _rng = new System.Random();

        private Vector2 _center;
        private float _radius;
        private Vector2 _phaseStartCenter;
        private float _phaseStartRadius;
        private Vector2 _nextCenter;
        private float _nextRadius;
        private int _phaseIndex = -1;
        private float _phaseTime;
        private bool _running;
        private MatchController _boundMatch;

        private SpriteRenderer _fogRenderer;
        private Transform _maskTransform;
        private LineRenderer _edgeLine;
        private LineRenderer _nextEdgeLine;
        private Sprite _fogSprite;
        private Sprite _maskSprite;
        private Texture2D _maskTexture;
        private readonly Vector3[] _linePoints = new Vector3[CircleSegments];

        public static StormZone Instance { get; private set; }

        public bool IsRunning => _running;
        public bool IsFinished => _running && _phaseIndex >= phases.Length;
        public bool IsShrinking => _running && !IsFinished && _phaseTime >= phases[_phaseIndex].waitSeconds;
        public int PhaseIndex => _phaseIndex;
        public int PhaseCount => phases.Length;
        public Vector2 Center => _center;
        public float Radius => _radius;
        public Vector2 NextCenter => _nextCenter;
        public float NextRadius => _nextRadius;

        /// <summary>Seconds until the current wait or shrink step ends (0 once the final circle has closed).</summary>
        public float StepTimeRemaining
        {
            get
            {
                if (!_running || IsFinished) return 0f;
                Phase p = phases[_phaseIndex];
                return _phaseTime < p.waitSeconds
                    ? p.waitSeconds - _phaseTime
                    : p.waitSeconds + p.shrinkSeconds - _phaseTime;
            }
        }

        public float CurrentDamagePerSecond
        {
            get
            {
                if (!_running || phases.Length == 0) return 0f;
                return phases[Mathf.Min(_phaseIndex, phases.Length - 1)].damagePerSecond;
            }
        }

        public static Phase[] DefaultPhases()
        {
            return new[]
            {
                new Phase(60f, 45f, 90f, 2f),
                new Phase(45f, 35f, 55f, 4f),
                new Phase(40f, 30f, 30f, 7f),
                new Phase(30f, 25f, 14f, 12f),
                new Phase(20f, 20f, 0f, 20f)
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_boundMatch != null) _boundMatch.OnGracePeriodEnded -= Begin;
            if (Instance == this) Instance = null;
            DestroyOwned(_fogSprite);
            DestroyOwned(_maskSprite);
            DestroyOwned(_maskTexture);
        }

        /// <summary>Sets the arena (centered on the origin) and optional phases/seed, and builds the visuals.</summary>
        public void Configure(Vector2 arenaSize, Phase[] customPhases = null, int? seed = null)
        {
            Instance = this;
            _arenaSize = new Vector2(Mathf.Max(10f, arenaSize.x), Mathf.Max(10f, arenaSize.y));
            if (customPhases != null) phases = customPhases;
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            _running = false;
            _phaseIndex = -1;
            _center = Vector2.zero;
            _radius = _arenaSize.magnitude * 0.5f; // covers the corners
            _nextCenter = _center;
            _nextRadius = _radius;
            BuildVisuals();
            RefreshVisuals();
        }

        /// <summary>Starts the zone automatically when the match's grace period ends.</summary>
        public void Bind(MatchController match)
        {
            if (_boundMatch != null) _boundMatch.OnGracePeriodEnded -= Begin;
            _boundMatch = match;
            if (match == null) return;
            if (match.IsInPreMatchCountdown || match.IsInGracePeriod) match.OnGracePeriodEnded += Begin;
            else Begin();
        }

        public void Begin()
        {
            if (_running || phases.Length == 0) return;
            _running = true;
            StartPhase(0);
        }

        public bool IsInside(Vector2 position, float margin = 0f)
        {
            float r = Mathf.Max(0f, _radius - margin);
            return !_running || (position - _center).sqrMagnitude <= r * r;
        }

        public bool IsInsideNext(Vector2 position, float margin = 0f)
        {
            float r = Mathf.Max(0f, _nextRadius - margin);
            return !_running || (position - _nextCenter).sqrMagnitude <= r * r;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void LateUpdate()
        {
            RefreshVisuals();
        }

        /// <summary>Advances the zone and damages everyone outside it. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (!_running || !GameplayState.IsActive || deltaTime <= 0f)
            {
                return;
            }

            if (!IsFinished)
            {
                _phaseTime += deltaTime;
                Phase p = phases[_phaseIndex];
                if (_phaseTime >= p.waitSeconds)
                {
                    float t = p.shrinkSeconds > 0f ? Mathf.Clamp01((_phaseTime - p.waitSeconds) / p.shrinkSeconds) : 1f;
                    _center = Vector2.Lerp(_phaseStartCenter, _nextCenter, t);
                    _radius = Mathf.Lerp(_phaseStartRadius, _nextRadius, t);
                    if (t >= 1f)
                    {
                        StartPhase(_phaseIndex + 1);
                    }
                }
            }

            MatchController match = MatchController.Instance;
            if (match != null)
            {
                DamageOutside(match.Combatants, deltaTime);
            }
        }

        /// <summary>Applies storm damage to every living combatant outside the current circle.</summary>
        public void DamageOutside(IReadOnlyList<HealthSystem> combatants, float deltaTime)
        {
            if (!_running || combatants == null) return;
            float damage = CurrentDamagePerSecond * deltaTime;
            if (damage <= 0f) return;

            for (int i = 0; i < combatants.Count; i++)
            {
                HealthSystem h = combatants[i];
                if (h != null && !h.IsDead && !IsInside(h.transform.position))
                {
                    h.TakeDamage(damage, null, DamageCause, false);
                }
            }
        }

        private void StartPhase(int index)
        {
            _phaseIndex = index;
            _phaseTime = 0f;
            _phaseStartCenter = _center;
            _phaseStartRadius = _radius;
            if (index < phases.Length)
            {
                _nextRadius = Mathf.Max(0f, phases[index].endRadius);
                _nextCenter = PickNextCenter(_center, _radius, _nextRadius);
            }
        }

        /// <summary>Random center so the next circle sits fully inside the current one, with at least half of it on the map.</summary>
        private Vector2 PickNextCenter(Vector2 center, float radius, float nextRadius)
        {
            float maxOffset = Mathf.Max(0f, radius - nextRadius);
            Vector2 half = _arenaSize * 0.5f;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                float dist = (float)Math.Sqrt(_rng.NextDouble()) * maxOffset;
                Vector2 c = center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * dist;
                if (Mathf.Abs(c.x) + nextRadius * 0.5f <= half.x && Mathf.Abs(c.y) + nextRadius * 0.5f <= half.y)
                {
                    return c;
                }
            }
            return center;
        }

        // ---------------------------------------------------------------- Visuals

        private void BuildVisuals()
        {
            if (_fogRenderer != null) return;

            // Fog tiled over the whole arena, hidden inside the safe circle by an inverted sprite mask.
            GameObject fogGo = new GameObject("StormFog");
            fogGo.transform.SetParent(transform, false);
            _fogRenderer = fogGo.AddComponent<SpriteRenderer>();
            Texture2D fogTex = Resources.Load<Texture2D>(FogResourcePath);
            if (fogTex != null)
            {
                _fogSprite = Sprite.Create(fogTex, FogFillRect, new Vector2(0.5f, 0.5f), FogPixelsPerUnit, 0, SpriteMeshType.FullRect);
                _fogSprite.name = "StormFogTile";
                _fogRenderer.sprite = _fogSprite;
                _fogRenderer.drawMode = SpriteDrawMode.Tiled;
                float tile = FogFillRect.width / FogPixelsPerUnit;
                // Whole tiles plus margin so drifting by up to one tile never shows an edge.
                _fogRenderer.size = new Vector2(
                    Mathf.Ceil((_arenaSize.x + 32f) / tile) * tile,
                    Mathf.Ceil((_arenaSize.y + 32f) / tile) * tile);
            }
            else
            {
                Debug.LogWarning($"[Sukiboys] Fog sprite 'Resources/{FogResourcePath}' is missing; the storm will only show its edge ring.");
            }
            _fogRenderer.color = fogColor;
            _fogRenderer.sortingOrder = StormSortingOrder;
            _fogRenderer.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

            GameObject maskGo = new GameObject("SafeZoneMask");
            maskGo.transform.SetParent(transform, false);
            SpriteMask mask = maskGo.AddComponent<SpriteMask>();
            _maskSprite = CreateUnitCircleMaskSprite();
            mask.sprite = _maskSprite;
            _maskTransform = maskGo.transform;

            _edgeLine = CreateCircleLine("StormEdge", edgeColor, 0.35f, StormSortingOrder + 1);
            _nextEdgeLine = CreateCircleLine("NextZoneEdge", nextEdgeColor, 0.18f, StormSortingOrder + 1);
        }

        /// <summary>
        /// 1-unit circle for the mask, drawn into a code-made alpha texture. Bilinear filtering plus the
        /// mask's alpha cutoff keeps the edge a smooth curve even when scaled to 100+ units.
        /// </summary>
        private Sprite CreateUnitCircleMaskSprite()
        {
            const int size = 256;
            _maskTexture = new Texture2D(size, size, TextureFormat.Alpha8, false)
            {
                name = "StormSafeCircleTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float r = c - 1f; // 1px transparent border so the edge fades to zero
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f); // 1px anti-aliased rim
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            _maskTexture.SetPixels32(pixels);
            _maskTexture.Apply(false, true);
            Sprite sprite = Sprite.Create(_maskTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            sprite.name = "StormSafeCircle";
            return sprite;
        }

        private LineRenderer CreateCircleLine(string name, Color color, float width, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = CircleSegments;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
            line.sortingOrder = order;
            line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void RefreshVisuals()
        {
            if (_fogRenderer == null) return;

            bool show = _running;
            _fogRenderer.enabled = show && _fogSprite != null;
            if (_maskTransform != null)
            {
                _maskTransform.gameObject.SetActive(show);
                _maskTransform.position = new Vector3(_center.x, _center.y, 0f);
                _maskTransform.localScale = new Vector3(_radius * 2f, _radius * 2f, 1f);
            }

            if (_fogRenderer.enabled && Application.isPlaying)
            {
                float tile = FogFillRect.width / FogPixelsPerUnit;
                float drift = Time.time * fogDriftSpeed;
                _fogRenderer.transform.localPosition = new Vector3(Mathf.Repeat(drift, tile), Mathf.Repeat(drift * 0.6f, tile), 0f);
            }

            SetCircle(_edgeLine, show && _radius > 0.01f, _center, _radius);
            SetCircle(_nextEdgeLine, show && !IsFinished && _nextRadius > 0.01f, _nextCenter, _nextRadius);
        }

        private void SetCircle(LineRenderer line, bool visible, Vector2 center, float radius)
        {
            if (line == null) return;
            line.enabled = visible;
            if (!visible) return;
            for (int i = 0; i < CircleSegments; i++)
            {
                float a = i * Mathf.PI * 2f / CircleSegments;
                _linePoints[i] = new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, 0f);
            }
            line.SetPositions(_linePoints);
        }

        private static void DestroyOwned(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
