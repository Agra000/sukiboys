using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Progression
{
    /// <summary>
    /// Applies the saved skill levels to the player's stats, from the base values captured on first apply,
    /// and re-applies whenever a level is bought (e.g. from the title screen before the match starts).
    /// </summary>
    public class PlayerUpgrades : MonoBehaviour
    {
        private bool _captured;
        private float _baseMaxHealth;
        private float _baseDrain;
        private float _baseSpeed;
        private int _baseSlots;

        public static PlayerUpgrades Attach(GameObject player)
        {
            PlayerUpgrades upgrades = player.GetComponent<PlayerUpgrades>();
            if (upgrades == null)
            {
                upgrades = player.AddComponent<PlayerUpgrades>();
            }
            upgrades.Apply();
            return upgrades;
        }

        private void OnEnable()
        {
            PlayerProgression.OnChanged += Apply;
        }

        private void OnDisable()
        {
            PlayerProgression.OnChanged -= Apply;
        }

        public void Apply()
        {
            HealthSystem health = GetComponent<HealthSystem>();
            if (health != null && health.IsDead)
            {
                return; // bought on the Game Over screen: takes effect next match
            }
            HungerSystem hunger = GetComponent<HungerSystem>();
            TopDownMover mover = GetComponent<TopDownMover>();
            InventorySystem inventory = GetComponent<InventorySystem>();

            if (!_captured)
            {
                _captured = true;
                _baseMaxHealth = health != null ? health.MaxHealth : 100f;
                _baseDrain = hunger != null ? hunger.DrainPerSecond : 0f;
                _baseSpeed = mover != null ? mover.MoveSpeed : 0f;
                _baseSlots = inventory != null ? inventory.SlotCount : InventorySystem.DefaultSlotCount;
            }

            if (health != null)
            {
                health.Configure(_baseMaxHealth + PlayerProgression.BonusMaxHealth, true);
            }
            if (hunger != null)
            {
                hunger.SetDrainPerSecond(_baseDrain * PlayerProgression.HungerDrainMultiplier);
            }
            if (mover != null)
            {
                mover.Configure(_baseSpeed * PlayerProgression.MoveSpeedMultiplier, mover.SprintMultiplier);
            }
            if (inventory != null)
            {
                inventory.SetSlotCount(_baseSlots + PlayerProgression.BonusSlots);
            }
            CombatController combat = GetComponent<CombatController>();
            if (combat != null)
            {
                combat.MeleeDamageMultiplier = PlayerProgression.MeleeDamageMultiplier;
            }
        }
    }
}
