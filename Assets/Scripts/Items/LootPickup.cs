using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>
    /// World loot object with Fortnite-style glowing light beam, optional arc launch animation
    /// when popping out of a chest, auto-pickup when inventory has room, and E swap when full.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class LootPickup : MonoBehaviour
    {
        private static readonly List<LootPickup> Active = new List<LootPickup>();
        private static Transform _defaultParent;

        [SerializeField] private ItemData item;
        [SerializeField] private int count = 1;
        [SerializeField] private float pickupRadius = 0.55f;
        [SerializeField] private float bobAmplitude = 0.07f;
        [SerializeField] private float bobSpeed = 3.2f;

        private Transform _visualRoot;
        private SpriteRenderer _ringRenderer;
        private SpriteRenderer _iconRenderer;
        private FortniteLootGlow _lootGlow;
        private GameObject _ignoredCollector;
        private float _ignoreUntil;
        private float _bobPhase;

        // Arc launch animation state (when popping out of a LootChest)
        private bool _isLaunching;
        private Vector2 _launchStart;
        private Vector2 _launchEnd;
        private float _launchArcHeight;
        private float _launchDuration;
        private float _launchElapsed;

        public ItemData Item => item;
        public int Count => count;
        public bool IsLaunching => _isLaunching;
        public FortniteLootGlow LootGlow => _lootGlow;

        /// <summary>Every live pickup in the world (destroyed entries pruned).</summary>
        public static IReadOnlyList<LootPickup> All
        {
            get
            {
                Active.RemoveAll(p => p == null);
                return Active;
            }
        }

        /// <summary>Parent used for pickups spawned without an explicit parent (keeps the hierarchy tidy).</summary>
        public static void SetDefaultParent(Transform parent)
        {
            _defaultParent = parent;
        }

        public static LootPickup Spawn(
            ItemData item,
            int count,
            Vector2 position,
            GameObject ignoreCollector = null,
            float ignoreSeconds = 0f,
            Transform parent = null)
        {
            if (item == null || count <= 0)
            {
                return null;
            }

            GameObject go = new GameObject($"Loot_{item.shortName}");
            go.layer = GameLayers.Loot;
            Transform p = parent != null ? parent : _defaultParent;
            if (p != null)
            {
                go.transform.SetParent(p, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);

            LootPickup pickup = go.AddComponent<LootPickup>();
            pickup.SetContents(item, count);
            if (ignoreCollector != null && ignoreSeconds > 0f)
            {
                pickup.IgnoreCollector(ignoreCollector, ignoreSeconds);
            }
            return pickup;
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
            if (!Active.Contains(this))
            {
                Active.Add(this);
            }
        }

        public void SetContents(ItemData newItem, int newCount)
        {
            item = newItem;
            count = Mathf.Max(0, newCount);
            gameObject.layer = GameLayers.Loot;
            Register();
            BuildVisuals();
            gameObject.name = item != null ? $"Loot_{item.shortName}" : "Loot_Empty";
        }

        /// <summary>
        /// Animates the pickup popping out of a chest along a parabolic arc before settling on the ground.
        /// </summary>
        public void LaunchArc(Vector2 startPos, Vector2 landingPos, float arcHeight = 1.25f, float duration = 0.45f)
        {
            _isLaunching = true;
            _launchStart = startPos;
            _launchEnd = landingPos;
            _launchArcHeight = arcHeight;
            _launchDuration = Mathf.Max(0.05f, duration);
            _launchElapsed = 0f;
            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            if (_visualRoot != null)
            {
                _visualRoot.localScale = Vector3.one * 0.35f;
            }
        }

        public void IgnoreCollector(GameObject collector, float seconds)
        {
            _ignoredCollector = collector;
            _ignoreUntil = CurrentTime + seconds;
        }

        public bool CanBeCollectedBy(GameObject collector)
        {
            if (_isLaunching || item == null || count <= 0)
            {
                return false;
            }
            return collector != _ignoredCollector || CurrentTime >= _ignoreUntil;
        }

        /// <summary>
        /// Moves as much as fits into the inventory. Returns the amount collected.
        /// <paramref name="manual"/> bypasses the short ignore window after dropping.
        /// </summary>
        public int TryCollect(InventorySystem inventory, bool manual = false)
        {
            if (inventory == null || item == null || count <= 0 || _isLaunching)
            {
                return 0;
            }
            if (!manual && !CanBeCollectedBy(inventory.gameObject))
            {
                return 0;
            }

            int added = inventory.TryAddItem(item, count);
            if (added <= 0)
            {
                return 0;
            }

            GameAudioManager.PlayItemPickup(transform.position, item.ItemType == ItemType.Weapon);

            count -= added;
            if (count <= 0)
            {
                Despawn();
            }
            return added;
        }

        public void Despawn()
        {
            Active.Remove(this);
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!GameplayState.IsActive || item == null || _isLaunching)
            {
                return;
            }

            Rigidbody2D body = other.attachedRigidbody;
            GameObject collector = body != null ? body.gameObject : other.gameObject;
            Combat.HealthSystem health = collector.GetComponent<Combat.HealthSystem>();
            if (health != null && health.IsDead)
            {
                return;
            }

            InventorySystem inventory = collector.GetComponent<InventorySystem>();
            if (inventory != null && inventory.AutoPickup && inventory.CanAccept(item))
            {
                TryCollect(inventory);
            }
        }

        private void Update()
        {
            if (_isLaunching)
            {
                _launchElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_launchElapsed / _launchDuration);
                Vector2 flatPos = Vector2.Lerp(_launchStart, _launchEnd, t);
                float arcY = Mathf.Sin(t * Mathf.PI) * _launchArcHeight;
                transform.position = new Vector3(flatPos.x, flatPos.y, 0f);

                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = new Vector3(0f, arcY, 0f);
                    float scale = Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, t));
                    _visualRoot.localScale = Vector3.one * scale;
                }

                if (t >= 1f)
                {
                    _isLaunching = false;
                    transform.position = new Vector3(_launchEnd.x, _launchEnd.y, 0f);
                    if (_visualRoot != null)
                    {
                        _visualRoot.localScale = Vector3.one;
                    }
                }
                return;
            }

            if (_visualRoot == null)
            {
                return;
            }
            float y = Mathf.Sin(Time.time * bobSpeed + _bobPhase) * bobAmplitude;
            _visualRoot.localPosition = new Vector3(0f, y, 0f);
        }

        private void BuildVisuals()
        {
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<CircleCollider2D>();
            }
            col.isTrigger = true;
            col.radius = pickupRadius;

            if (_visualRoot == null)
            {
                Transform existing = transform.Find("Visual");
                if (existing == null)
                {
                    existing = new GameObject("Visual").transform;
                    existing.SetParent(transform, false);
                }
                _visualRoot = existing;
                _bobPhase = Random.value * Mathf.PI * 2f;
            }

            if (item == null)
            {
                return;
            }

            Color rarityColor = FortniteLootGlow.GetRarityColor(item);

            Transform ringT = FindOrCreate(_visualRoot, "Ring");
            ringT.localScale = new Vector3(0.92f, 0.92f, 1f);
            _ringRenderer = SampleSpriteFactory.ConfigureRenderer(ringT.gameObject, SampleShapeType.Ring, rarityColor, SortingOrders.LootRing);

            Transform iconT = FindOrCreate(_visualRoot, "Icon");
            iconT.localScale = new Vector3(item.iconScale.x, item.iconScale.y, 1f);
            // Real sprites (e.g. the 16x16 weapon pack) are already drawn diagonally; only rotate geometric placeholders.
            iconT.localRotation = item.ItemType == ItemType.Weapon && !item.HasCustomIcon ? Quaternion.Euler(0f, 0f, 45f) : Quaternion.identity;
            _iconRenderer = SampleSpriteFactory.ConfigureRenderer(iconT.gameObject, item.shapeType, item.GetIconColor(), SortingOrders.LootItem);
            _iconRenderer.sprite = item.GetIcon();

            // Fortnite-style vertical light beam, aura & rising sparkles
            _lootGlow = GetComponent<FortniteLootGlow>();
            if (_lootGlow == null)
            {
                _lootGlow = gameObject.AddComponent<FortniteLootGlow>();
            }
            _lootGlow.Configure(item);
        }

        private static Transform FindOrCreate(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                return existing;
            }
            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static float CurrentTime => Application.isPlaying ? Time.time : (float)Time.realtimeSinceStartupAsDouble;
    }
}
