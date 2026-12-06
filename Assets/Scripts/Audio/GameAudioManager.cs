using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sukiboys.Audio
{
    /// <summary>
    /// Centralized audio manager for combat, inventory, survival, UI, and world ambience.
    /// Automatically loads numbered SFX clips from Assets/Resources/Audio/ so gameplay works
    /// out-of-the-box without manual scene wiring, while also supporting Inspector overrides.
    /// </summary>
    public class GameAudioManager : MonoBehaviour
    {
        private const string AudioResourcesPrefix = "Audio/";
        private const string AudioAltsResourcesFolder = "Audio/alts";
        private const int SfxPoolSize = 12;

        [Header("Master & Category Volumes")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float uiVolume = 0.70f;
        [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.75f;

        [Header("2D Spatial Hearing")]
        [SerializeField] private float fullHearingRange = 3.0f;
        [SerializeField] private float maxHearingRange = 16.0f;

        [Header("SFX Clips (Auto-loaded from Resources/Audio)")]
        [SerializeField] private AudioClip swordSwingClip;              // 01 (optional/missing)
        [SerializeField] private AudioClip meleeHitImpactClip;          // 02
        [SerializeField] private AudioClip bowReleaseClip;              // 03
        [SerializeField] private AudioClip arrowHitCombatantClip;       // 04
        [SerializeField] private AudioClip arrowHitObstacleClip;        // 05
        [SerializeField] private AudioClip playerTakeDamageClip;        // 06
        [SerializeField] private AudioClip playerDeathClip;             // 07
        [SerializeField] private AudioClip[] deathAltClips;             // 07 alts
        [SerializeField] private AudioClip trainingDummyHitKoClip;      // 08
        [SerializeField] private AudioClip chestOpenLootEjectClip;      // 09
        [SerializeField] private AudioClip itemPickupClip;              // 10 (optional/missing)
        [SerializeField] private AudioClip foodEatingClip;              // 11
        [SerializeField] private AudioClip footstepsLoopClip;           // 12
        [SerializeField] private AudioClip starvationWarningClip;       // 13 (optional/missing)
        [SerializeField] private AudioClip slotSwitchClickClip;         // 14
        [SerializeField] private AudioClip weaponEquipClip;             // 15 (optional/missing)
        [SerializeField] private AudioClip dropSwapItemClip;            // 16 (optional/missing)
        [SerializeField] private AudioClip gameOverStingClip;           // 17
        [SerializeField] private AudioClip playAgainClickClip;          // 18
        [SerializeField] private AudioClip forestAmbienceLoopClip;      // 19
        [SerializeField] private AudioClip waterAmbienceLoopClip;       // 20
        [SerializeField] private AudioClip leafRustleClip;              // 21
        [SerializeField] private AudioClip lootGlowShimmerClip;         // 22
        [SerializeField] private AudioClip dummyRespawnPopClip;         // 23
        [SerializeField] private AudioClip promptTickClip;              // 24
        [SerializeField] private AudioClip promptBuzzClip;              // 24 alt
        [SerializeField] private AudioClip trapGasLeakClip;             // 25
        [SerializeField] private AudioClip poisonBubbleClip;            // 26

        public static GameAudioManager Instance { get; private set; }

        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;
        private AudioSource _uiSource;
        private AudioSource _forestSource;
        private AudioSource _waterSource;
        private AudioSource _footstepsSource;
        private AudioSource _shimmerSource;

        private Transform _playerTransform;
        private TopDownMover _playerMover;
        private HealthSystem _playerHealth;
        private HungerSystem _playerHunger;
        private InventorySystem _playerInventory;

        private readonly List<Vector2> _waterSamplePoints = new List<Vector2>();
        private float _lastLeafRustleTime = -10f;
        private float _lastPromptBuzzTime = -10f;
        private bool _clipsLoaded;
        private bool _subscribedGlobals;

        // Public clip accessors for verification & tests
        public AudioClip MeleeHitImpactClip => meleeHitImpactClip;
        public AudioClip BowReleaseClip => bowReleaseClip;
        public AudioClip ArrowHitCombatantClip => arrowHitCombatantClip;
        public AudioClip ArrowHitObstacleClip => arrowHitObstacleClip;
        public AudioClip PlayerTakeDamageClip => playerTakeDamageClip;
        public AudioClip PlayerDeathClip => playerDeathClip;
        public AudioClip TrainingDummyHitKoClip => trainingDummyHitKoClip;
        public AudioClip ChestOpenLootEjectClip => chestOpenLootEjectClip;
        public AudioClip FoodEatingClip => foodEatingClip;
        public AudioClip FootstepsLoopClip => footstepsLoopClip;
        public AudioClip SlotSwitchClickClip => slotSwitchClickClip;
        public AudioClip GameOverStingClip => gameOverStingClip;
        public AudioClip PlayAgainClickClip => playAgainClickClip;
        public AudioClip ForestAmbienceLoopClip => forestAmbienceLoopClip;
        public AudioClip WaterAmbienceLoopClip => waterAmbienceLoopClip;
        public AudioClip LeafRustleClip => leafRustleClip;
        public AudioClip LootGlowShimmerClip => lootGlowShimmerClip;
        public AudioClip DummyRespawnPopClip => dummyRespawnPopClip;
        public AudioClip PromptTickClip => promptTickClip;
        public AudioClip PromptBuzzClip => promptBuzzClip;
        public AudioClip TrapGasLeakClip => trapGasLeakClip;
        public AudioClip PoisonBubbleClip => poisonBubbleClip;
        public int DeathAltCount => deathAltClips != null ? deathAltClips.Length : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static GameAudioManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            GameAudioManager existing = FindFirstObjectByType<GameAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                existing.InitializeIfNeeded();
                return existing;
            }

            GameObject go = new GameObject("GameAudioManager");
            GameAudioManager manager = go.AddComponent<GameAudioManager>();
            manager.InitializeIfNeeded();
            return manager;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            UnbindPlayer();
            UnsubscribeGlobalEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void InitializeIfNeeded()
        {
            if (!_clipsLoaded)
            {
                LoadClipsFromResources();
                _clipsLoaded = true;
            }

            EnsureAudioSources();
            SubscribeGlobalEvents();

            if (Application.isPlaying && _forestSource != null && forestAmbienceLoopClip != null && !_forestSource.isPlaying)
            {
                _forestSource.clip = forestAmbienceLoopClip;
                _forestSource.volume = 0.14f * ambienceVolume * masterVolume;
                _forestSource.Play();
            }
        }

        public void BindPlayer(GameObject player, Tilemap waterTilemap = null)
        {
            InitializeIfNeeded();
            UnbindPlayer();

            if (player != null)
            {
                _playerTransform = player.transform;
                _playerMover = player.GetComponent<TopDownMover>();
                _playerHealth = player.GetComponent<HealthSystem>();
                _playerHunger = player.GetComponent<HungerSystem>();
                _playerInventory = player.GetComponent<InventorySystem>();

                if (_playerInventory != null)
                {
                    _playerInventory.OnSelectedSlotChanged += HandlePlayerSlotChanged;
                }
                if (_playerHunger != null)
                {
                    _playerHunger.OnStarvingChanged += HandlePlayerStarvingChanged;
                }
            }

            CacheWaterSamplePoints(waterTilemap);
        }

        private void UnbindPlayer()
        {
            if (_playerInventory != null)
            {
                _playerInventory.OnSelectedSlotChanged -= HandlePlayerSlotChanged;
            }
            if (_playerHunger != null)
            {
                _playerHunger.OnStarvingChanged -= HandlePlayerStarvingChanged;
            }
            _playerTransform = null;
            _playerMover = null;
            _playerHealth = null;
            _playerHunger = null;
            _playerInventory = null;
        }

        private void SubscribeGlobalEvents()
        {
            if (_subscribedGlobals)
            {
                return;
            }
            HealthSystem.OnAnyDamaged += HandleAnyDamaged;
            HealthSystem.OnAnyDied += HandleAnyDied;
            HungerSystem.OnAnyAteFood += HandleAnyAteFood;
            PoisonEffect.OnAnyPoisonApplied += HandleAnyPoisonApplied;
            _subscribedGlobals = true;
        }

        private void UnsubscribeGlobalEvents()
        {
            if (!_subscribedGlobals)
            {
                return;
            }
            HealthSystem.OnAnyDamaged -= HandleAnyDamaged;
            HealthSystem.OnAnyDied -= HandleAnyDied;
            HungerSystem.OnAnyAteFood -= HandleAnyAteFood;
            PoisonEffect.OnAnyPoisonApplied -= HandleAnyPoisonApplied;
            _subscribedGlobals = false;
        }

        private void LoadClipsFromResources()
        {
            if (swordSwingClip == null) swordSwingClip = LoadClip("01_sword_swing", "01_sword_swing_whoosh");
            if (meleeHitImpactClip == null) meleeHitImpactClip = LoadClip("02_melee_hit_impact");
            if (bowReleaseClip == null) bowReleaseClip = LoadClip("03_bow_release", "03_bow_release_SUBSTITUTE");
            if (arrowHitCombatantClip == null) arrowHitCombatantClip = LoadClip("04_arrow_hit_combatant", "04_arrow_hit_combatant_SUBSTITUTE");
            if (arrowHitObstacleClip == null) arrowHitObstacleClip = LoadClip("05_arrow_hit_obstacle", "05_arrow_hit_obstacle_SUBSTITUTE");
            if (playerTakeDamageClip == null) playerTakeDamageClip = LoadClip("06_player_take_damage");
            if (playerDeathClip == null) playerDeathClip = LoadClip("07_player_death");
            if (deathAltClips == null || deathAltClips.Length == 0)
            {
                deathAltClips = Resources.LoadAll<AudioClip>(AudioAltsResourcesFolder);
            }
            if (trainingDummyHitKoClip == null) trainingDummyHitKoClip = LoadClip("08_training_dummy_hit_ko");
            if (chestOpenLootEjectClip == null) chestOpenLootEjectClip = LoadClip("09_chest_open_loot_eject");
            if (itemPickupClip == null) itemPickupClip = LoadClip("10_item_pickup");
            if (foodEatingClip == null) foodEatingClip = LoadClip("11_food_eating");
            if (footstepsLoopClip == null) footstepsLoopClip = LoadClip("12_footsteps");
            if (starvationWarningClip == null) starvationWarningClip = LoadClip("13_starvation_warning");
            if (slotSwitchClickClip == null) slotSwitchClickClip = LoadClip("14_slot_switch_click");
            if (weaponEquipClip == null) weaponEquipClip = LoadClip("15_weapon_equip");
            if (dropSwapItemClip == null) dropSwapItemClip = LoadClip("16_drop_swap_item");
            if (gameOverStingClip == null) gameOverStingClip = LoadClip("17_game_over_sting");
            if (playAgainClickClip == null) playAgainClickClip = LoadClip("18_play_again_button_click");
            if (forestAmbienceLoopClip == null) forestAmbienceLoopClip = LoadClip("19_forest_wind_birds_loop");
            if (waterAmbienceLoopClip == null) waterAmbienceLoopClip = LoadClip("20_river_lake_water_loop");
            if (leafRustleClip == null) leafRustleClip = LoadClip("21_leaf_rustle");
            if (lootGlowShimmerClip == null) lootGlowShimmerClip = LoadClip("22_loot_glow_shimmer");
            if (dummyRespawnPopClip == null) dummyRespawnPopClip = LoadClip("23_dummy_respawn_pop");
            if (promptTickClip == null) promptTickClip = LoadClip("24_prompt_tick");
            if (promptBuzzClip == null) promptBuzzClip = LoadClip("24_prompt_buzz_alt");
            if (trapGasLeakClip == null) trapGasLeakClip = LoadClip("25_trap_gas_leak");
            if (poisonBubbleClip == null) poisonBubbleClip = LoadClip("26_poison_bubble");
        }

        private static AudioClip LoadClip(params string[] candidateNames)
        {
            for (int i = 0; i < candidateNames.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(AudioResourcesPrefix + candidateNames[i]);
                if (clip != null)
                {
                    return clip;
                }
            }
            return null;
        }

        private void EnsureAudioSources()
        {
            if (_sfxPool == null || _sfxPool.Length != SfxPoolSize)
            {
                _sfxPool = new AudioSource[SfxPoolSize];
                for (int i = 0; i < SfxPoolSize; i++)
                {
                    _sfxPool[i] = CreateChildSource($"SfxPool_{i:00}", false);
                }
            }

            if (_uiSource == null)
            {
                _uiSource = CreateChildSource("UiAudio", false);
                _uiSource.ignoreListenerPause = true;
            }
            if (_forestSource == null)
            {
                _forestSource = CreateChildSource("ForestAmbience", true);
            }
            if (_waterSource == null)
            {
                _waterSource = CreateChildSource("WaterAmbience", true);
            }
            if (_footstepsSource == null)
            {
                _footstepsSource = CreateChildSource("FootstepsLoop", true);
            }
            if (_shimmerSource == null)
            {
                _shimmerSource = CreateChildSource("LootShimmerLoop", true);
            }
        }

        private AudioSource CreateChildSource(string childName, bool loop)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
            }

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null)
            {
                src = go.AddComponent<AudioSource>();
            }
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f; // 2D playback with manual distance attenuation + stereo pan
            return src;
        }

        private void CacheWaterSamplePoints(Tilemap waterTilemap)
        {
            _waterSamplePoints.Clear();
            if (waterTilemap == null)
            {
                return;
            }

            BoundsInt bounds = waterTilemap.cellBounds;
            int maxSpan = Mathf.Max(bounds.size.x, bounds.size.y);
            int step = maxSpan > 120 ? 4 : (maxSpan > 70 ? 3 : 2);
            for (int x = bounds.xMin; x < bounds.xMax; x += step)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y += step)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (waterTilemap.HasTile(cell))
                    {
                        Vector3 world = waterTilemap.GetCellCenterWorld(cell);
                        _waterSamplePoints.Add(new Vector2(world.x, world.y));
                    }
                }
            }
        }

        // ---------------------------------------------------------------- Continuous Loops

        private void Update()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            UpdateFootstepsLoop(Time.deltaTime);
            UpdateWaterAmbienceLoop(Time.deltaTime);
            UpdateLootShimmerLoop(Time.deltaTime);
        }

        private void UpdateFootstepsLoop(float deltaTime)
        {
            if (_footstepsSource == null || footstepsLoopClip == null)
            {
                return;
            }

            bool moving = GameplayState.IsActive
                && _playerMover != null
                && (_playerHealth == null || !_playerHealth.IsDead)
                && _playerMover.MoveInput.sqrMagnitude > 0.05f;

            bool sprinting = moving && _playerMover.IsSprinting;
            float targetVol = moving ? (sprinting ? 0.50f : 0.36f) * sfxVolume * masterVolume : 0f;
            float targetPitch = sprinting ? 1.24f : 1.0f;

            if (moving && !_footstepsSource.isPlaying)
            {
                _footstepsSource.clip = footstepsLoopClip;
                _footstepsSource.pitch = targetPitch;
                _footstepsSource.Play();
            }

            _footstepsSource.volume = Mathf.MoveTowards(_footstepsSource.volume, targetVol, 5f * deltaTime);
            _footstepsSource.pitch = Mathf.MoveTowards(_footstepsSource.pitch, targetPitch, 4f * deltaTime);

            if (!moving && _footstepsSource.isPlaying && _footstepsSource.volume <= 0.005f)
            {
                _footstepsSource.Pause();
            }
        }

        private void UpdateWaterAmbienceLoop(float deltaTime)
        {
            if (_waterSource == null || waterAmbienceLoopClip == null || _playerTransform == null || _waterSamplePoints.Count == 0)
            {
                return;
            }

            Vector2 playerPos = _playerTransform.position;
            float nearestSq = float.MaxValue;
            Vector2 nearestWater = playerPos;
            for (int i = 0; i < _waterSamplePoints.Count; i++)
            {
                float dSq = (_waterSamplePoints[i] - playerPos).sqrMagnitude;
                if (dSq < nearestSq)
                {
                    nearestSq = dSq;
                    nearestWater = _waterSamplePoints[i];
                }
            }

            float dist = Mathf.Sqrt(nearestSq);
            float proximity = 1f - Mathf.SmoothStep(2.0f, 14.0f, dist);
            float targetVol = proximity * 0.28f * ambienceVolume * masterVolume;

            if (targetVol > 0.005f && !_waterSource.isPlaying)
            {
                _waterSource.clip = waterAmbienceLoopClip;
                _waterSource.Play();
            }

            _waterSource.volume = Mathf.MoveTowards(_waterSource.volume, targetVol, 0.8f * deltaTime);
            _waterSource.panStereo = Mathf.Clamp((nearestWater.x - playerPos.x) / 12f, -0.55f, 0.55f);

            if (targetVol <= 0.005f && _waterSource.isPlaying && _waterSource.volume <= 0.005f)
            {
                _waterSource.Pause();
            }
        }

        private void UpdateLootShimmerLoop(float deltaTime)
        {
            if (_shimmerSource == null || lootGlowShimmerClip == null || _playerTransform == null)
            {
                return;
            }

            Vector2 playerPos = _playerTransform.position;
            float nearestSq = float.MaxValue;
            Vector2 nearestPos = playerPos;
            var pickups = LootPickup.All;
            for (int i = 0; i < pickups.Count; i++)
            {
                LootPickup p = pickups[i];
                if (p == null || p.Item == null || p.Item.ItemType != ItemType.Weapon || p.IsLaunching)
                {
                    continue;
                }
                float dSq = ((Vector2)p.transform.position - playerPos).sqrMagnitude;
                if (dSq < nearestSq)
                {
                    nearestSq = dSq;
                    nearestPos = p.transform.position;
                }
            }

            float targetVol = 0f;
            if (nearestSq < 6.5f * 6.5f)
            {
                float dist = Mathf.Sqrt(nearestSq);
                float proximity = 1f - Mathf.SmoothStep(1.2f, 6.5f, dist);
                targetVol = proximity * 0.16f * sfxVolume * masterVolume;
            }

            if (targetVol > 0.004f && !_shimmerSource.isPlaying)
            {
                _shimmerSource.clip = lootGlowShimmerClip;
                _shimmerSource.Play();
            }

            _shimmerSource.volume = Mathf.MoveTowards(_shimmerSource.volume, targetVol, 0.9f * deltaTime);
            _shimmerSource.panStereo = Mathf.Clamp((nearestPos.x - playerPos.x) / 8f, -0.6f, 0.6f);

            if (targetVol <= 0.004f && _shimmerSource.isPlaying && _shimmerSource.volume <= 0.004f)
            {
                _shimmerSource.Pause();
            }
        }

        // ---------------------------------------------------------------- Event Handlers

        private void HandleAnyDamaged(HealthSystem target, DamageInfo info)
        {
            if (!Application.isPlaying || target == null)
            {
                return;
            }

            // Starvation, the storm, and trap chest fog drain health every frame; skip hurt grunt spam for those ticks.
            if (info.Cause == HungerSystem.StarvationCause
                || info.Cause == World.StormZone.DamageCause
                || info.Cause == World.ChestTrapFog.DamageCause)
            {
                return;
            }

            if (target.GetComponent<TrainingDummy>() != null)
            {
                PlayWorldSfx(trainingDummyHitKoClip, target.transform.position, 0.72f, 0.96f, 1.08f);
                return;
            }

            bool isPlayer = _playerHealth != null && target == _playerHealth;
            if (isPlayer)
            {
                Play2DSfx(playerTakeDamageClip, 0.80f, 0.94f, 1.06f);
            }
            else
            {
                PlayWorldSfx(playerTakeDamageClip, target.transform.position, 0.65f, 0.90f, 1.12f);
            }
        }

        private void HandleAnyDied(HealthSystem target, DamageInfo info)
        {
            if (!Application.isPlaying || target == null)
            {
                return;
            }

            if (target.GetComponent<TrainingDummy>() != null)
            {
                PlayWorldSfx(trainingDummyHitKoClip, target.transform.position, 0.88f, 0.74f, 0.84f);
                return;
            }

            bool isPlayer = _playerHealth != null && target == _playerHealth;
            if (isPlayer)
            {
                Play2DSfx(playerDeathClip, 0.92f, 0.98f, 1.02f);
                return;
            }

            // Bots use varied death clips from the alts set (falling back to playerDeathClip).
            AudioClip botDeathClip = PickBotDeathClip();
            PlayWorldSfx(botDeathClip, target.transform.position, 0.78f, 0.92f, 1.08f);
        }

        private AudioClip PickBotDeathClip()
        {
            if (deathAltClips != null && deathAltClips.Length > 0)
            {
                int idx = Random.Range(0, deathAltClips.Length);
                if (deathAltClips[idx] != null)
                {
                    return deathAltClips[idx];
                }
            }
            return playerDeathClip;
        }

        private void HandleAnyAteFood(HungerSystem hunger, FoodData food)
        {
            if (!Application.isPlaying || hunger == null)
            {
                return;
            }

            bool isPlayer = _playerHunger != null && hunger == _playerHunger;
            if (isPlayer)
            {
                Play2DSfx(foodEatingClip, 0.82f, 0.94f, 1.06f);
                if (hunger.LastEatWasPoisoned && poisonBubbleClip == null)
                {
                    PlayUiSfx(promptBuzzClip, 0.48f, 0.72f, 0.78f);
                }
                return;
            }

            // Respect tree cover: hidden bots shouldn't leak sound if occluded & far.
            CoverVisibilityTarget cov = hunger.GetComponent<CoverVisibilityTarget>();
            if (cov != null && cov.IsHidden)
            {
                return;
            }

            PlayWorldSfx(foodEatingClip, hunger.transform.position, 0.60f, 0.92f, 1.08f);
        }

        private void HandleAnyPoisonApplied(PoisonEffect effect)
        {
            if (!Application.isPlaying || effect == null || poisonBubbleClip == null)
            {
                return;
            }

            bool isPlayer = _playerTransform != null && effect.transform == _playerTransform;
            if (isPlayer)
            {
                Play2DSfx(poisonBubbleClip, 0.75f, 0.94f, 1.06f);
                return;
            }

            CoverVisibilityTarget cov = effect.GetComponent<CoverVisibilityTarget>();
            if (cov != null && cov.IsHidden)
            {
                return;
            }

            PlayWorldSfx(poisonBubbleClip, effect.transform.position, 0.62f, 0.92f, 1.08f);
        }

        private void HandlePlayerSlotChanged(int slotIndex)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            PlayUiSfx(slotSwitchClickClip, 0.50f, 0.97f, 1.04f);

            if (weaponEquipClip != null && _playerInventory != null && _playerInventory.SelectedWeapon != null)
            {
                PlayUiSfx(weaponEquipClip, 0.65f, 0.95f, 1.05f);
            }
        }

        private void HandlePlayerStarvingChanged(bool isStarving)
        {
            if (!Application.isPlaying || !isStarving)
            {
                return;
            }

            PlayUiSfx(starvationWarningClip, 0.75f, 1f, 1f);
        }

        // ---------------------------------------------------------------- Static Gameplay Triggers

        public static void PlaySwordSwing(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.swordSwingClip, worldPos, 0.78f, 0.92f, 1.08f);
        }

        public static void PlayMeleeHit(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.meleeHitImpactClip, worldPos, 0.82f, 0.92f, 1.08f);
        }

        public static void PlayBowRelease(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.bowReleaseClip, worldPos, 0.78f, 0.94f, 1.06f);
        }

        public static void PlayArrowHitCombatant(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.arrowHitCombatantClip, worldPos, 0.80f, 0.93f, 1.07f);
        }

        public static void PlayArrowHitObstacle(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.arrowHitObstacleClip, worldPos, 0.65f, 0.92f, 1.08f);
        }

        public static void PlayChestOpen(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.chestOpenLootEjectClip, worldPos, 0.82f, 0.95f, 1.05f);
        }

        public static void PlayChestTrap(Vector2 worldPos)
        {
            if (Instance == null || !Application.isPlaying)
            {
                return;
            }
            if (Instance.trapGasLeakClip != null)
            {
                Instance.PlayWorldSfx(Instance.trapGasLeakClip, worldPos, 0.88f, 0.94f, 1.06f);
                return;
            }
            Instance.PlayWorldSfx(Instance.leafRustleClip, worldPos, 0.78f, 0.58f, 0.68f);
            Instance.PlayWorldSfx(Instance.promptBuzzClip, worldPos, 0.55f, 0.72f, 0.82f);
        }

        public static void PlayItemPickup(Vector2 worldPos, bool isWeapon)
        {
            Instance?.PlayWorldSfx(Instance.itemPickupClip, worldPos, 0.75f, isWeapon ? 1.08f : 0.96f, isWeapon ? 1.15f : 1.04f);
        }

        public static void PlayDropOrSwap(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.dropSwapItemClip, worldPos, 0.68f, 0.95f, 1.05f);
        }

        public static void PlayLeafRustle()
        {
            if (Instance == null || !Application.isPlaying)
            {
                return;
            }
            if (Time.time - Instance._lastLeafRustleTime < 0.35f)
            {
                return;
            }
            Instance._lastLeafRustleTime = Time.time;
            Instance.Play2DSfx(Instance.leafRustleClip, 0.42f, 0.92f, 1.08f);
        }

        public static void PlayDummyRespawn(Vector2 worldPos)
        {
            Instance?.PlayWorldSfx(Instance.dummyRespawnPopClip, worldPos, 0.60f, 0.95f, 1.08f);
        }

        public static void PlayPromptTick()
        {
            Instance?.PlayUiSfx(Instance.promptTickClip, 0.32f, 0.98f, 1.04f);
        }

        public static void PlayCountdownGo()
        {
            Instance?.PlayUiSfx(Instance.promptTickClip, 0.65f, 1.38f, 1.44f);
        }

        public static void PlayPromptBuzz()
        {
            if (Instance == null || !Application.isPlaying)
            {
                return;
            }
            if (Time.unscaledTime - Instance._lastPromptBuzzTime < 0.25f)
            {
                return;
            }
            Instance._lastPromptBuzzTime = Time.unscaledTime;
            Instance.PlayUiSfx(Instance.promptBuzzClip, 0.35f, 0.96f, 1.02f);
        }

        public static void PlayGameOverSting()
        {
            Instance?.PlayUiSfx(Instance.gameOverStingClip, 0.72f, 1f, 1f);
        }

        public static void PlayButtonClick(bool surviveSceneLoad = false)
        {
            if (Instance == null || !Application.isPlaying || Instance.playAgainClickClip == null)
            {
                return;
            }

            if (!surviveSceneLoad)
            {
                Instance.PlayUiSfx(Instance.playAgainClickClip, 0.65f, 1f, 1f);
                return;
            }

            // Play on a transient DontDestroyOnLoad object so the click finishes cleanly across Restart().
            GameObject temp = new GameObject("TransientUiClick");
            DontDestroyOnLoad(temp);
            AudioSource src = temp.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.volume = 0.65f * Instance.uiVolume * Instance.masterVolume;
            src.clip = Instance.playAgainClickClip;
            src.Play();
            Destroy(temp, Instance.playAgainClickClip.length + 0.1f);
        }

        // ---------------------------------------------------------------- Playback Core

        private void Play2DSfx(AudioClip clip, float volumeScale, float minPitch, float maxPitch)
        {
            if (!Application.isPlaying || clip == null)
            {
                return;
            }
            AudioSource src = NextPoolSource();
            if (src == null)
            {
                return;
            }
            src.panStereo = 0f;
            src.pitch = Random.Range(minPitch, maxPitch);
            src.PlayOneShot(clip, Mathf.Clamp01(volumeScale * sfxVolume * masterVolume));
        }

        private void PlayWorldSfx(AudioClip clip, Vector2 worldPos, float volumeScale, float minPitch, float maxPitch)
        {
            if (!Application.isPlaying || clip == null)
            {
                return;
            }

            float atten = 1f;
            float pan = 0f;
            if (_playerTransform != null)
            {
                Vector2 playerPos = _playerTransform.position;
                float dist = Vector2.Distance(playerPos, worldPos);
                if (dist >= maxHearingRange)
                {
                    return;
                }
                atten = 1f - Mathf.SmoothStep(fullHearingRange, maxHearingRange, dist);
                pan = Mathf.Clamp((worldPos.x - playerPos.x) / 10f, -0.75f, 0.75f);
            }

            float finalVolume = volumeScale * atten * sfxVolume * masterVolume;
            if (finalVolume <= 0.01f)
            {
                return;
            }

            AudioSource src = NextPoolSource();
            if (src == null)
            {
                return;
            }
            src.panStereo = pan;
            src.pitch = Random.Range(minPitch, maxPitch);
            src.PlayOneShot(clip, Mathf.Clamp01(finalVolume));
        }

        private void PlayUiSfx(AudioClip clip, float volumeScale, float minPitch, float maxPitch)
        {
            if (!Application.isPlaying || clip == null || _uiSource == null)
            {
                return;
            }
            _uiSource.pitch = Random.Range(minPitch, maxPitch);
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * uiVolume * masterVolume));
        }

        private AudioSource NextPoolSource()
        {
            if (_sfxPool == null || _sfxPool.Length == 0)
            {
                EnsureAudioSources();
            }
            AudioSource src = _sfxPool[_sfxPoolCursor];
            _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            return src;
        }
    }
}
