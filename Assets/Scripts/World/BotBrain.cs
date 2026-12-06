using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.Player;
using UnityEngine;

namespace Sukiboys.World
{
    public enum BotState
    {
        GraceLoot,
        Scatter,
        Loot,
        EngageCombat,
        FleeAndHeal,
        Roam,
        EscapeZone,
        ContestAirDrop
    }

    /// <summary>
    /// Autonomous Free-For-All Hunger Games Bot AI:
    /// - During the 5s grace period: scrambles for Cornucopia chests/loot, then scatters outward.
    /// - After grace: opens chests, collects weapons & food, eats to heal/survive hunger,
    ///   and fights both other Bots and the Player using Sword (melee) and Bow (ranged).
    /// - Respects tree-cover Line-of-Sight (CoverVisibilitySystem) so hidden players/bots cannot be wallhacked.
    /// </summary>
    [RequireComponent(typeof(TopDownMover))]
    [RequireComponent(typeof(HealthSystem))]
    [RequireComponent(typeof(InventorySystem))]
    [RequireComponent(typeof(CombatController))]
    public class BotBrain : MonoBehaviour
    {
        [Header("Perception & Combat")]
        [SerializeField] private float visionRange = 12f;
        [SerializeField] private float rangedVisionRange = 14.5f;
        [SerializeField] private float lootSearchRange = 24f;
        [SerializeField] private float unarmedChestSearchRange = 80f;
        [SerializeField] private float unarmedFleeRange = 11.5f;
        [SerializeField] private float chestInteractRange = 1.65f;
        [SerializeField] private float closeRevealRadius = 3.5f;
        [SerializeField] private float aimJitterDegrees = 4.5f;
        [SerializeField] private float eatCooldownSeconds = 2.0f;
        [SerializeField] private float eatHoldSeconds = 0.45f;
        [SerializeField] private float obstacleLookAhead = 0.95f;
        [SerializeField] private float arenaHalfExtent = 91f;

        [Header("Elimination / Death Visual")]
        [SerializeField] private float deathAnimHoldSeconds = 0.65f;

        private TopDownMover _mover;
        private HealthSystem _health;
        private HungerSystem _hunger;
        private InventorySystem _inventory;
        private CombatController _combat;
        private BoyCharacterAnimator _animator;

        private BotState _state = BotState.GraceLoot;
        private Vector2 _scatterDirection = Vector2.right;
        private float _graceLootCutoff = 4.2f;

        private HealthSystem _targetEnemy;
        private LootChest _targetChest;
        private AirDropCrate _targetAirDrop;
        private LootPickup _targetPickup;
        private Vector2 _roamWaypoint;
        private bool _hasRoamWaypoint;

        private float _thinkTimer;
        private float _chestWaitTimer;
        private float _eatCooldownTimer;
        private float _eatHoldTimer;
        private bool _isEatingFood;
        private float _strafeSign = 1f;
        private float _strafeSwitchTimer;
        private float _stuckTimer;
        private Vector2 _lastCheckPos;
        private float _deathHideTimer;
        private bool _eliminated;
        private bool _subscribed;
        private int _seed;

        public BotState CurrentState => _state;
        public HealthSystem TargetEnemy => _targetEnemy;
        public bool IsEliminated => _eliminated;
        public bool IsEatingFood => _isEatingFood;
        public Vector2 ScatterDirection => _scatterDirection;

        public void Configure(Vector2 scatterDir, float arenaHalfSize = 23f, float revealRadius = 3.5f, int seedOffset = 0)
        {
            _scatterDirection = scatterDir.sqrMagnitude > 0.001f ? scatterDir.normalized : Vector2.right;
            arenaHalfExtent = Mathf.Max(8f, arenaHalfSize);
            closeRevealRadius = Mathf.Max(1.5f, revealRadius);
            _seed = seedOffset;
            _graceLootCutoff = 4.4f + (seedOffset % 5) * 0.25f; // sized for the wide r=16.5 spawn ring to reach the 10 center chests
            _strafeSign = (seedOffset % 2) == 0 ? 1f : -1f;
            _strafeSwitchTimer = 1.2f + (seedOffset % 4) * 0.35f;
            _thinkTimer = (seedOffset % 6) * 0.025f; // stagger AI scans across frames
            _lastCheckPos = transform.position;
            _state = MatchController.Instance != null && (MatchController.Instance.IsInGracePeriod || MatchController.Instance.IsInPreMatchCountdown)
                ? BotState.GraceLoot
                : BotState.Roam;
        }

