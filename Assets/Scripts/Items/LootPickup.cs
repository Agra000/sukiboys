using System.Collections.Generic;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>
    /// World loot sample object: colored ring + item shape with a light bob.
    /// Walking over it auto-collects when the inventory has room; Player can press E to swap when full.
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
        private GameObject _ignoredCollector;
        private float _ignoreUntil;
        private float _bobPhase;

        public ItemData Item => item;
        public int Count => count;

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

        public void IgnoreCollector(GameObject collector, float seconds)
        {
            _ignoredCollector = collector;
            _ignoreUntil = CurrentTime + seconds;
        }

        public bool CanBeCollectedBy(GameObject collector)
        {
            if (item == null || count <= 0)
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
            if (inventory == null || item == null || count <= 0)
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
            if (!GameplayState.IsActive || item == null)
            {
                return;
            }

            Rigidbody2D body = other.attachedRigidbody;
            InventorySystem inventory = body != null ? body.GetComponent<InventorySystem>() : other.GetComponent<InventorySystem>();
            if (inventory != null && inventory.AutoPickup && inventory.CanAccept(item))
            {
                TryCollect(inventory);
            }
        }

        private void Update()
        {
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

            Transform ringT = FindOrCreate(_visualRoot, "Ring");
            ringT.localScale = new Vector3(0.95f, 0.95f, 1f);
            _ringRenderer = SampleSpriteFactory.ConfigureRenderer(ringT.gameObject, SampleShapeType.Ring, item.PickupRingColor, SortingOrders.LootRing);

            Transform iconT = FindOrCreate(_visualRoot, "Icon");
            iconT.localScale = new Vector3(item.iconScale.x, item.iconScale.y, 1f);
            iconT.localRotation = item.ItemType == ItemType.Weapon ? Quaternion.Euler(0f, 0f, 45f) : Quaternion.identity;
            _iconRenderer = SampleSpriteFactory.ConfigureRenderer(iconT.gameObject, item.shapeType, item.GetIconColor(), SortingOrders.LootItem);
            _iconRenderer.sprite = item.GetIcon();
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
