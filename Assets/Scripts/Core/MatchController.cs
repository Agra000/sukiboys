using System;
using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.Combat;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Orchestrates the Hunger Games match loop:
    /// - Arranges Player + all Bots in a Cornucopia starting circle around (0,0).
    /// - Tracks the match clock starting from 00:00.
    /// - Enforces a 5-second Grace & Scatter period where everyone loots and disperses before combat begins.
    /// - Tracks living combatants and triggers Victory when the Player is the last survivor.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        public const float DefaultCountdownSeconds = 3f;
        public const float DefaultGoBannerSeconds = 0.9f;
        public const float DefaultGracePeriodSeconds = 5f;
        public const float DefaultCornucopiaRingRadius = 16.5f; // wide starting ring far from the 10 center chests for ~27 tributes

        [Header("Hunger Games Match Settings")]
        [SerializeField] private float countdownSeconds = DefaultCountdownSeconds;
        [SerializeField] private float gracePeriodSeconds = DefaultGracePeriodSeconds;
        [SerializeField] private float cornucopiaRingRadius = DefaultCornucopiaRingRadius;
        [SerializeField] private bool eliminateBotsOnDeath = true;

        private readonly List<HealthSystem> _combatants = new List<HealthSystem>();
        private GameObject _player;
        private float _countdownRemaining;
        private int _lastCountdownSec;
        private bool _initialCountdownTickFired;
        private float _goBannerRemaining;
        private float _matchElapsedTime;
        private bool _matchRunning;
        private bool _graceEndedFired;
        private float _fightBannerRemaining;
        private int _playerKills;

        public static MatchController Instance { get; private set; }

        /// <summary>
        /// True when entities (Player and Bots) are allowed to move and interact.
        /// False during the 3-2-1 pre-match countdown or when GameplayState is inactive.
        /// </summary>
        public static bool IsMovementAllowedStatic => GameplayState.IsActive && (Instance == null || !Instance.IsInPreMatchCountdown);

        /// <summary>
        /// True when combat damage is allowed. Defaults to true if no MatchController exists
        /// (so isolated EditMode combat tests continue working without a match controller).
        /// </summary>
        public static bool IsCombatAllowedStatic => Instance == null || Instance.IsCombatAllowed;

        public float MatchElapsedTime => _matchElapsedTime;
        public float CountdownSeconds => countdownSeconds;
        public float CountdownRemaining => Mathf.Max(0f, _countdownRemaining);
        public bool IsInPreMatchCountdown => _matchRunning && _countdownRemaining > 0f;
        public int CountdownDisplayNumber => IsInPreMatchCountdown ? Mathf.Clamp(Mathf.CeilToInt(_countdownRemaining), 1, 99) : 0;
        public float GoBannerRemaining => _goBannerRemaining;
        public float GracePeriodSeconds => gracePeriodSeconds;
        public float GraceTimeRemaining => Mathf.Max(0f, gracePeriodSeconds - _matchElapsedTime);
        public bool IsInGracePeriod => _matchRunning && !IsInPreMatchCountdown && _matchElapsedTime < gracePeriodSeconds;
        public bool IsCombatAllowed => GameplayState.IsActive && !IsInPreMatchCountdown && !IsInGracePeriod;
        public bool EliminateBotsOnDeath => eliminateBotsOnDeath;
        public float FightBannerRemaining => _fightBannerRemaining;
        public int PlayerKills => _playerKills;
        public GameObject Player => _player;
        public IReadOnlyList<HealthSystem> Combatants => _combatants;

        public int TotalCombatants => _combatants.Count;
        public int AliveCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < _combatants.Count; i++)
                {
                    if (_combatants[i] != null && !_combatants[i].IsDead)
                    {
                        alive++;
                    }
                }
                return alive;
            }
        }

        public event Action<int> OnCountdownTick;
        public event Action OnCountdownFinished;
        public event Action OnGracePeriodEnded;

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
            UnbindAll();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Configure(
            float graceSeconds,
            float ringRadius = DefaultCornucopiaRingRadius,
            bool eliminateOnDeath = true,
            float preMatchCountdownSeconds = 0f)
        {
            gracePeriodSeconds = Mathf.Max(0f, graceSeconds);
            cornucopiaRingRadius = Mathf.Max(2.5f, ringRadius);
            eliminateBotsOnDeath = eliminateOnDeath;
            countdownSeconds = Mathf.Max(0f, preMatchCountdownSeconds);
        }

        /// <summary>
        /// Registers Player + Bots, arranges them in a wide Hunger Games circle far from the 10 Cornucopia chests,
        /// starts the 3-2-1 freeze countdown, and then launches the 00:00 match clock + 5-second Grace/Scatter phase.
        /// </summary>
        public void StartMatch(GameObject player, IReadOnlyList<GameObject> bots, bool arrangeInCornucopiaRing = true)
        {
            UnbindAll();
            Instance = this;
            _player = player;
            _countdownRemaining = Mathf.Max(0f, countdownSeconds);
            _lastCountdownSec = _countdownRemaining > 0f ? Mathf.CeilToInt(_countdownRemaining) : 0;
            _initialCountdownTickFired = false;
            _goBannerRemaining = 0f;
            _matchElapsedTime = 0f;
            _matchRunning = true;
            _graceEndedFired = gracePeriodSeconds <= 0f;
            _fightBannerRemaining = 0f;
            _playerKills = 0;

            RegisterCombatant(player);
            if (bots != null)
            {
                for (int i = 0; i < bots.Count; i++)
                {
                    RegisterCombatant(bots[i]);
                }
            }

            if (arrangeInCornucopiaRing)
            {
                ArrangeCornucopiaCircle(player, bots, cornucopiaRingRadius);
            }
        }

        /// <summary>
        /// Places Player at the south point of the Cornucopia ring and evenly distributes all bots
        /// around the rest of the circle, all facing inward toward (0,0).
        /// Returns each bot's outward scatter direction via callback if provided.
        /// </summary>
        public static void ArrangeCornucopiaCircle(
            GameObject player,
            IReadOnlyList<GameObject> bots,
            float radius = DefaultCornucopiaRingRadius,
            Action<GameObject, Vector2, Vector2> onBotPlaced = null)
        {
            int botCount = bots != null ? bots.Count : 0;
            int total = (player != null ? 1 : 0) + botCount;
            if (total <= 0)
            {
                return;
            }

            const float startAngleDeg = -90f; // Player at bottom of Cornucopia looking up at the chests
            float stepDeg = 360f / total;
            int slot = 0;

            if (player != null)
            {
                Vector2 pos = ResolveRingSlotPosition(startAngleDeg, radius);
                PlaceEntityOnRing(player, pos, -pos.normalized);
                slot++;
            }

            if (bots != null)
            {
                for (int i = 0; i < bots.Count; i++)
                {
                    GameObject bot = bots[i];
                    if (bot == null)
                    {
                        continue;
                    }

                    float angleDeg = startAngleDeg + slot * stepDeg;
                    Vector2 pos = ResolveRingSlotPosition(angleDeg, radius);
                    Vector2 outward = pos.sqrMagnitude > 0.001f ? pos.normalized : Vector2.right;
                    PlaceEntityOnRing(bot, pos, -outward);
                    onBotPlaced?.Invoke(bot, pos, outward);
                    slot++;
                }
            }

            Physics2D.SyncTransforms();
        }

        private static Vector2 ResolveRingSlotPosition(float angleDeg, float radius)
        {
            // Try exact ring radius first, then nudge radially/tangentially if an obstacle clips the spot.
            float[] angleOffsets = { 0f, 3f, -3f, 6f, -6f };
            float[] candidateRadii = { radius, radius - 0.7f, radius + 0.7f, radius - 1.4f, radius + 1.4f };
            for (int a = 0; a < angleOffsets.Length; a++)
            {
                float rad = (angleDeg + angleOffsets[a]) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                for (int i = 0; i < candidateRadii.Length; i++)
                {
                    Vector2 candidate = dir * candidateRadii[i];
                    if (Physics2D.OverlapCircle(candidate, CharacterFactory.BodyRadius * 0.9f, GameLayers.ObstacleMask) == null)
                    {
                        return candidate;
                    }
                }
            }

            float fallbackRad = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(fallbackRad), Mathf.Sin(fallbackRad)) * radius;
        }

        private static void PlaceEntityOnRing(GameObject entity, Vector2 pos, Vector2 facingInward)
        {
            entity.transform.position = new Vector3(pos.x, pos.y, 0f);
            Rigidbody2D rb = entity.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = pos;
                rb.linearVelocity = Vector2.zero;
            }
            TopDownMover mover = entity.GetComponent<TopDownMover>();
            if (mover != null)
            {
                mover.StopImmediately();
                if (facingInward.sqrMagnitude > 0.001f)
                {
                    mover.SetAimDirection(facingInward);
                }
            }
        }

        private void RegisterCombatant(GameObject go)
        {
            if (go == null)
            {
                return;
            }
            HealthSystem health = go.GetComponent<HealthSystem>();
            if (health == null || _combatants.Contains(health))
            {
                return;
            }
            _combatants.Add(health);
            health.OnDied += HandleCombatantDied;
        }

        private void UnbindAll()
        {
            for (int i = 0; i < _combatants.Count; i++)
            {
                if (_combatants[i] != null)
                {
                    _combatants[i].OnDied -= HandleCombatantDied;
                }
            }
            _combatants.Clear();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances the pre-match countdown, match timer, and grace state. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (!_matchRunning || !GameplayState.IsActive || deltaTime <= 0f)
            {
                return;
            }

            if (_countdownRemaining > 0f)
            {
                if (!_initialCountdownTickFired && _lastCountdownSec > 0)
                {
                    _initialCountdownTickFired = true;
                    OnCountdownTick?.Invoke(_lastCountdownSec);
                    GameAudioManager.PlayPromptTick();
                }

                float step = Mathf.Min(deltaTime, _countdownRemaining);
                _countdownRemaining = Mathf.Max(0f, _countdownRemaining - step);
                float leftover = deltaTime - step;

                if (_countdownRemaining > 0f)
                {
                    int sec = Mathf.CeilToInt(_countdownRemaining);
                    if (sec != _lastCountdownSec)
                    {
                        _lastCountdownSec = sec;
                        OnCountdownTick?.Invoke(sec);
                        GameAudioManager.PlayPromptTick();
                    }
                    return;
                }

                // Countdown just reached 0 -> unlock everyone and show "GO!".
                _lastCountdownSec = 0;
                _goBannerRemaining = DefaultGoBannerSeconds;
                OnCountdownFinished?.Invoke();
                GameAudioManager.PlayCountdownGo();

                if (leftover <= 0f)
                {
                    return;
                }
                deltaTime = leftover;
            }

            if (_goBannerRemaining > 0f)
            {
                _goBannerRemaining = Mathf.Max(0f, _goBannerRemaining - deltaTime);
            }

            _matchElapsedTime += deltaTime;

            if (!_graceEndedFired && _matchElapsedTime >= gracePeriodSeconds)
            {
                _graceEndedFired = true;
                _fightBannerRemaining = 1.4f;
                OnGracePeriodEnded?.Invoke();
            }

            if (_fightBannerRemaining > 0f)
            {
                _fightBannerRemaining = Mathf.Max(0f, _fightBannerRemaining - deltaTime);
            }
        }

        private void HandleCombatantDied(DamageInfo info)
        {
            if (!_matchRunning || !eliminateBotsOnDeath)
            {
                return;
            }

            if (_player != null && info.Attacker == _player)
            {
                HealthSystem pHealth = _player.GetComponent<HealthSystem>();
                if (pHealth == null || !pHealth.IsDead)
                {
                    _playerKills++;
                }
            }

            // Check if the Player is the sole remaining survivor!
            if (_player == null)
            {
                return;
            }
            HealthSystem playerHealth = _player.GetComponent<HealthSystem>();
            if (playerHealth == null || playerHealth.IsDead)
            {
                return;
            }

            if (TotalCombatants > 1 && AliveCount <= 1)
            {
                _matchRunning = false;
                if (GameOverController.Instance != null)
                {
                    GameOverController.Instance.TriggerVictory(_matchElapsedTime);
                }
                else
                {
                    GameplayState.SetActive(false);
                }
            }
        }
    }
}