        private void Awake()
        {
            CacheComponents();
            Subscribe();
        }

        private void OnDestroy()
        {
            if (_subscribed && _health != null)
            {
                _health.OnDied -= HandleDied;
            }
        }

        private void CacheComponents()
        {
            if (_mover == null) _mover = GetComponent<TopDownMover>();
            if (_health == null) _health = GetComponent<HealthSystem>();
            if (_hunger == null) _hunger = GetComponent<HungerSystem>();
            if (_inventory == null) _inventory = GetComponent<InventorySystem>();
            if (_combat == null) _combat = GetComponent<CombatController>();
            if (_animator == null) _animator = GetComponent<BoyCharacterAnimator>();
        }

        private void Subscribe()
        {
            if (_subscribed || _health == null)
            {
                return;
            }
            _health.OnDied += HandleDied;
            _subscribed = true;
        }

        private void HandleDied(DamageInfo info)
        {
            _eliminated = true;
            _isEatingFood = false;
            _eatHoldTimer = 0f;
            _deathHideTimer = deathAnimHoldSeconds;
            _targetEnemy = null;
            _targetChest = null;
            _targetAirDrop = null;
            _targetPickup = null;

            if (_mover != null)
            {
                _mover.StopImmediately();
            }

            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.enabled = false;
            }

            // Drop all carried weapons & food so the victor can loot them!
            if (_inventory != null)
            {
                _inventory.DropAllItems(transform.position);
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances AI decision making and steering. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            CacheComponents();
            Subscribe();

            if (_health != null && _health.IsDead)
            {
                HandleDeathVisualTimer(deltaTime);
                return;
            }

            if (!MatchController.IsMovementAllowedStatic || deltaTime <= 0f)
            {
                if (_mover != null)
                {
                    _mover.StopImmediately();
                }
                return;
            }

            if (_eatCooldownTimer > 0f) _eatCooldownTimer -= deltaTime;
            if (_chestWaitTimer > 0f) _chestWaitTimer -= deltaTime;
            if (_strafeSwitchTimer > 0f)
            {
                _strafeSwitchTimer -= deltaTime;
                if (_strafeSwitchTimer <= 0f)
                {
                    _strafeSign = -_strafeSign;
                    _strafeSwitchTimer = Random.Range(1.1f, 2.4f);
                }
            }

            HandleBotEating(deltaTime);

            _thinkTimer -= deltaTime;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = 0.15f;
                EvaluateState();
            }

            if (_mover != null && !_mover.IsKnockedBack)
            {
                ExecuteState(deltaTime);
            }
        }

