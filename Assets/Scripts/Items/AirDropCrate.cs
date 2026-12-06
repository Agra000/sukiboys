using System;
using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.Core;
using Sukiboys.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.Items
{
    /// <summary>
    /// High-value Battle Royale Air Drop crate that parachutes into the arena with a golden-red beacon.
    /// Contains 1 random Legendary weapon, Arrows, and Cooked Meat. Openable with [E] by Player or by Bots.
    /// </summary>
    public class AirDropCrate : MonoBehaviour
    {
        public const float DefaultDescentDuration = 4.0f;
        public const float DefaultDescentHeight = 14.0f;
        private const int FlarePuffCount = 5;
        public const string SupplyCrateSpritePath = "AirDrop/SupplyCrate";

        private static readonly List<AirDropCrate> ActiveCrates = new List<AirDropCrate>();
        private static readonly Color CrateRedColor = new Color(0.82f, 0.16f, 0.16f, 1f);
        private static readonly Color CrateOpenColor = new Color(0.42f, 0.12f, 0.12f, 1f);
        private static readonly Color CrateSpriteOpenTint = new Color(0.55f, 0.55f, 0.55f, 1f);
        private static readonly Color CrateGoldTrim = new Color(1.00f, 0.84f, 0.22f, 1f);
        private static readonly Color ParachuteColor = new Color(0.97f, 0.94f, 0.85f, 0.96f);
        private static readonly Color BeaconGoldColor = new Color(1.00f, 0.78f, 0.18f, 0.55f);
        private static readonly Color FlareRedColor = new Color(1.00f, 0.32f, 0.22f, 0.70f);

        [Header("Air Drop Settings")]
        [SerializeField] private float descentDuration = DefaultDescentDuration;
        [SerializeField] private float descentHeight = DefaultDescentHeight;
        [SerializeField] private float ejectMinRadius = 1.25f;
        [SerializeField] private float ejectMaxRadius = 2.0f;
        [SerializeField] private float ejectArcHeight = 1.45f;
        [SerializeField] private float ejectDuration = 0.48f;

        private readonly List<ChestLootEntry> _contents = new List<ChestLootEntry>();
        private BoxCollider2D _collider;
        private Transform _visualRoot;
        private Transform _parachuteRoot;
        private Transform _shadowTransform;
        private SpriteRenderer _shadowRenderer;
        private Transform _landingRingTransform;
        private SpriteRenderer _landingRingRenderer;
        private SpriteRenderer _crateBodyRenderer;
        private SpriteRenderer _crateLidRenderer;
        private bool _usingCustomCrateSprite;
        private SpriteRenderer _highlightAura;
        private Transform _beaconRoot;
        private readonly List<FlarePuff> _flarePuffs = new List<FlarePuff>(FlarePuffCount);
        private readonly List<SpriteRenderer> _trailPuffs = new List<SpriteRenderer>();
        private Sprite[] _smokeFrames = new Sprite[0];
        private GameObject _promptIndicator;

        private int _dropId;
        private bool _isDescending;
        private float _descentElapsed;
        private bool _isOpen;
        private bool _hasSpawnedLoot;
        private float _bounceTimer;
        private float _beaconElapsed;
        private bool _built;

        private class FlarePuff
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Phase;
            public float DriftX;
        }

        public event Action<AirDropCrate> OnLanded;
        public event Action<AirDropCrate, GameObject> OnOpened;

        public int DropId => _dropId;
        public bool IsDescending => _isDescending;
        public bool IsLanded => !_isDescending;
        public bool IsOpen => _isOpen;
        public int ContentCount => _contents.Count;
        public bool PromptVisible => _promptIndicator != null && _promptIndicator.activeSelf;
        public string OpenedByName { get; private set; } = "";

        public static IReadOnlyList<AirDropCrate> All
        {
            get
            {
                ActiveCrates.RemoveAll(c => c == null);
                return ActiveCrates;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveCrates.Clear();
        }

        public static AirDropCrate Spawn(
            Vector2 landingPosition,
            int dropId,
            IEnumerable<ChestLootEntry> contents,
            float dropDescentDuration = DefaultDescentDuration,
            Transform parent = null)
        {
            GameObject go = new GameObject($"AirDropCrate_{dropId:00}");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(landingPosition.x, landingPosition.y, 0f);

            AirDropCrate crate = go.AddComponent<AirDropCrate>();
            crate.Initialize(dropId, contents, dropDescentDuration);
            return crate;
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
            ActiveCrates.Remove(this);
        }

        private void Register()
        {
            if (!ActiveCrates.Contains(this))
            {
                ActiveCrates.Add(this);
            }
        }

        public void Initialize(int dropId, IEnumerable<ChestLootEntry> contents, float dropDescentDuration = DefaultDescentDuration)
        {
            _dropId = dropId;
            descentDuration = Mathf.Max(0f, dropDescentDuration);
            _contents.Clear();
            if (contents != null)
            {
                foreach (ChestLootEntry entry in contents)
                {
                    if (entry.Item != null && entry.Count > 0)
                    {
                        _contents.Add(entry);
                    }
                }
            }

            _isOpen = false;
            _hasSpawnedLoot = false;
            OpenedByName = "";
            _descentElapsed = 0f;
            _isDescending = descentDuration > 0.01f;
            _bounceTimer = 0f;
            _beaconElapsed = 0f;

            EnsureStructure();
            ApplyDescentState();
        }

        public void SetPromptVisible(bool visible)
        {
            EnsureStructure();
            bool shouldShow = visible && IsLanded && !_isOpen;
            if (_promptIndicator != null && _promptIndicator.activeSelf != shouldShow)
            {
                _promptIndicator.SetActive(shouldShow);
            }
            if (_highlightAura != null)
            {
                Color c = _highlightAura.color;
                c.a = shouldShow ? 0.68f : (_isOpen ? 0f : 0.34f);
                _highlightAura.color = c;
            }
        }

        /// <summary>
        /// Opens the landed Air Drop crate and ejects all contained OP loot in parabolic arcs.
        /// Returns empty list if still descending or already opened.
        /// </summary>
        public List<LootPickup> TryOpen(GameObject opener = null)
        {
            EnsureStructure();
            List<LootPickup> spawned = new List<LootPickup>();
            if (_isDescending || _isOpen)
            {
                return spawned;
            }

            _isOpen = true;
            _bounceTimer = 0.28f;
            OpenedByName = FormatOpenerName(opener);
            SetPromptVisible(false);
            ApplyOpenVisualState();
            GameAudioManager.PlayChestOpen(transform.position);

            if (!_hasSpawnedLoot)
            {
                _hasSpawnedLoot = true;
                EjectLootItems(opener, spawned);
            }

            OnOpened?.Invoke(this, opener);
            return spawned;
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances parachute descent, landing bounce, beacon flare, and prompt bob. Public for EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_isDescending)
            {
                if (!GameplayState.IsActive)
                {
                    return;
                }

                _descentElapsed += deltaTime;
                if (_descentElapsed >= descentDuration)
                {
                    _isDescending = false;
                    _bounceTimer = 0.32f;
                    ApplyDescentState();
                    GameAudioManager.PlayChestOpen(transform.position);
                    OnLanded?.Invoke(this);
                }
                else
                {
                    ApplyDescentState();
                }
                return;
            }

            if (_bounceTimer > 0f && _visualRoot != null)
            {
                _bounceTimer = Mathf.Max(0f, _bounceTimer - deltaTime);
                float t = 1f - (_bounceTimer / 0.32f);
                float wave = Mathf.Sin(t * Mathf.PI);
                float sx = 1f + wave * 0.22f;
                float sy = 1f - wave * 0.14f + (t > 0.4f ? wave * 0.22f : 0f);
                _visualRoot.localScale = new Vector3(sx, sy, 1f);
                if (_bounceTimer <= 0f)
                {
                    _visualRoot.localScale = Vector3.one;
                }
            }

            if (!_isOpen && _beaconRoot != null && _beaconRoot.gameObject.activeSelf)
            {
                _beaconElapsed += deltaTime;
                UpdateFlarePuffs();
            }

            if (_promptIndicator != null && _promptIndicator.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.08f;
                _promptIndicator.transform.localPosition = new Vector3(0f, 1.85f + bob, 0f);
            }
        }

        // ---------------------------------------------------------------- Visuals

        private void EnsureStructure()
        {
            if (_built)
            {
                return;
            }

            gameObject.layer = GameLayers.Obstacle;

            _collider = GetComponent<BoxCollider2D>();
            if (_collider == null)
            {
                _collider = gameObject.AddComponent<BoxCollider2D>();
            }
            _collider.size = new Vector2(1.35f, 0.95f);
            _collider.offset = new Vector2(0f, 0.45f);
            _collider.isTrigger = false;

            // Ground shadow (grows as crate descends).
            _shadowTransform = FindOrCreateChild("Shadow");
            _shadowTransform.localPosition = new Vector3(0f, 0.06f, 0f);
            _shadowTransform.localScale = new Vector3(1.65f, 0.78f, 1f);
            _shadowRenderer = SampleSpriteFactory.ConfigureRenderer(
                _shadowTransform.gameObject,
                SampleShapeType.Circle,
                new Color(0f, 0f, 0f, 0.34f),
                SortingOrders.CharacterShadow
            );

            // Ground target landing ring (pulses while descending).
            _landingRingTransform = FindOrCreateChild("LandingRing");
            _landingRingTransform.localPosition = new Vector3(0f, 0.12f, 0f);
            _landingRingTransform.localScale = new Vector3(2.2f, 1.5f, 1f);
            _landingRingRenderer = SampleSpriteFactory.ConfigureRenderer(
                _landingRingTransform.gameObject,
                SampleShapeType.Ring,
                CrateGoldTrim,
                SortingOrders.LootRing
            );

            // Golden aura beneath landed crate.
            Transform auraT = FindOrCreateChild("CrateAura");
            auraT.localPosition = new Vector3(0f, 0.45f, 0f);
            auraT.localScale = new Vector3(2.35f, 1.65f, 1f);
            _highlightAura = SampleSpriteFactory.ConfigureRenderer(
                auraT.gameObject,
                SampleShapeType.SoftGlow,
                new Color(1f, 0.78f, 0.22f, 0.34f),
                SortingOrders.LootRing
            );

            // Visual crate root (moves vertically during parachute drop).
            _visualRoot = FindOrCreateChild("Visual");
            _visualRoot.localPosition = Vector3.zero;
            _visualRoot.localScale = Vector3.one;

            Sprite customCrateSprite = Resources.Load<Sprite>(SupplyCrateSpritePath);
            SpriteRenderer depthAnchorRenderer;
            if (customCrateSprite != null)
            {
                _usingCustomCrateSprite = true;
                Transform spriteGo = FindOrCreateChild("CrateSprite", _visualRoot);
                spriteGo.localPosition = new Vector3(0f, 0.62f, 0f);
                spriteGo.localScale = new Vector3(1.35f, 1.35f, 1f);
                SpriteRenderer sr = spriteGo.GetComponent<SpriteRenderer>();
                if (sr == null)
                {
                    sr = spriteGo.gameObject.AddComponent<SpriteRenderer>();
                }
                sr.sprite = customCrateSprite;
                sr.color = Color.white;
                sr.sortingOrder = SortingOrders.Character + 1;
                _crateBodyRenderer = sr;
                _crateLidRenderer = null;
                depthAnchorRenderer = sr;
            }
            else
            {
                _usingCustomCrateSprite = false;
                // Fallback procedural crate: outer gold rim + red reinforced body + cross straps + gold lid.
                Transform rim = FindOrCreateChild("GoldRim", _visualRoot);
                rim.localPosition = new Vector3(0f, 0.50f, 0f);
                rim.localScale = new Vector3(1.36f, 1.06f, 1f);
                depthAnchorRenderer = SampleSpriteFactory.ConfigureRenderer(rim.gameObject, SampleShapeType.Square, CrateGoldTrim, SortingOrders.Character);

                Transform body = FindOrCreateChild("Body", _visualRoot);
                body.localPosition = new Vector3(0f, 0.50f, 0f);
                body.localScale = new Vector3(1.20f, 0.90f, 1f);
                _crateBodyRenderer = SampleSpriteFactory.ConfigureRenderer(body.gameObject, SampleShapeType.Square, CrateRedColor, SortingOrders.Character + 1);

                Transform strapV = FindOrCreateChild("StrapV", _visualRoot);
                strapV.localPosition = new Vector3(0f, 0.50f, 0f);
                strapV.localScale = new Vector3(0.20f, 0.94f, 1f);
                SampleSpriteFactory.ConfigureRenderer(strapV.gameObject, SampleShapeType.Square, CrateGoldTrim, SortingOrders.Character + 2);

                Transform strapH = FindOrCreateChild("StrapH", _visualRoot);
                strapH.localPosition = new Vector3(0f, 0.50f, 0f);
                strapH.localScale = new Vector3(1.24f, 0.18f, 1f);
                SampleSpriteFactory.ConfigureRenderer(strapH.gameObject, SampleShapeType.Square, CrateGoldTrim, SortingOrders.Character + 2);

                Transform lid = FindOrCreateChild("Lid", _visualRoot);
                lid.localPosition = new Vector3(0f, 0.95f, 0f);
                lid.localScale = new Vector3(1.32f, 0.24f, 1f);
                _crateLidRenderer = SampleSpriteFactory.ConfigureRenderer(lid.gameObject, SampleShapeType.Square, new Color(0.92f, 0.22f, 0.18f, 1f), SortingOrders.Character + 3);

                Transform emblem = FindOrCreateChild("StarEmblem", _visualRoot);
                emblem.localPosition = new Vector3(0f, 0.50f, 0f);
                emblem.localScale = new Vector3(0.36f, 0.36f, 1f);
                SampleSpriteFactory.ConfigureRenderer(emblem.gameObject, SampleShapeType.Diamond, Color.white, SortingOrders.Character + 4);
            }

            // Parachute canopy & rigging lines (visible while descending). With the Ninja Adventure smoke art
            // (no CC0 parachute exists) the crate trails smoke instead.
            _parachuteRoot = FindOrCreateChild("Parachute", _visualRoot);
            _parachuteRoot.localPosition = new Vector3(0f, 1.05f, 0f);
            _smokeFrames = Sukiboys.UI.NinjaSkin.SmokeFrames;
            _trailPuffs.Clear();
            if (_smokeFrames.Length > 0)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform puff = FindOrCreateChild($"TrailPuff_{i}", _parachuteRoot);
                    SpriteRenderer sr = SampleSpriteFactory.ConfigureRenderer(puff.gameObject, SampleShapeType.Square, Color.white, SortingOrders.CanopyHighlight + 2);
                    sr.sprite = _smokeFrames[0];
                    _trailPuffs.Add(sr);
                }
            }
            else
            {

            Transform ropeL = FindOrCreateChild("RopeL", _parachuteRoot);
            ropeL.localPosition = new Vector3(-0.46f, 0.65f, 0f);
            ropeL.localRotation = Quaternion.Euler(0f, 0f, 18f);
            ropeL.localScale = new Vector3(0.05f, 1.35f, 1f);
            SampleSpriteFactory.ConfigureRenderer(ropeL.gameObject, SampleShapeType.Square, new Color(0.9f, 0.88f, 0.80f, 0.85f), SortingOrders.CanopyHighlight + 2);

            Transform ropeR = FindOrCreateChild("RopeR", _parachuteRoot);
            ropeR.localPosition = new Vector3(0.46f, 0.65f, 0f);
            ropeR.localRotation = Quaternion.Euler(0f, 0f, -18f);
            ropeR.localScale = new Vector3(0.05f, 1.35f, 1f);
            SampleSpriteFactory.ConfigureRenderer(ropeR.gameObject, SampleShapeType.Square, new Color(0.9f, 0.88f, 0.80f, 0.85f), SortingOrders.CanopyHighlight + 2);

            Transform canopy = FindOrCreateChild("Canopy", _parachuteRoot);
            canopy.localPosition = new Vector3(0f, 1.45f, 0f);
            canopy.localScale = new Vector3(2.4f, 1.15f, 1f);
            SampleSpriteFactory.ConfigureRenderer(canopy.gameObject, SampleShapeType.Capsule, ParachuteColor, SortingOrders.CanopyHighlight + 3);

            Transform canopyStripe = FindOrCreateChild("CanopyStripe", _parachuteRoot);
            canopyStripe.localPosition = new Vector3(0f, 1.48f, 0f);
            canopyStripe.localScale = new Vector3(0.75f, 1.05f, 1f);
            SampleSpriteFactory.ConfigureRenderer(canopyStripe.gameObject, SampleShapeType.Capsule, CrateRedColor, SortingOrders.CanopyHighlight + 4);
            }

            // Tall vertical light beacon & rising red-gold flare puffs (visible after landing until opened).
            _beaconRoot = FindOrCreateChild("Beacon");
            _beaconRoot.localPosition = new Vector3(0f, 0.95f, 0f);

            Transform beam = FindOrCreateChild("BeaconBeam", _beaconRoot);
            SpriteRenderer beamRenderer = SampleSpriteFactory.ConfigureRenderer(beam.gameObject, SampleShapeType.SoftGlow, BeaconGoldColor, SortingOrders.CanopyHighlight + 1);
            Sprite beamArt = Sukiboys.UI.NinjaSkin.LightBeam;
            if (beamArt != null)
            {
                // Raylight beam, foot on the crate (the beam leans right, so its foot sits left of the sprite centre).
                float scale = 5.2f / beamArt.bounds.size.y;
                beam.localPosition = new Vector3(1.4f * scale, -0.4f, 0f);
                beam.localScale = new Vector3(scale, scale, 1f);
                beamRenderer.sprite = beamArt;
                beamRenderer.color = new Color(1f, 0.86f, 0.4f, 0.8f);
            }
            else
            {
                beam.localPosition = new Vector3(0f, 2.6f, 0f);
                beam.localScale = new Vector3(0.55f, 5.2f, 1f);
            }

            _flarePuffs.Clear();
            for (int i = 0; i < FlarePuffCount; i++)
            {
                Transform puff = FindOrCreateChild($"FlarePuff_{i}", _beaconRoot);
                Color col = i % 2 == 0 ? FlareRedColor : BeaconGoldColor;
                SpriteRenderer sr = SampleSpriteFactory.ConfigureRenderer(puff.gameObject, SampleShapeType.SoftGlow, col, SortingOrders.CanopyHighlight + 2);
                if (_smokeFrames.Length > 0)
                {
                    sr.sprite = _smokeFrames[0];
                }
                _flarePuffs.Add(new FlarePuff
                {
                    Transform = puff,
                    Renderer = sr,
                    Phase = i / (float)FlarePuffCount,
                    DriftX = ((i % 2 == 0) ? 1f : -1f) * (0.18f + (i % 3) * 0.08f)
                });
            }

            // YDepthSorter keeps landed crate sorted properly with characters & trees.
            YDepthSorter sorter = GetComponent<YDepthSorter>();
            if (sorter == null)
            {
                sorter = gameObject.AddComponent<YDepthSorter>();
            }
            sorter.Configure(depthAnchorRenderer, 0f, true);

            BuildPromptIndicator();
            _built = true;
        }

        private void ApplyDescentState()
        {
            if (!_built)
            {
                return;
            }

            if (_collider != null)
            {
                _collider.enabled = !_isDescending;
            }

            if (_isDescending)
            {
                float t = descentDuration > 0.001f ? Mathf.Clamp01(_descentElapsed / descentDuration) : 1f;
                float height = Mathf.Lerp(descentHeight, 0f, t);
                float swayX = Mathf.Sin(t * Mathf.PI * 3f) * 0.45f * (1f - t);

                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = new Vector3(swayX, height, 0f);
                }
                if (_parachuteRoot != null)
                {
                    _parachuteRoot.gameObject.SetActive(true);
                }
                for (int i = 0; i < _trailPuffs.Count; i++)
                {
                    // Puffs left behind above the falling crate, growing and fading as they rise out of frame.
                    float cycle = Mathf.Repeat(_descentElapsed * 1.6f + i / (float)_trailPuffs.Count, 1f);
                    Transform puff = _trailPuffs[i].transform;
                    puff.localPosition = new Vector3(Mathf.Sin(cycle * 5f + i) * 0.15f, Mathf.Lerp(-0.4f, 1.6f, cycle), 0f);
                    float ps = Mathf.Lerp(0.35f, 0.8f, cycle);
                    puff.localScale = new Vector3(ps, ps, 1f);
                    _trailPuffs[i].sprite = _smokeFrames[Mathf.Min((int)(cycle * _smokeFrames.Length), _smokeFrames.Length - 1)];
                    _trailPuffs[i].color = new Color(1f, 1f, 1f, Mathf.Sin(cycle * Mathf.PI) * 0.85f);
                }
                if (_shadowTransform != null && _shadowRenderer != null)
                {
                    float s = Mathf.Lerp(0.45f, 1.0f, t);
                    _shadowTransform.localScale = new Vector3(1.65f * s, 0.78f * s, 1f);
                    Color sc = _shadowRenderer.color;
                    sc.a = Mathf.Lerp(0.12f, 0.34f, t);
                    _shadowRenderer.color = sc;
                }
                if (_landingRingTransform != null && _landingRingRenderer != null)
                {
                    _landingRingTransform.gameObject.SetActive(true);
                    float pulse = 0.85f + 0.25f * Mathf.Sin(_descentElapsed * 7f);
                    _landingRingTransform.localScale = new Vector3(2.2f * pulse, 1.5f * pulse, 1f);
                    Color rc = CrateGoldTrim;
                    rc.a = 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(_descentElapsed * 7f));
                    _landingRingRenderer.color = rc;
                }
                if (_beaconRoot != null)
                {
                    _beaconRoot.gameObject.SetActive(false);
                }
                if (_highlightAura != null)
                {
                    _highlightAura.enabled = false;
                }
            }
            else
            {
                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = Vector3.zero;
                }
                if (_parachuteRoot != null)
                {
                    _parachuteRoot.gameObject.SetActive(false);
                }
                if (_shadowTransform != null && _shadowRenderer != null)
                {
                    _shadowTransform.localScale = new Vector3(1.65f, 0.78f, 1f);
                    Color sc = _shadowRenderer.color;
                    sc.a = 0.34f;
                    _shadowRenderer.color = sc;
                }
                if (_landingRingTransform != null)
                {
                    _landingRingTransform.gameObject.SetActive(false);
                }
                if (_beaconRoot != null)
                {
                    _beaconRoot.gameObject.SetActive(!_isOpen);
                }
                if (_highlightAura != null)
                {
                    _highlightAura.enabled = !_isOpen;
                }
            }
        }

        private void ApplyOpenVisualState()
        {
            if (_beaconRoot != null)
            {
                _beaconRoot.gameObject.SetActive(false);
            }
            if (_highlightAura != null)
            {
                _highlightAura.enabled = false;
            }
            if (_crateBodyRenderer != null)
            {
                _crateBodyRenderer.color = _usingCustomCrateSprite ? CrateSpriteOpenTint : CrateOpenColor;
            }
            if (_crateLidRenderer != null)
            {
                _crateLidRenderer.transform.localPosition = new Vector3(-0.32f, 1.05f, 0f);
                _crateLidRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            }
        }

        private void UpdateFlarePuffs()
        {
            for (int i = 0; i < _flarePuffs.Count; i++)
            {
                FlarePuff p = _flarePuffs[i];
                if (p.Transform == null || p.Renderer == null)
                {
                    continue;
                }
                float cycle = Mathf.Repeat(_beaconElapsed * 0.55f + p.Phase, 1f);
                float y = Mathf.Lerp(0.15f, 3.8f, cycle);
                float x = Mathf.Sin(_beaconElapsed * 2.4f + i) * p.DriftX;
                p.Transform.localPosition = new Vector3(x, y, 0f);
                float scale = _smokeFrames.Length > 0 ? Mathf.Lerp(0.3f, 0.7f, cycle) : Mathf.Lerp(0.55f, 1.35f, cycle);
                p.Transform.localScale = new Vector3(scale, scale, 1f);
                if (_smokeFrames.Length > 0)
                {
                    p.Renderer.sprite = _smokeFrames[Mathf.Min((int)(cycle * _smokeFrames.Length), _smokeFrames.Length - 1)];
                }

                Color baseCol = i % 2 == 0 ? FlareRedColor : BeaconGoldColor;
                baseCol.a = Mathf.Sin(cycle * Mathf.PI) * 0.65f;
                p.Renderer.color = baseCol;
            }
        }

        private void BuildPromptIndicator()
        {
            Transform existing = transform.Find("PromptIndicator");
            if (existing != null)
            {
                _promptIndicator = existing.gameObject;
                _promptIndicator.SetActive(false);
                return;
            }

            GameObject promptRoot = new GameObject("PromptIndicator");
            promptRoot.transform.SetParent(transform, false);
            promptRoot.transform.localPosition = new Vector3(0f, 1.85f, 0f);

            Canvas canvas = promptRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = SortingOrders.WorldUIFill + 6;

            RectTransform rect = promptRoot.GetComponent<RectTransform>();
            rect.localScale = Vector3.one * 0.014f;
            rect.sizeDelta = new Vector2(150f, 44f);

            Image bg = promptRoot.AddComponent<Image>();
            bg.color = new Color(0.24f, 0.06f, 0.04f, 0.92f);

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(promptRoot.transform, false);
            RectTransform textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text label = textGo.AddComponent<Text>();
            label.font = Sukiboys.UI.NinjaSkin.Font;
            label.text = "[E] Air Drop";
            label.fontSize = 22;
            label.fontStyle = FontStyle.Bold;
            label.color = CrateGoldTrim;
            label.alignment = TextAnchor.MiddleCenter;

            _promptIndicator = promptRoot;
            _promptIndicator.SetActive(false);
        }

        private void EjectLootItems(GameObject opener, List<LootPickup> spawned)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.55f);
            Vector2 openerBias = Vector2.down;
            if (opener != null)
            {
                Vector2 toOpener = (Vector2)opener.transform.position - origin;
                if (toOpener.sqrMagnitude > 0.01f)
                {
                    openerBias = toOpener.normalized;
                }
            }

            float baseAngle = Mathf.Atan2(openerBias.y, openerBias.x);
            int total = _contents.Count;

            for (int i = 0; i < total; i++)
            {
                ChestLootEntry entry = _contents[i];
                if (entry.Item == null || entry.Count <= 0)
                {
                    continue;
                }

                float spreadOffset = total > 1
                    ? Mathf.Lerp(-1.25f, 1.25f, i / (float)(total - 1))
                    : 0f;
                Vector2 landing = FindClearLandingPoint(origin, baseAngle + spreadOffset);

                LootPickup pickup = LootPickup.Spawn(entry.Item, entry.Count, origin);
                if (pickup != null)
                {
                    pickup.LaunchArc(origin, landing, ejectArcHeight, ejectDuration);
                    spawned.Add(pickup);
                }
            }
        }

        private Vector2 FindClearLandingPoint(Vector2 origin, float preferredAngle)
        {
            float[] angleOffsets = { 0f, 0.55f, -0.55f, 1.2f, -1.2f, 2.0f, -2.0f, Mathf.PI };
            for (int a = 0; a < angleOffsets.Length; a++)
            {
                float ang = preferredAngle + angleOffsets[a];
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 candidate = origin + dir * Mathf.Lerp(ejectMinRadius, ejectMaxRadius, 0.55f);

                if (Physics2D.OverlapCircle(candidate, 0.35f, GameLayers.ObstacleMask) == null)
                {
                    return candidate;
                }
            }

            return origin + Vector2.down * ejectMinRadius;
        }

        private static string FormatOpenerName(GameObject opener)
        {
            if (opener == null)
            {
                return "";
            }
            if (opener.GetComponent<PlayerMovementController>() != null)
            {
                return "You";
            }
            string raw = opener.name;
            if (raw.StartsWith("Bot_"))
            {
                raw = raw.Substring(4);
            }
            return string.IsNullOrEmpty(raw) ? "Bot" : raw;
        }

        private Transform FindOrCreateChild(string childName, Transform parent = null)
        {
            Transform target = parent != null ? parent : transform;
            Transform existing = target.Find(childName);
            if (existing != null)
            {
                return existing;
            }
            GameObject go = new GameObject(childName);
            go.transform.SetParent(target, false);
            return go.transform;
        }
    }
}
