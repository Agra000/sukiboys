using System;
using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Spawns a high-value Air Drop every 2 minutes (120s) inside the safe zone containing a guaranteed
    /// random Legendary weapon, Arrows, and Cooked Meat. Selects the nearest ~45% of living
    /// eligible bots to contest the drop, then releases them back to normal AI once opened.
    /// </summary>
    public class AirDropManager : MonoBehaviour
    {
        public const float DefaultDropIntervalSeconds = 120f; // 2 minutes
        public const float DefaultClaimBannerSeconds = 3.5f;
        public const float DefaultContestBotFraction = 0.45f;
        public const int DefaultAirDropArrowCount = 12;

        [Header("Air Drop Schedule")]
        [SerializeField] private float dropIntervalSeconds = DefaultDropIntervalSeconds;
        [SerializeField] private float descentDuration = AirDropCrate.DefaultDescentDuration;
        [SerializeField] private float claimBannerSeconds = DefaultClaimBannerSeconds;

        [Header("Bot Contention")]
        [SerializeField, Range(0f, 1f)] private float contestBotFraction = DefaultContestBotFraction;
        [SerializeField] private int maxContestingBots = 5;

        [Header("Bonus Air Drop Loot (Alongside Random Legendary)")]
        [SerializeField] private bool includeArrows = true;
        [SerializeField] private int arrowCount = DefaultAirDropArrowCount;
        [SerializeField] private bool includeCookedMeat = true;

        private Vector2 _arenaSize = new Vector2(192f, 192f);
        private float _borderThickness = 2.5f;
        private System.Random _rng = new System.Random();

        private float _intervalTimer;
        private int _dropCounter;
        private AirDropCrate _activeDrop;
        private float _claimBannerTimer;
        private string _lastClaimedBy = "";
        private readonly HashSet<BotBrain> _contestingBots = new HashSet<BotBrain>();
        private Transform _dropRoot;

        public static AirDropManager Instance { get; private set; }

        public event Action<AirDropCrate> OnAirDropSpawned;
        public event Action<AirDropCrate> OnAirDropLanded;
        public event Action<AirDropCrate, GameObject> OnAirDropOpened;

        public float DropIntervalSeconds => dropIntervalSeconds;
        public float TimeUntilNextDrop => Mathf.Max(0f, dropIntervalSeconds - _intervalTimer);
        public int SpawnedDropCount => _dropCounter;
        public AirDropCrate ActiveDrop => _activeDrop != null && !_activeDrop.IsOpen ? _activeDrop : null;
        public float ClaimBannerRemaining => _claimBannerTimer;
        public string LastClaimedByName => _lastClaimedBy;
        public int ContestingBotCount => _contestingBots.Count;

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
            UnsubscribeActiveDrop();
            _contestingBots.Clear();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Configure(
            Vector2 arenaSize,
            float borderThickness = 2.5f,
            float intervalSeconds = DefaultDropIntervalSeconds,
            int? seed = null)
        {
            Instance = this;
            _arenaSize = new Vector2(Mathf.Max(16f, arenaSize.x), Mathf.Max(16f, arenaSize.y));
            _borderThickness = Mathf.Max(0f, borderThickness);
            dropIntervalSeconds = Mathf.Max(1f, intervalSeconds);
            _rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            _intervalTimer = 0f;
            _claimBannerTimer = 0f;
            _lastClaimedBy = "";
            _contestingBots.Clear();

            if (_dropRoot == null)
            {
                Transform existing = transform.Find("AirDrops");
                if (existing != null)
                {
                    _dropRoot = existing;
                }
                else
                {
                    GameObject rootGo = new GameObject("AirDrops");
                    rootGo.transform.SetParent(transform, false);
                    _dropRoot = rootGo.transform;
                }
            }
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances the 2-minute drop timer and claim banner timer. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_claimBannerTimer > 0f)
            {
                _claimBannerTimer = Mathf.Max(0f, _claimBannerTimer - deltaTime);
            }

            if (!MatchController.IsMovementAllowedStatic)
            {
                return;
            }

            // Clean up active drop reference if destroyed externally or opened.
            if (_activeDrop != null && _activeDrop.IsOpen)
            {
                _activeDrop = null;
                _contestingBots.Clear();
            }

            _intervalTimer += deltaTime;
            if (_intervalTimer >= dropIntervalSeconds)
            {
                _intervalTimer -= dropIntervalSeconds;
                SpawnAirDropNow();
            }
        }

        /// <summary>Spawns an Air Drop immediately at a safe position (or forcedPosition for tests).</summary>
        public AirDropCrate SpawnAirDropNow(Vector2? forcedPosition = null, float? customDescentDuration = null)
        {
            UnsubscribeActiveDrop();
            _dropCounter++;

            Vector2 pos = forcedPosition.HasValue ? forcedPosition.Value : PickSafeDropPosition();
            List<ChestLootEntry> loot = BuildAirDropContents();
            float dropDuration = customDescentDuration.HasValue ? customDescentDuration.Value : descentDuration;

            AirDropCrate crate = AirDropCrate.Spawn(pos, _dropCounter, loot, dropDuration, _dropRoot);
            _activeDrop = crate;
            _activeDrop.OnLanded += HandleDropLanded;
            _activeDrop.OnOpened += HandleDropOpened;

            AssignNearestContestingBots(crate);
            OnAirDropSpawned?.Invoke(crate);
            return crate;
        }

        /// <summary>True if the given bot was selected (by proximity) to contest this active unopened Air Drop.</summary>
        public bool ShouldBotContest(BotBrain bot, AirDropCrate drop)
        {
            if (bot == null || drop == null || drop.IsOpen || drop != _activeDrop)
            {
                return false;
            }
            return _contestingBots.Contains(bot);
        }

        /// <summary>
        /// Selects ~45% of living eligible bots, strictly prioritizing the bots closest to the Air Drop,
        /// so nearby bots rush in and fight over the Mace while distant bots keep playing normally.
        /// </summary>
        public void AssignNearestContestingBots(AirDropCrate drop)
        {
            _contestingBots.Clear();
            if (drop == null || drop.IsOpen || contestBotFraction <= 0f)
            {
                return;
            }

            Vector2 dropPos = drop.transform.position;
            List<(BotBrain bot, float distSq)> candidates = new List<(BotBrain, float)>();

            MatchController match = MatchController.Instance;
            if (match != null && match.Combatants != null && match.Combatants.Count > 0)
            {
                for (int i = 0; i < match.Combatants.Count; i++)
                {
                    HealthSystem h = match.Combatants[i];
                    if (h == null || h.IsDead) continue;
                    BotBrain brain = h.GetComponent<BotBrain>();
                    TryAddCandidate(brain, dropPos, candidates);
                }
            }
            else
            {
                BotBrain[] found = FindObjectsByType<BotBrain>(FindObjectsSortMode.None);
                for (int i = 0; i < found.Length; i++)
                {
                    TryAddCandidate(found[i], dropPos, candidates);
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            // Sort strictly by nearest distance to the Air Drop first.
            candidates.Sort((a, b) => a.distSq.CompareTo(b.distSq));

            int desired = Mathf.RoundToInt(candidates.Count * contestBotFraction);
            desired = Mathf.Clamp(desired, 1, Mathf.Min(maxContestingBots, candidates.Count));

            for (int i = 0; i < desired; i++)
            {
                _contestingBots.Add(candidates[i].bot);
            }
        }

        private static void TryAddCandidate(BotBrain brain, Vector2 dropPos, List<(BotBrain bot, float distSq)> list)
        {
            if (brain == null || brain.IsEliminated)
            {
                return;
            }
            HealthSystem h = brain.GetComponent<HealthSystem>();
            if (h != null && h.IsDead)
            {
                return;
            }
            // Bots already carrying any Legendary weapon don't need to contest another drop.
            InventorySystem inv = brain.GetComponent<InventorySystem>();
            if (inv != null && HasAnyLegendaryWeapon(inv))
            {
                return;
            }

            float distSq = ((Vector2)brain.transform.position - dropPos).sqrMagnitude;
            list.Add((brain, distSq));
        }

        private static bool HasAnyLegendaryWeapon(InventorySystem inv)
        {
            for (int i = 0; i < inv.SlotCount; i++)
            {
                InventorySlot slot = inv.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.Item is WeaponData w && w.legendary)
                {
                    return true;
                }
            }
            return false;
        }

        private List<ChestLootEntry> BuildAirDropContents()
        {
            WeaponData legendaryWeapon = ItemCatalog.PickRandomLegendary(_rng);
            List<ChestLootEntry> entries = new List<ChestLootEntry>
            {
                new ChestLootEntry(legendaryWeapon, 1)
            };

            if (includeArrows)
            {
                entries.Add(new ChestLootEntry(ItemCatalog.Arrows, Mathf.Max(1, arrowCount)));
            }

            if (includeCookedMeat)
            {
                entries.Add(new ChestLootEntry(ItemCatalog.CookedMeat, 1));
            }

            return entries;
        }

        private Vector2 PickSafeDropPosition()
        {
            float halfW = Mathf.Max(4f, _arenaSize.x * 0.5f - _borderThickness - 6f);
            float halfH = Mathf.Max(4f, _arenaSize.y * 0.5f - _borderThickness - 6f);
            int blockingMask = GameLayers.ObstacleMask | GameLayers.TreeOccluderMask;

            StormZone storm = StormZone.Instance;
            bool useStormCircle = storm != null && storm.IsRunning;
            Vector2 circleCenter = Vector2.zero;
            float circleRadius = Mathf.Min(halfW, halfH);

            if (useStormCircle)
            {
                if (!storm.IsFinished && storm.NextRadius > 4f)
                {
                    circleCenter = storm.NextCenter;
                    circleRadius = storm.NextRadius * 0.72f;
                }
                else if (storm.Radius > 4f)
                {
                    circleCenter = storm.Center;
                    circleRadius = storm.Radius * 0.72f;
                }
                else
                {
                    circleCenter = storm.Center;
                    circleRadius = 2f;
                }
            }

            for (int attempt = 0; attempt < 60; attempt++)
            {
                Vector2 candidate;
                if (useStormCircle)
                {
                    double angle = _rng.NextDouble() * Math.PI * 2.0;
                    float dist = (float)Math.Sqrt(_rng.NextDouble()) * circleRadius;
                    candidate = circleCenter + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * dist;
                    candidate.x = Mathf.Clamp(candidate.x, -halfW, halfW);
                    candidate.y = Mathf.Clamp(candidate.y, -halfH, halfH);
                }
                else
                {
                    candidate = new Vector2(
                        (float)(_rng.NextDouble() * 2.0 - 1.0) * halfW,
                        (float)(_rng.NextDouble() * 2.0 - 1.0) * halfH
                    );
                }

                if (Physics2D.OverlapCircle(candidate, 1.35f, blockingMask) == null)
                {
                    return candidate;
                }
            }

            return new Vector2(
                Mathf.Clamp(circleCenter.x, -halfW, halfW),
                Mathf.Clamp(circleCenter.y, -halfH, halfH)
            );
        }

        private void HandleDropLanded(AirDropCrate crate)
        {
            OnAirDropLanded?.Invoke(crate);
        }

        private void HandleDropOpened(AirDropCrate crate, GameObject opener)
        {
            _contestingBots.Clear();
            _lastClaimedBy = crate != null ? crate.OpenedByName : "";
            _claimBannerTimer = claimBannerSeconds;

            if (_activeDrop == crate)
            {
                UnsubscribeActiveDrop();
                _activeDrop = null;
            }

            OnAirDropOpened?.Invoke(crate, opener);
        }

        private void UnsubscribeActiveDrop()
        {
            if (_activeDrop != null)
            {
                _activeDrop.OnLanded -= HandleDropLanded;
                _activeDrop.OnOpened -= HandleDropOpened;
            }
        }
    }
}
