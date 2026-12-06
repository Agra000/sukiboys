using System;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Combat
{
    /// <summary>
    /// Hunger drains over time (faster while sprinting). At zero, starvation drains Health.
    /// Eating food restores both Hunger and Health.
    /// </summary>
    public class HungerSystem : MonoBehaviour
    {
        public const string StarvationCause = "Starvation";
        public const float DefaultMaxHunger = 100f;
        public const float DefaultDrainPerSecond = 0.45f;
        public const float DefaultSprintDrainMultiplier = 1.6f;
        public const float DefaultStarvationDamagePerSecond = 4.5f;

        [SerializeField] private float maxHunger = DefaultMaxHunger;
        [SerializeField] private float drainPerSecond = DefaultDrainPerSecond;
        [SerializeField] private float sprintDrainMultiplier = DefaultSprintDrainMultiplier;
        [SerializeField] private float starvationDamagePerSecond = DefaultStarvationDamagePerSecond;

        private float _currentHunger;
        private bool _initialized;
        private bool _wasStarving;
        private HealthSystem _health;
        private TopDownMover _mover;

        public float MaxHunger => maxHunger;
        public float CurrentHunger
        {
            get
            {
                EnsureInitialized();
                return _currentHunger;
            }
        }
        public float Normalized => maxHunger > 0f ? CurrentHunger / maxHunger : 0f;
        public bool IsStarving => CurrentHunger <= 0f;
        public float DrainPerSecond => drainPerSecond;
        public float StarvationDamagePerSecond => starvationDamagePerSecond;
        public bool LastEatWasPoisoned { get; private set; }
        public int LastEatFrame { get; private set; } = -1;

        /// <summary>Global notification fired whenever any entity consumes food (used by world heal/+ effects).</summary>
        public static event Action<HungerSystem, FoodData> OnAnyAteFood;
        /// <summary>Global notification fired whenever any entity eats a poisoned fruit.</summary>
        public static event Action<HungerSystem, FoodData> OnAnyAtePoisonedFood;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnAnyAteFood = null;
            OnAnyAtePoisonedFood = null;
        }

        /// <summary>(current, max)</summary>
        public event Action<float, float> OnHungerChanged;
        public event Action<bool> OnStarvingChanged;

        private HealthSystem Health => _health != null ? _health : (_health = GetComponent<HealthSystem>());
        private TopDownMover Mover => _mover != null ? _mover : (_mover = GetComponent<TopDownMover>());

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }
            _currentHunger = maxHunger;
            _initialized = true;
        }

        /// <summary>Changes only the drain rate (used by the Saturation upgrade).</summary>
        public void SetDrainPerSecond(float drain)
        {
            drainPerSecond = Mathf.Max(0f, drain);
        }

        public void Configure(float max, float drain, float sprintMultiplier, float starvationDps, bool refill = true)
        {
            maxHunger = Mathf.Max(1f, max);
            drainPerSecond = Mathf.Max(0f, drain);
            sprintDrainMultiplier = Mathf.Max(1f, sprintMultiplier);
            starvationDamagePerSecond = Mathf.Max(0f, starvationDps);
            EnsureInitialized();
            SetHunger(refill ? maxHunger : Mathf.Min(_currentHunger, maxHunger));
        }

        private void Update()
        {
            if (MatchController.IsMovementAllowedStatic)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances hunger drain and starvation by deltaTime seconds. Public for deterministic tests.</summary>
        public void Tick(float deltaTime)
        {
            EnsureInitialized();
            if (deltaTime <= 0f || (Health != null && Health.IsDead))
            {
                return;
            }

            float multiplier = Mover != null && Mover.IsSprinting ? sprintDrainMultiplier : 1f;
            float drain = drainPerSecond * multiplier * deltaTime;

            if (_currentHunger > 0f)
            {
                float leftover = drain - _currentHunger;
                SetHunger(_currentHunger - drain);
                if (leftover > 0f && drainPerSecond > 0f)
                {
                    // Spend the remainder of this tick starving.
                    ApplyStarvation(leftover / (drainPerSecond * multiplier));
                }
            }
            else
            {
                ApplyStarvation(deltaTime);
            }
        }

        private void ApplyStarvation(float seconds)
        {
            if (Health != null && seconds > 0f)
            {
                Health.TakeDamage(starvationDamagePerSecond * seconds, null, StarvationCause, false);
            }
        }

        public bool Eat(FoodData food, float? poisonRollOverride = null)
        {
            if (food == null || (Health != null && Health.IsDead))
            {
                return false;
            }

            PoisonEffect poison = GetComponent<PoisonEffect>();
            bool poisoned = false;
            bool canPoison = food.itemId != "food_meat" && food.poisonDuration > 0f;
            if (poison != null && canPoison)
            {
                if (food.isPoisoned)
                {
                    poisoned = true;
                }
                else if (food.poisonChance > 0f)
                {
                    float roll = poisonRollOverride.HasValue ? poisonRollOverride.Value : UnityEngine.Random.value;
                    poisoned = roll < food.poisonChance;
                }
            }

            // Record poison state before Heal() so HealVisualEffect does not emit healthy "+" VFX on poisoned fruit.
            LastEatWasPoisoned = poisoned;
            LastEatFrame = Time.frameCount;

            RestoreHunger(food.hungerRestore);
            if (Health != null)
            {
                Health.Heal(food.healthRestore);
            }

            if (poisoned)
            {
                poison.ApplyPoison(food.poisonDuration, food.poisonDamagePerSecond, food.poisonHungerDrainPerSecond);
                OnAnyAtePoisonedFood?.Invoke(this, food);
            }

            OnAnyAteFood?.Invoke(this, food);
            return true;
        }

        public void RestoreHunger(float amount)
        {
            EnsureInitialized();
            if (amount > 0f)
            {
                SetHunger(_currentHunger + amount);
            }
        }

        /// <summary>Spends hunger on an action (e.g. a melee swing).</summary>
        public void Spend(float amount)
        {
            EnsureInitialized();
            if (amount > 0f)
            {
                SetHunger(_currentHunger - amount);
            }
        }

        private void SetHunger(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, maxHunger);
            bool changed = !Mathf.Approximately(clamped, _currentHunger);
            _currentHunger = clamped;
            if (changed)
            {
                OnHungerChanged?.Invoke(_currentHunger, maxHunger);
            }

            bool starving = _currentHunger <= 0f;
            if (starving != _wasStarving)
            {
                _wasStarving = starving;
                OnStarvingChanged?.Invoke(starving);
            }
        }
    }
}
