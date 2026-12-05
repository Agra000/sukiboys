using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sukiboys.Player
{
    /// <summary>
    /// Player hotbar / item input (New Input System only):
    /// 1-5 or Scroll select, E pick up / swap, F or RMB quick eat, LMB eat selected food (or attack), G drop.
    /// </summary>
    [RequireComponent(typeof(InventorySystem))]
    public class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 1.25f;
        [SerializeField] private float dropDistance = 1.1f;

        private InventorySystem _inventory;
        private HealthSystem _health;
        private TopDownMover _mover;
        private LootPickup _nearestPickup;

        public LootPickup NearestPickup => _nearestPickup;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            _health = GetComponent<HealthSystem>();
            _mover = GetComponent<TopDownMover>();
        }

        private void Update()
        {
            if (_health != null && _health.IsDead)
            {
                GameHUD.Instance?.SetInteractionPrompt(null);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            HandleSlotSelection(keyboard, mouse);

            _nearestPickup = FindNearestPickup();
            UpdatePrompt();

            if (!GameplayState.IsActive)
            {
                return;
            }

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && _nearestPickup != null)
            {
                _inventory.SwapSelectedWithPickup(_nearestPickup);
            }

            bool quickEat = (keyboard != null && keyboard.fKey.wasPressedThisFrame)
                || (mouse != null && mouse.rightButton.wasPressedThisFrame);
            if (quickEat)
            {
                _inventory.ConsumeAnyFood();
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && _inventory.SelectedItem is FoodData)
            {
                _inventory.ConsumeSelectedFood();
            }

            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
            {
                Vector2 aim = _mover != null ? _mover.AimDirection : Vector2.right;
                _inventory.DropSlot(_inventory.SelectedIndex, (Vector2)transform.position + aim * dropDistance);
            }
        }

        private void HandleSlotSelection(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) _inventory.SelectSlot(0);
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) _inventory.SelectSlot(1);
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) _inventory.SelectSlot(2);
                if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) _inventory.SelectSlot(3);
                if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) _inventory.SelectSlot(4);
            }

            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll > 0.01f)
                {
                    _inventory.CycleSelection(-1);
                }
                else if (scroll < -0.01f)
                {
                    _inventory.CycleSelection(1);
                }
            }
        }

        private LootPickup FindNearestPickup()
        {
            Vector2 pos = transform.position;
            LootPickup best = null;
            float bestDist = interactRadius;
            var pickups = LootPickup.All;
            for (int i = 0; i < pickups.Count; i++)
            {
                LootPickup p = pickups[i];
                if (p == null || p.Item == null)
                {
                    continue;
                }
                float d = Vector2.Distance(pos, p.transform.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }

        private void UpdatePrompt()
        {
            GameHUD hud = GameHUD.Instance;
            if (hud == null)
            {
                return;
            }

            if (_nearestPickup == null)
            {
                hud.SetInteractionPrompt(null);
                return;
            }

            ItemData item = _nearestPickup.Item;
            string countLabel = _nearestPickup.Count > 1 ? $" x{_nearestPickup.Count}" : "";
            if (_inventory.CanAccept(item))
            {
                hud.SetInteractionPrompt($"[E] Pick up {item.displayName}{countLabel}");
            }
            else
            {
                ItemData selected = _inventory.SelectedItem;
                string from = selected != null ? selected.displayName : "slot";
                hud.SetInteractionPrompt($"Inventory full - [E] Swap {from} for {item.displayName}{countLabel}");
            }
        }
    }
}