        private void HandleDeathVisualTimer(float deltaTime)
        {
            if (_mover != null)
            {
                _mover.StopImmediately();
            }

            if (_deathHideTimer > 0f)
            {
                _deathHideTimer -= deltaTime;
                if (_deathHideTimer <= 0f)
                {
                    for (int i = 0; i < transform.childCount; i++)
                    {
                        transform.GetChild(i).gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Enforces the same eating rule as the player: the bot must switch to its food slot,
        /// hold the food item in hand (unable to attack while holding food), and consume strictly
        /// from the currently selected slot before switching back to a weapon.
        /// </summary>
        private void HandleBotEating(float deltaTime)
        {
            if (_inventory == null)
            {
                _isEatingFood = false;
                return;
            }

            if (_isEatingFood)
            {
                if (!(_inventory.SelectedItem is FoodData))
                {
                    _isEatingFood = false;
                    _eatHoldTimer = 0f;
                    return;
                }

                _eatHoldTimer -= deltaTime;
                if (_eatHoldTimer <= 0f)
                {
                    if (_inventory.ConsumeSelectedFood())
                    {
                        _eatCooldownTimer = eatCooldownSeconds;
                    }
                    _isEatingFood = false;
                    _eatHoldTimer = 0f;
                    EquipBestWeaponForDistance(_targetEnemy != null
                        ? Vector2.Distance(transform.position, _targetEnemy.transform.position)
                        : 2.5f);
                }
                return;
            }

            if (!_inventory.HasFood || _eatCooldownTimer > 0f)
            {
                return;
            }

            bool needHealth = _health != null && _health.Normalized < 0.72f;
            bool needHunger = _hunger != null && (_hunger.IsStarving || _hunger.Normalized < 0.45f);
            if (!needHealth && !needHunger)
            {
                return;
            }

            int foodSlot = _inventory.FindBestFoodSlot();
            if (foodSlot >= 0)
            {
                _inventory.SelectSlot(foodSlot);
                _isEatingFood = true;
                _eatHoldTimer = eatHoldSeconds;
            }
        }

        // ---------------------------------------------------------------- Decision FSM

        public void EvaluateState()
        {
            CacheComponents();
            Vector2 myPos = transform.position;
            bool hasWeapon = _inventory != null && _inventory.GetBestWeaponSlot() >= 0;

            // 1. Grace & Scatter period (first 5 seconds after match start)
            MatchController match = MatchController.Instance;
            if (match != null && match.IsInGracePeriod)
            {
                _targetEnemy = null;
                bool keepScrambling = match.MatchElapsedTime < _graceLootCutoff && !hasWeapon;
                if (keepScrambling)
                {
                    // Ranges sized for the wide spawn ring (r=16.5) so bots can sprint to the 10 center chests.
                    _targetPickup = FindBestPickup(myPos, 22f, true);
                    _targetChest = _targetPickup == null ? FindNearestClosedChest(myPos, 22f) : null;
                    if (_targetPickup != null || _targetChest != null)
                    {
                        _state = BotState.GraceLoot;
                        return;
                    }
                }

                // Scatter outward from Cornucopia so all 11 entities disperse!
                _targetPickup = FindBestPickup(myPos, 3.0f, !hasWeapon);
                _targetChest = null;
                _state = BotState.Scatter;
                return;
            }

            // 2. Scan visible enemies (respecting tree cover LOS!)
            bool hasRanged = HasRangedWeapon();
            float detectRange = hasRanged ? rangedVisionRange : visionRange;
            _targetEnemy = FindNearestVisibleEnemy(myPos, detectRange);

            // 2b. Storm: always get out of the storm; head for the next circle unless a fight is on.
            StormZone storm = StormZone.Instance;
            if (storm != null && storm.IsRunning &&
                (!storm.IsInside(myPos, 1f) || (_targetEnemy == null && !storm.IsInsideNext(myPos, 1f))))
            {
                _targetPickup = null;
                _targetChest = null;
                _state = BotState.EscapeZone;
                return;
            }

            // 3. Survival check: low HP or unarmed with a nearby enemy -> immediately flee to safety!
            bool lowHp = _health != null && _health.Normalized < 0.35f;
            if (_targetEnemy != null)
            {
                float enemyDist = Vector2.Distance(myPos, _targetEnemy.transform.position);
                if (lowHp || (!hasWeapon && enemyDist < unarmedFleeRange))
                {
                    _state = BotState.FleeAndHeal;
                    return;
                }
            }
            else if (lowHp && _inventory != null && _inventory.HasFood)
            {
                _state = BotState.FleeAndHeal;
                return;
            }

            // 4. Combat priority when armed and an enemy is visible (never swap off food while eating)
            if (hasWeapon && _targetEnemy != null)
            {
                if (_isEatingFood)
                {
                    _state = BotState.FleeAndHeal;
                    return;
                }
                float enemyDist = Vector2.Distance(myPos, _targetEnemy.transform.position);
                EquipBestWeaponForDistance(enemyDist);
                _state = BotState.EngageCombat;
                return;
            }

            // 4b. Air Drop contention: nearby selected bots rush to open & fight over the Air Drop,
            // and automatically return to normal behavior the moment it is opened.
            AirDropManager airDropMgr = AirDropManager.Instance;
            AirDropCrate activeDrop = airDropMgr != null ? airDropMgr.ActiveDrop : null;
            if (activeDrop != null && !activeDrop.IsOpen && airDropMgr.ShouldBotContest(this, activeDrop) && IsZoneSafe(activeDrop.transform.position))
            {
                _targetAirDrop = activeDrop;
                _targetChest = null;
                _targetPickup = null;
                _state = BotState.ContestAirDrop;
                return;
            }
            _targetAirDrop = null;

            // 5. Loot priority: unarmed bots aggressively hunt across a wide radius for weapons & unopened chests!
            bool wantFood = _inventory != null && (!_inventory.HasFood || (_hunger != null && _hunger.Normalized < 0.65f));
            float pickupRange = !hasWeapon ? Mathf.Max(lootSearchRange, 32f) : lootSearchRange;
            _targetPickup = FindBestPickup(myPos, pickupRange, !hasWeapon);
            if (_targetPickup != null && (!IsZoneSafe(_targetPickup.transform.position) || ChestTrapFog.IsPointInAnyFog(_targetPickup.transform.position)))
            {
                _targetPickup = null;
            }
            // If unarmed and only found food (not a weapon), prefer sprinting to an unopened chest for a weapon.
            if (!hasWeapon && _targetPickup != null && _targetPickup.Item.ItemType != ItemType.Weapon)
            {
                LootChest weaponChest = FindNearestSafeClosedChest(myPos, unarmedChestSearchRange);
                if (weaponChest != null)
                {
                    _targetPickup = null;
                    _targetChest = weaponChest;
                    _state = BotState.Loot;
                    return;
                }
            }
            if (_targetPickup != null)
            {
                _targetChest = null;
                _state = BotState.Loot;
                return;
            }

            if (!hasWeapon || wantFood)
            {
                float chestRange = !hasWeapon ? unarmedChestSearchRange : lootSearchRange;
                _targetChest = FindNearestSafeClosedChest(myPos, chestRange);
                if (_targetChest != null)
                {
                    _state = BotState.Loot;
                    return;
                }
            }

            // 6. Explore arena looking for chests or enemies
            _targetChest = null;
            _targetPickup = null;
            _state = BotState.Roam;
        }

        // ---------------------------------------------------------------- State Execution

        private void ExecuteState(float deltaTime)
        {
            Vector2 myPos = transform.position;
            TrackStuck(myPos, deltaTime);

            switch (_state)
            {
                case BotState.GraceLoot:
                    ExecuteLoot(myPos, true);
                    break;

                case BotState.Scatter:
                    if (_targetPickup != null && !_targetPickup.IsLaunching && _inventory.CanAccept(_targetPickup.Item))
                    {
                        SteerToward(myPos, _targetPickup.transform.position, true);
                    }
                    else
                    {
                        Vector2 scatterGoal = myPos + _scatterDirection * 8f;
                        SteerToward(myPos, ClampToArena(scatterGoal), true);
                    }
                    break;

                case BotState.Loot:
                    ExecuteLoot(myPos, _inventory.GetBestWeaponSlot() < 0);
                    break;

                case BotState.EngageCombat:
                    ExecuteCombat(myPos);
                    break;

                case BotState.FleeAndHeal:
                    ExecuteFlee(myPos);
                    break;

                case BotState.Roam:
                    ExecuteRoam(myPos);
                    break;

                case BotState.EscapeZone:
                    ExecuteEscapeZone(myPos);
                    break;

                case BotState.ContestAirDrop:
                    ExecuteContestAirDrop(myPos);
                    break;
            }
        }

        private void ExecuteContestAirDrop(Vector2 myPos)
        {
            if (ChestTrapFog.TryGetEscapeDirection(myPos, out Vector2 fogEscape, 0.35f))
            {
                SteerDirection(myPos, fogEscape, true, true);
                return;
            }

            AirDropManager airDropMgr = AirDropManager.Instance;
            if (_targetAirDrop == null || _targetAirDrop.IsOpen ||
                (airDropMgr != null && !airDropMgr.ShouldBotContest(this, _targetAirDrop)))
            {
                // Air Drop was opened or no longer valid -> immediately return to normal behavior.
                _targetAirDrop = null;
                _state = BotState.Roam;
                ExecuteRoam(myPos);
                return;
            }

            Vector2 dropPos = _targetAirDrop.transform.position;
            float dist = Vector2.Distance(myPos, dropPos);

            if (_targetAirDrop.IsLanded && dist <= chestInteractRange + 0.35f)
            {
                _targetAirDrop.TryOpen(gameObject);
                _targetAirDrop = null;
                _chestWaitTimer = 0.55f;
                _state = BotState.Loot;
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }

            if (_targetAirDrop.IsDescending && dist <= 2.0f)
            {
                // Circle slightly around the drop zone while waiting for touchdown.
                Vector2 toDrop = dropPos - myPos;
                Vector2 dir = toDrop.sqrMagnitude > 0.001f ? toDrop.normalized : Vector2.right;
                Vector2 orbit = new Vector2(-dir.y, dir.x) * _strafeSign;
                SteerDirection(myPos, orbit, false, true);
                return;
            }

            SteerToward(myPos, dropPos, true);
        }

        private void ExecuteLoot(Vector2 myPos, bool sprint)
        {
            // Step out of active trap chest fog immediately instead of standing inside it.
            if (ChestTrapFog.TryGetEscapeDirection(myPos, out Vector2 fogEscape, 0.35f))
            {
                SteerDirection(myPos, fogEscape, true, true);
                return;
            }

            // Collect ground pickup first if available
            if (_targetPickup != null && _inventory != null && _inventory.CanAccept(_targetPickup.Item))
            {
                if (_targetPickup.IsLaunching)
                {
                    _mover.SetMoveInput(Vector2.zero, false);
                    return;
                }
                SteerToward(myPos, _targetPickup.transform.position, sprint);
                return;
            }

            // Wait briefly right after opening a chest so ejected pickups finish their arc
            if (_chestWaitTimer > 0f)
            {
                LootPickup nearby = FindBestPickup(myPos, 4.5f, _inventory.GetBestWeaponSlot() < 0);
                if (nearby != null && !nearby.IsLaunching)
                {
                    _targetPickup = nearby;
                    _chestWaitTimer = 0f;
                    SteerToward(myPos, nearby.transform.position, sprint);
                    return;
                }
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }

            // Walk to and open closed chest
            if (_targetChest != null && !_targetChest.IsOpen)
            {
                float dist = Vector2.Distance(myPos, _targetChest.transform.position);
                if (dist <= chestInteractRange)
                {
                    _targetChest.TryOpen(gameObject);
                    _targetChest = null;
                    _chestWaitTimer = 0.55f;
                    _mover.SetMoveInput(Vector2.zero, false);
                    return;
                }
                SteerToward(myPos, _targetChest.transform.position, sprint);
                return;
            }

            ExecuteRoam(myPos);
        }

        private void ExecuteCombat(Vector2 myPos)
        {
            if (_targetEnemy == null || _targetEnemy.IsDead)
            {
                _targetEnemy = null;
                _state = BotState.Roam;
                return;
            }

            if (_isEatingFood)
            {
                ExecuteFlee(myPos);
                return;
            }

            Vector2 enemyPos = _targetEnemy.transform.position;
            float dist = Vector2.Distance(myPos, enemyPos);
            EquipBestWeaponForDistance(dist);

            WeaponData weapon = _combat != null ? _combat.ActiveWeapon : null;
            if (weapon == null)
            {
                _state = BotState.FleeAndHeal;
                return;
            }

            Vector2 toEnemy = enemyPos - myPos;
            Vector2 dirToEnemy = toEnemy.sqrMagnitude > 0.0001f ? toEnemy.normalized : Vector2.right;

            // Aim with slight natural jitter for fair ranged duels
            Vector2 aimDir = weapon.IsRanged ? Rotate(dirToEnemy, Mathf.Sin(Time.time * 3.7f + _seed) * aimJitterDegrees) : dirToEnemy;
            _mover.SetAimPoint(myPos + aimDir * Mathf.Max(dist, 2f));

            bool lineClear = !Projectile.IsLineBlocked(_combat.HandPosition, enemyPos);

            if (weapon.IsRanged)
            {
                // Bow tactics: kite at medium distance, strafe sideways, fire when unobstructed
                Vector2 strafe = new Vector2(-dirToEnemy.y, dirToEnemy.x) * _strafeSign;
                Vector2 moveDir;
                bool sprint = false;

                if (!lineClear)
                {
                    moveDir = (dirToEnemy * 0.7f + strafe * 0.7f).normalized;
                }
                else if (dist < 3.6f)
                {
                    moveDir = (-dirToEnemy * 0.8f + strafe * 0.55f).normalized;
                    sprint = true;
                }
                else if (dist > 8.2f)
                {
                    moveDir = (dirToEnemy * 0.85f + strafe * 0.35f).normalized;
                    sprint = dist > 10f;
                }
                else
                {
                    moveDir = strafe;
                }

                SteerDirection(myPos, moveDir, sprint, false);

                if (lineClear && dist <= weapon.range * 0.88f)
                {
                    _combat.TryAttack();
                }
            }
            else
            {
                // Sword tactics: close in with slight strafe, swing when inside visual tip reach
                float effectiveReach = _combat.GetEffectiveMeleeRange(weapon) + _combat.TargetBodyRadius;
                Vector2 strafe = new Vector2(-dirToEnemy.y, dirToEnemy.x) * (_strafeSign * 0.32f);
                Vector2 desiredDir = dist > effectiveReach * 0.72f
                    ? (dirToEnemy + strafe).normalized
                    : strafe.normalized;

                bool sprint = dist > 3.2f && (_hunger == null || _hunger.Normalized > 0.25f);
                SteerDirection(myPos, desiredDir, sprint, false);

                if (lineClear && dist <= effectiveReach * 0.96f)
                {
                    _combat.TryAttack();
                }
            }
        }

        private void ExecuteFlee(Vector2 myPos)
        {
            Vector2 awayDir;
            if (_targetEnemy != null && !_targetEnemy.IsDead)
            {
                Vector2 diff = myPos - (Vector2)_targetEnemy.transform.position;
                awayDir = diff.sqrMagnitude > 0.001f ? diff.normalized : _scatterDirection;
            }
            else
            {
                awayDir = myPos.magnitude > arenaHalfExtent * 0.7f ? -myPos.normalized : _scatterDirection;
            }

            SteerDirection(myPos, awayDir, true, true);
        }

        private void ExecuteEscapeZone(Vector2 myPos)
        {
            StormZone storm = StormZone.Instance;
            if (storm == null || !storm.IsRunning)
            {
                ExecuteRoam(myPos);
                return;
            }

            // Aim a little inside the next circle on our side of it (also inside the current one).
            Vector2 fromCenter = myPos - storm.NextCenter;
            Vector2 goal = fromCenter.sqrMagnitude > 0.01f
                ? storm.NextCenter + fromCenter.normalized * storm.NextRadius * 0.6f
                : storm.NextCenter;
            SteerToward(myPos, goal, true);
            _hasRoamWaypoint = false;
        }

        /// <summary>False for loot/waypoints the storm will cover, so bots don't walk back out.</summary>
        private static bool IsZoneSafe(Vector2 point)
        {
            StormZone storm = StormZone.Instance;
            return storm == null || storm.IsInsideNext(point, 1.5f);
        }

        private void ExecuteRoam(Vector2 myPos)
        {
            if (!_hasRoamWaypoint || Vector2.Distance(myPos, _roamWaypoint) < 1.6f)
            {
                PickNewRoamWaypoint(myPos);
            }

            SteerToward(myPos, _roamWaypoint, false);
        }

        // ---------------------------------------------------------------- Perception Helpers

        /// <summary>
        /// Finds the closest visible enemy (Player or another Bot), honoring tree-cover LOS
        /// via CoverVisibilitySystem.IsOccludedByTrees so hidden combatants stay concealed.
        /// </summary>
        public HealthSystem FindNearestVisibleEnemy(Vector2 origin, float maxRange)
        {
            float bestDistSq = maxRange * maxRange;
            HealthSystem best = null;

            IReadOnlyList<HealthSystem> pool = MatchController.Instance != null && MatchController.Instance.TotalCombatants > 0
                ? MatchController.Instance.Combatants
                : null;

            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    EvaluateCandidate(origin, pool[i], ref bestDistSq, ref best);
                }
            }
            else
            {
                // Fallback for isolated EditMode tests without a MatchController
                Collider2D[] hits = Physics2D.OverlapCircleAll(origin, maxRange, GameLayers.CombatantMask);
                for (int i = 0; i < hits.Length; i++)
                {
                    HealthSystem candidate = Projectile.FindHealth(hits[i]);
                    EvaluateCandidate(origin, candidate, ref bestDistSq, ref best);
                }
            }

            return best;
        }

        private void EvaluateCandidate(Vector2 origin, HealthSystem candidate, ref float bestDistSq, ref HealthSystem best)
        {
            if (candidate == null || candidate.gameObject == gameObject || candidate.IsDead)
            {
                return;
            }

            Vector2 pos = candidate.transform.position;
            float dSq = (pos - origin).sqrMagnitude;
            if (dSq >= bestDistSq)
            {
                return;
            }

            // Fair tree cover check: cannot spot targets hidden behind trees outside close reveal range!
            if (CoverVisibilitySystem.IsOccludedByTrees(origin, pos, closeRevealRadius))
            {
                return;
            }

            bestDistSq = dSq;
            best = candidate;
        }

        private LootPickup FindBestPickup(Vector2 origin, float maxRange, bool prioritizeWeapons)
        {
            if (_inventory == null)
            {
                return null;
            }

            IReadOnlyList<LootPickup> all = LootPickup.All;
            LootPickup best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < all.Count; i++)
            {
                LootPickup p = all[i];
                if (p == null || p.Item == null || !p.CanBeCollectedBy(gameObject))
                {
                    continue;
                }
                if (!_inventory.CanAccept(p.Item))
                {
                    continue;
                }

                // Skip duplicate weapon of the exact same type if already owned
                if (p.Item.ItemType == ItemType.Weapon && _inventory.CountOf(p.Item) > 0)
                {
                    continue;
                }

                float dist = Vector2.Distance(origin, p.transform.position);
                if (dist > maxRange)
                {
                    continue;
                }

                float score = dist;
                if (p.Item is WeaponData wd)
                {
                    score *= wd.legendary ? 0.15f : (prioritizeWeapons ? 0.35f : 0.75f);
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            return best;
        }

        private LootChest FindNearestSafeClosedChest(Vector2 origin, float maxRange)
        {
            IReadOnlyList<LootChest> all = LootChest.All;
            LootChest best = null;
            float bestDistSq = maxRange * maxRange;

            for (int i = 0; i < all.Count; i++)
            {
                LootChest c = all[i];
                if (c == null || c.IsOpen)
                {
                    continue;
                }

                Vector2 chestPos = c.transform.position;
                if (!IsZoneSafe(chestPos) || ChestTrapFog.IsPointInAnyFog(chestPos))
                {
                    continue;
                }

                float dSq = (chestPos - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = c;
                }
            }

            return best;
        }

        private LootChest FindNearestClosedChest(Vector2 origin, float maxRange)
        {
            IReadOnlyList<LootChest> all = LootChest.All;
            LootChest best = null;
            float bestDistSq = maxRange * maxRange;

            for (int i = 0; i < all.Count; i++)
            {
                LootChest c = all[i];
                if (c == null || c.IsOpen)
                {
                    continue;
                }

                float dSq = ((Vector2)c.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = c;
                }
            }

            return best;
        }

        private bool HasRangedWeapon()
        {
            if (_inventory == null) return false;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                InventorySlot slot = _inventory.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.Item is WeaponData w && w.IsRanged && _inventory.HasAmmoFor(w))
                {
                    return true;
                }
            }
            return false;
        }

        private void EquipBestWeaponForDistance(float distanceToEnemy)
        {
            if (_inventory == null) return;

            int bestMeleeSlot = -1;
            float bestMeleeDps = float.MinValue;
            int bowSlot = -1;
            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                InventorySlot slot = _inventory.GetSlot(i);
                if (slot == null || slot.IsEmpty || !(slot.Item is WeaponData w) || !_inventory.HasAmmoFor(w))
                {
                    continue;
                }
                if (w.IsRanged)
                {
                    bowSlot = i;
                }
                else if (w.DamagePerSecond > bestMeleeDps)
                {
                    bestMeleeDps = w.DamagePerSecond;
                    bestMeleeSlot = i;
                }
            }

            int chosen = -1;
            if (distanceToEnemy > 3.3f && bowSlot >= 0)
            {
                chosen = bowSlot;
            }
            else if (bestMeleeSlot >= 0)
            {
                chosen = bestMeleeSlot;
            }
            else if (bowSlot >= 0)
            {
                chosen = bowSlot;
            }
            else
            {
                chosen = _inventory.GetBestWeaponSlot();
            }

            if (chosen >= 0 && _inventory.SelectedIndex != chosen)
            {
                _inventory.SelectSlot(chosen);
            }
        }

