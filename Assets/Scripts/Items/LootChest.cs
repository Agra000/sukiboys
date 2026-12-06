using System;
using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.Core;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.Items
{
    [Serializable]
    public struct ChestLootEntry
    {
        public ItemData Item;
        public int Count;

        public ChestLootEntry(ItemData item, int count)
        {
            Item = item;
            Count = Mathf.Max(1, count);
        }
    }

    /// <summary>
    /// Interactive loot chest using 2D Chests & Coins/Chest.png with open/close animation,
    /// proximity [E] prompt indicator, and parabolic arc item ejection with Fortnite loot glow.
    /// </summary>
    public class LootChest : MonoBehaviour
    {
        public const string DefaultControllerResourcesPath = "Props/Chest/ChestAnimatorController";
        private static readonly int IsOpenHash = Animator.StringToHash("IsOpen");
        private static readonly List<LootChest> ActiveChests = new List<LootChest>();

        [Header("Chest Visuals & Animation")]
        [SerializeField] private RuntimeAnimatorController animatorController;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private float chestScale = 1.25f;
        [SerializeField] private float bounceDuration = 0.28f;

        [Header("Loot Ejection")]
        [SerializeField] private float ejectMinRadius = 1.1f;
        [SerializeField] private float ejectMaxRadius = 1.75f;
        [SerializeField] private float ejectArcHeight = 1.35f;
        [SerializeField] private float ejectDuration = 0.45f;

        [Header("Trap Configuration")]
        [SerializeField] private bool isTrap;
        [SerializeField] private float trapFogRadius = ChestTrapFog.DefaultMaxRadius;
        [SerializeField] private float trapFogDuration = ChestTrapFog.DefaultDuration;
        [SerializeField] private float trapDamagePerSecond = ChestTrapFog.DefaultDamagePerSecond;
        [SerializeField] private float trapHungerDrainPerSecond = ChestTrapFog.DefaultHungerDrainPerSecond;

        private readonly List<ChestLootEntry> _contents = new List<ChestLootEntry>();
        private SpriteRenderer _spriteRenderer;
        private Animator _animator;
        private YDepthSorter _depthSorter;
        private Transform _visualRoot;
        private GameObject _promptIndicator;
        private SpriteRenderer _highlightAura;

        private bool _isOpen;
        private bool _hasSpawnedLoot;
        private bool _hasTriggeredTrap;
        private ChestTrapFog _activeTrapFog;
        private float _bounceTimer;
        private bool _built;

        public bool IsOpen => _isOpen;
        public bool IsTrap => isTrap;
        public bool HasTriggeredTrap => _hasTriggeredTrap;
        public ChestTrapFog ActiveTrapFog => _activeTrapFog;
        public Sprite CurrentVisualSprite => _spriteRenderer != null ? _spriteRenderer.sprite : null;
        public int ContentCount => _contents.Count;
        public bool PromptVisible => _promptIndicator != null && _promptIndicator.activeSelf;

        public static IReadOnlyList<LootChest> All
        {
            get
            {
                ActiveChests.RemoveAll(c => c == null);
                return ActiveChests;
            }
        }

        public static LootChest Spawn(
            Vector2 position,
            IEnumerable<ChestLootEntry> items,
            Transform parent = null,
            RuntimeAnimatorController controller = null,
            Sprite closed = null,
            Sprite open = null)
        {
            GameObject go = new GameObject("LootChest");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);

            LootChest chest = go.AddComponent<LootChest>();
            chest.ConfigureVisuals(controller, closed, open);
            if (items != null)
            {
                chest.SetContents(items);
            }
            return chest;
        }

        private void Awake()
        {
            Register();
            EnsureStructure();
        }

        private void OnEnable()
        {
            Register();
        }

        private void OnDisable()
        {
            ActiveChests.Remove(this);
        }

        private void Register()
        {
            if (!ActiveChests.Contains(this))
            {
                ActiveChests.Add(this);
            }
        }

        public void ConfigureVisuals(RuntimeAnimatorController controller, Sprite closed = null, Sprite open = null)
        {
            if (controller != null) animatorController = controller;
            if (closed != null) closedSprite = closed;
            if (open != null) openSprite = open;
            _built = false;
            EnsureStructure();
        }

        /// <summary>
        /// Marks this chest as a trap chest without altering its closed appearance or minimap dot.
        /// Trap chests NEVER contain or eject any items — they only release a wide purple toxic fog cloud.
        /// </summary>
        public void ConfigureTrap(
            bool trap,
            bool ejectLoot = false,
            float radius = ChestTrapFog.DefaultMaxRadius,
            float duration = ChestTrapFog.DefaultDuration,
            float dps = ChestTrapFog.DefaultDamagePerSecond,
            float hungerDps = ChestTrapFog.DefaultHungerDrainPerSecond)
        {
            isTrap = trap;
            trapFogRadius = Mathf.Max(0.8f, radius);
            trapFogDuration = Mathf.Max(0.5f, duration);
            trapDamagePerSecond = Mathf.Max(0f, dps);
            trapHungerDrainPerSecond = Mathf.Max(0f, hungerDps);
            if (isTrap)
            {
                _contents.Clear();
            }
        }

        public void SetContents(IEnumerable<ChestLootEntry> entries)
        {
            _contents.Clear();
            foreach (ChestLootEntry entry in entries)
            {
                if (entry.Item != null && entry.Count > 0)
                {
                    _contents.Add(entry);
                }
            }
        }

        public void AddContent(ItemData item, int count = 1)
        {
            if (item != null && count > 0)
            {
                _contents.Add(new ChestLootEntry(item, count));
            }
        }

        public void SetPromptVisible(bool visible)
        {
            EnsureStructure();
            bool shouldShow = visible && !_isOpen;
            if (_promptIndicator != null && _promptIndicator.activeSelf != shouldShow)
            {
                _promptIndicator.SetActive(shouldShow);
            }
            if (_highlightAura != null)
            {
                Color c = _highlightAura.color;
                c.a = shouldShow ? 0.55f : (_isOpen ? 0f : 0.22f);
                _highlightAura.color = c;
            }
        }

        /// <summary>
        /// Opens the chest with animation and ejects all contained items in parabolic arcs.
        /// Returns the list of spawned LootPickups (empty if already open).
        /// </summary>
        public List<LootPickup> TryOpen(GameObject opener = null)
        {
            EnsureStructure();
            List<LootPickup> spawned = new List<LootPickup>();
            if (_isOpen)
            {
                return spawned;
            }

            _isOpen = true;
            _bounceTimer = bounceDuration;
            SetPromptVisible(false);
            ApplyOpenVisualState(true);
            GameAudioManager.PlayChestOpen(transform.position);

            if (isTrap)
            {
                if (!_hasTriggeredTrap)
                {
                    _hasTriggeredTrap = true;
                    Vector2 fogOrigin = (Vector2)transform.position + new Vector2(0f, 0.35f);
                    _activeTrapFog = ChestTrapFog.Spawn(
                        fogOrigin,
                        trapFogRadius,
                        trapFogDuration,
                        trapDamagePerSecond,
                        null,
                        trapHungerDrainPerSecond
                    );
                    GameAudioManager.PlayChestTrap(transform.position);
                }
                _hasSpawnedLoot = true;
                return spawned;
            }

            if (!_hasSpawnedLoot)
            {
                _hasSpawnedLoot = true;
                EjectLootItems(opener, spawned);
            }

            return spawned;
        }

        /// <summary>
        /// Closes the chest with animation (for resets or reusable chests).
        /// </summary>
        public void Close()
        {
            EnsureStructure();
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _bounceTimer = bounceDuration;
            ApplyOpenVisualState(false);
        }

        public void EnsureStructure()
        {
            if (_built)
            {
                return;
            }

            gameObject.layer = GameLayers.Obstacle;

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider2D>();
            }
            col.size = new Vector2(1.1f, 0.72f);
            col.offset = new Vector2(0f, 0.36f);
            col.isTrigger = false;

            if (animatorController == null)
            {
                animatorController = Resources.Load<RuntimeAnimatorController>(DefaultControllerResourcesPath);
            }
            if (closedSprite == null)
            {
                Sprite[] resSprites = Resources.LoadAll<Sprite>("Props/Chest/Chest");
                if (resSprites != null && resSprites.Length >= 2)
                {
                    closedSprite = resSprites[0];
                    openSprite = resSprites[1];
                }
            }

            Transform shadowT = FindOrCreateChild("Shadow");
            shadowT.localPosition = new Vector3(0f, 0.08f, 0f);
            shadowT.localScale = new Vector3(1.35f, 0.62f, 1f);
            SampleSpriteFactory.ConfigureRenderer(
                shadowT.gameObject,
                SampleShapeType.Circle,
                new Color(0f, 0f, 0f, 0.30f),
                SortingOrders.CharacterShadow
            );

            Transform auraT = FindOrCreateChild("ChestGlow");
            auraT.localPosition = new Vector3(0f, 0.38f, 0f);
            auraT.localScale = new Vector3(1.9f, 1.4f, 1f);
            _highlightAura = SampleSpriteFactory.ConfigureRenderer(
                auraT.gameObject,
                SampleShapeType.SoftGlow,
                new Color(1f, 0.86f, 0.32f, 0.22f),
                SortingOrders.LootRing
            );

            _visualRoot = FindOrCreateChild("Visual");
            _visualRoot.localPosition = Vector3.zero;
            _visualRoot.localScale = Vector3.one * chestScale;

            _spriteRenderer = _visualRoot.GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = _visualRoot.gameObject.AddComponent<SpriteRenderer>();
            }
            _spriteRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
            _spriteRenderer.color = Color.white;
            if (closedSprite != null)
            {
                _spriteRenderer.sprite = closedSprite;
            }
            else
            {
                _spriteRenderer.sprite = SampleSpriteFactory.GetSprite(SampleShapeType.Square);
                _spriteRenderer.color = new Color(0.65f, 0.42f, 0.16f, 1f);
            }

            if (animatorController != null)
            {
                _animator = _visualRoot.GetComponent<Animator>();
                if (_animator == null)
                {
                    _animator = _visualRoot.gameObject.AddComponent<Animator>();
                }
                _animator.runtimeAnimatorController = animatorController;
            }

            _depthSorter = GetComponent<YDepthSorter>();
            if (_depthSorter == null)
            {
                _depthSorter = gameObject.AddComponent<YDepthSorter>();
            }
            _depthSorter.Configure(_spriteRenderer, 0f, true);

            BuildPromptIndicator();
            ApplyOpenVisualState(_isOpen);
            _built = true;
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
            promptRoot.transform.localPosition = new Vector3(0f, 1.55f, 0f);

            // Small World-Space Canvas badge: "[E]"
            Canvas canvas = promptRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = SortingOrders.WorldUIFill + 5;

            RectTransform rect = promptRoot.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1.4f, 0.56f);
            rect.localScale = Vector3.one * 0.014f;
            rect.sizeDelta = new Vector2(105f, 42f);

            Image bg = promptRoot.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.07f, 0.88f);

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(promptRoot.transform, false);
            RectTransform textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            Text label = textGo.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = "[E] Open";
            label.fontSize = 22;
            label.fontStyle = FontStyle.Bold;
            label.color = new Color(1f, 0.92f, 0.42f, 1f);
            label.alignment = TextAnchor.MiddleCenter;

            _promptIndicator = promptRoot;
            _promptIndicator.SetActive(false);
        }

        private void ApplyOpenVisualState(bool open)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetBool(IsOpenHash, open);
            }
            if (_spriteRenderer != null)
            {
                if (open && openSprite != null) _spriteRenderer.sprite = openSprite;
                else if (!open && closedSprite != null) _spriteRenderer.sprite = closedSprite;
            }
        }

        private void EjectLootItems(GameObject opener, List<LootPickup> spawned)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.45f);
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
                    ? Mathf.Lerp(-0.95f, 0.95f, i / (float)(total - 1))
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
            float[] angleOffsets = { 0f, 0.6f, -0.6f, 1.3f, -1.3f, 2.2f, -2.2f, Mathf.PI };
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

        private void Update()
        {
            if (_bounceTimer > 0f && _visualRoot != null)
            {
                _bounceTimer = Mathf.Max(0f, _bounceTimer - Time.deltaTime);
                float t = 1f - (_bounceTimer / Mathf.Max(0.01f, bounceDuration));
                float wave = Mathf.Sin(t * Mathf.PI);
                float sx = chestScale * (1f + wave * 0.22f);
                float sy = chestScale * (1f - wave * 0.14f + (t > 0.4f ? wave * 0.26f : 0f));
                _visualRoot.localScale = new Vector3(sx, sy, 1f);
                if (_bounceTimer <= 0f)
                {
                    _visualRoot.localScale = Vector3.one * chestScale;
                }
            }

            if (_promptIndicator != null && _promptIndicator.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.08f;
                _promptIndicator.transform.localPosition = new Vector3(0f, 1.55f + bob, 0f);
            }
        }

        private Transform FindOrCreateChild(string childName)
        {
            Transform existing = transform.Find(childName);
            if (existing != null)
            {
                return existing;
            }
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.transform;
        }
    }
}
