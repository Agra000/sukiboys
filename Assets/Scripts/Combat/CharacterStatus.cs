using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Combat
{
    /// <summary>
    /// Timed status effects from weapon variants: stun (no moving or attacking) and storm burn
    /// (storm damage over time from the Dark Blade). Added to a character the first time it's needed.
    /// </summary>
    public class CharacterStatus : MonoBehaviour
    {
        public const float BurnTickSeconds = 0.5f;
        /// <summary>Burn uses the storm's current damage, but never less than this (the storm is harmless early on).</summary>
        public const float MinBurnDamagePerSecond = 8f;
        private static readonly Color StunColor = new Color(1f, 0.95f, 0.45f, 1f);

        private float _stunRemaining;
        private float _burnRemaining;
        private float _burnPending;
        private float _burnTickTimer;
        private GameObject _burnSource;
        private string _burnCause;

        public bool IsStunned => _stunRemaining > 0f;
        public bool IsBurning => _burnRemaining > 0f;

        public static CharacterStatus For(GameObject character)
        {
            CharacterStatus status = character.GetComponent<CharacterStatus>();
            return status != null ? status : character.AddComponent<CharacterStatus>();
        }

        public static bool IsStunnedNow(GameObject character)
        {
            return character != null && character.TryGetComponent(out CharacterStatus status) && status.IsStunned;
        }

        /// <summary>On-hit effects of a weapon variant: stun roll, storm burn, hunger drain. Call only on a living target.</summary>
        public static void ApplyWeaponSpecials(WeaponData weapon, HealthSystem target, GameObject attacker)
        {
            if (weapon == null || target == null || target.IsDead)
            {
                return;
            }
            if (weapon.stunChance > 0f && Random.value < weapon.stunChance)
            {
                For(target.gameObject).Stun(weapon.stunSeconds);
            }
            if (weapon.stormBurnSeconds > 0f)
            {
                For(target.gameObject).BurnWithStorm(weapon.stormBurnSeconds, attacker, weapon.displayName);
            }
            if (weapon.poisonOnHitSeconds > 0f)
            {
                PoisonEffect poison = target.GetComponent<PoisonEffect>();
                if (poison == null)
                {
                    poison = target.gameObject.AddComponent<PoisonEffect>();
                }
                poison.ApplyPoison(weapon.poisonOnHitSeconds, weapon.poisonOnHitDps, 0f);
            }
            if (weapon.hungerDrainOnHit > 0f && target.TryGetComponent(out HungerSystem hunger))
            {
                hunger.Spend(weapon.hungerDrainOnHit);
            }
        }

        public void Stun(float seconds)
        {
            _stunRemaining = Mathf.Max(_stunRemaining, seconds);
            if (TryGetComponent(out Movement.TopDownMover mover))
            {
                mover.StopImmediately();
            }
            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.SpawnPopup(transform.position + new Vector3(0f, 1.1f, 0f), "Stunned!", StunColor, 26);
            }
        }

        public void BurnWithStorm(float seconds, GameObject source, string cause)
        {
            _burnRemaining = Mathf.Max(_burnRemaining, seconds);
            _burnSource = source;
            _burnCause = cause;
        }

        private void Update()
        {
            if (GameplayState.IsActive)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances stun and burn. Public for deterministic tests.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            _stunRemaining = Mathf.Max(0f, _stunRemaining - deltaTime);
            if (_burnRemaining <= 0f)
            {
                return;
            }

            float step = Mathf.Min(deltaTime, _burnRemaining);
            _burnRemaining -= step;
            float dps = StormZone.Instance != null ? StormZone.Instance.CurrentDamagePerSecond : 0f;
            _burnPending += Mathf.Max(MinBurnDamagePerSecond, dps) * step;
            _burnTickTimer += step;
            // Damage lands in half-second ticks (and once more when the burn ends) so popups don't spam every frame.
            if (_burnTickTimer >= BurnTickSeconds || _burnRemaining <= 0f)
            {
                _burnTickTimer = 0f;
                float amount = _burnPending;
                _burnPending = 0f;
                if (TryGetComponent(out HealthSystem health) && !health.IsDead)
                {
                    health.TakeDamage(amount, _burnSource, _burnCause, false);
                }
            }
        }
    }
}