        // ---------------------------------------------------------------- Steering & Obstacle Avoidance

        private void SteerToward(Vector2 myPos, Vector2 targetPos, bool sprint)
        {
            Vector2 delta = targetPos - myPos;
            if (delta.sqrMagnitude < 0.04f)
            {
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }
            SteerDirection(myPos, delta.normalized, sprint, true);
        }

        private void SteerDirection(Vector2 myPos, Vector2 desiredDir, bool sprint, bool aimAlongMove)
        {
            Vector2 dir = desiredDir.sqrMagnitude > 0.0001f ? desiredDir.normalized : Vector2.right;

            if (IsPathBlocked(myPos, dir))
            {
                Vector2 clear = FindClearDirection(myPos, dir);
                if (clear.sqrMagnitude > 0.001f)
                {
                    dir = clear;
                }
                else
                {
                    _hasRoamWaypoint = false;
                }
            }

            // Conserve hunger if low unless fleeing or in grace sprint
            bool allowSprint = sprint && (_hunger == null || _hunger.Normalized > 0.18f || _state == BotState.FleeAndHeal);
            _mover.SetMoveInput(dir, allowSprint);
            if (aimAlongMove)
            {
                _mover.SetAimDirection(dir);
            }
        }

        private bool IsPathBlocked(Vector2 origin, Vector2 direction)
        {
            RaycastHit2D hit = Physics2D.CircleCast(
                origin,
                CharacterFactory.BodyRadius * 0.78f,
                direction,
                obstacleLookAhead,
                GameLayers.ObstacleMask
            );
            return hit.collider != null;
        }

        private Vector2 FindClearDirection(Vector2 origin, Vector2 blockedDir)
        {
            float[] angles = { 40f, -40f, 80f, -80f, 125f, -125f, 170f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 candidate = Rotate(blockedDir, angles[i] * _strafeSign);
                if (!IsPathBlocked(origin, candidate))
                {
                    return candidate.normalized;
                }
            }
            return Vector2.zero;
        }

        private void TrackStuck(Vector2 myPos, float deltaTime)
        {
            if (_mover.MoveInput.sqrMagnitude < 0.05f)
            {
                _stuckTimer = 0f;
                _lastCheckPos = myPos;
                return;
            }

            if ((myPos - _lastCheckPos).sqrMagnitude < 0.0004f)
            {
                _stuckTimer += deltaTime;
                if (_stuckTimer > 0.55f)
                {
                    _strafeSign = -_strafeSign;
                    _hasRoamWaypoint = false;
                    _targetChest = null;
                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = 0f;
                _lastCheckPos = myPos;
            }
        }

        private void PickNewRoamWaypoint(Vector2 myPos)
        {
            float maxStep = Mathf.Min(arenaHalfExtent, 36f);
            float minStep = Mathf.Min(12f, maxStep * 0.4f);
            for (int attempt = 0; attempt < 14; attempt++)
            {
                Vector2 candidate;
                if (arenaHalfExtent > 38f && attempt < 10)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float dist = Random.Range(minStep, maxStep);
                    candidate = ClampToArena(myPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist);
                }
                else
                {
                    candidate = new Vector2(
                        Random.Range(-arenaHalfExtent, arenaHalfExtent),
                        Random.Range(-arenaHalfExtent, arenaHalfExtent)
                    );
                }

                if (Vector2.Distance(candidate, myPos) > 5f && IsZoneSafe(candidate) &&
                    Physics2D.OverlapCircle(candidate, 0.7f, GameLayers.ObstacleMask) == null)
                {
                    _roamWaypoint = candidate;
                    _hasRoamWaypoint = true;
                    return;
                }
            }
            _roamWaypoint = ClampToArena(myPos + _scatterDirection * 6f);
            _hasRoamWaypoint = true;
        }

        private Vector2 ClampToArena(Vector2 p)
        {
            return new Vector2(
                Mathf.Clamp(p.x, -arenaHalfExtent, arenaHalfExtent),
                Mathf.Clamp(p.y, -arenaHalfExtent, arenaHalfExtent)
            );
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
