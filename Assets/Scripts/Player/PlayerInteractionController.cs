using Sukiboys.Audio;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Sukiboys.Player
{
    /// <summary>
    /// Player hotbar, chest, and item input (New Input System only):
    /// 1-5 or Scroll select slot, E open nearby chest / pick up or swap item,
    /// LMB attack with held weapon OR eat held food (strictly from the currently selected slot), G drop.
    /// </summary>
    [RequireComponent(typeof(InventorySystem))]
    public class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 1.25f;
        [SerializeField] private float chestInteractRadius = 1.75f;
        [SerializeField] private float airDropInteractRadius = 2.0f;
        [SerializeField] private float dropDistance = 1.1f;

        private InventorySystem _inventory;
        private HealthSystem _health;
        private TopDownMover _mover;
        private CombatController _combat;
        private LootPickup _nearestPickup;
        private LootChest _nearestChest;
        private LootChest _highlightedChest;
        private AirDropCrate _nearestAirDrop;
        private AirDropCrate _highlightedAirDrop;

        public LootPickup NearestPickup => _nearestPickup;
        public LootChest NearestChest => _nearestChest;
        public AirDropCrate NearestAirDrop => _nearestAirDrop;

        private void Awake()
        {
            _inventory = GetComponent<InventorySystem>();
            _health = GetComponent<HealthSystem>();
            _mover = GetComponent<TopDownMover>();
            _combat = GetComponent<CombatController>();
        }

        private void OnDisable()
        {
            ClearChestHighlight();
            ClearAirDropHighlight();
        }

        private void Update()
        {
            if (!GameplayState.IsActive || PauseController.IsPaused || (_health != null && _health.IsDead))
            {
                ClearChestHighlight();
                ClearAirDropHighlight();
                GameHUD.Instance?.SetInteractionPrompt(null);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            HandleSlotSelection(keyboard, mouse);

            _nearestAirDrop = FindNearestAirDrop();
            UpdateAirDropHighlight();
            _nearestChest = _nearestAirDrop == null ? FindNearestClosedChest() : null;
            UpdateChestHighlight();
            _nearestPickup = FindNearestPickup();
            UpdatePrompt();

            if (!MatchController.IsMovementAllowedStatic)
            {
                return;
            }

            // E: prioritize opening nearby Air Drop, then closed chest, otherwise pick up / swap ground loot
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                if (_nearestAirDrop != null && _nearestAirDrop.IsLanded && !_nearestAirDrop.IsOpen)
                {
                    _nearestAirDrop.TryOpen(gameObject);
                    ClearAirDropHighlight();
                }
                else if (_nearestChest != null && !_nearestChest.IsOpen)
                {
                    _nearestChest.TryOpen(gameObject);
                    ClearChestHighlight();
                }
                else if (_nearestPickup != null)
                {
                    if (_inventory.SwapSelectedWithPickup(_nearestPickup))
                    {
                        GameAudioManager.PlayDropOrSwap(transform.position);
                    }
                }
            }

            // LMB: if holding food in the selected slot, click to eat one item;
            // otherwise (holding a weapon), hold to attack (Sword swing / Arrow shot).
            // Skip when pointer is over a HUD button (e.g. Pause) or right after unpausing.
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse != null && !pointerOverUi && !PauseController.ToggledRecently)
            {
                if (_inventory != null && _inventory.SelectedItem is FoodData)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        TryConsumeSelectedSlotOnly();
                    }
                }
                else if (_inventory != null && _inventory.SelectedWeapon != null)
                {
                    if (!MatchController.IsCombatAllowedStatic)
                    {
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            GameAudioManager.PlayPromptBuzz();
                        }
                    }
                    else if (mouse.leftButton.isPressed)
                    {
                        if (_combat == null)
                        {
                            _combat = GetComponent<CombatController>();
                        }
                        if (_combat != null)
                        {
                            _combat.TryAttack();
                        }
                    }
                }
                else if (mouse.leftButton.wasPressedThisFrame)
                {
                    GameAudioManager.PlayPromptBuzz();
                }
            }

            // G: drop selected item
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
            {
                Vector2 aim = _mover != null ? _mover.AimDirection : Vector2.right;
                if (_inventory.DropSlot(_inventory.SelectedIndex, (Vector2)transform.position + aim * dropDistance) != null)
                {
                    GameAudioManager.PlayDropOrSwap(transform.position);
                }
            }
        }

        /// <summary>
        /// Executes the LMB primary action for the currently held inventory item:
        /// eats if holding food, or attacks if holding a weapon.
        /// </summary>
        public bool TryPrimaryAction()
        {
            if (!GameplayState.IsActive || (_health != null && _health.IsDead))
            {
                return false;
            }

            if (_inventory == null)
            {
                _inventory = GetComponent<InventorySystem>();
            }
            if (_inventory != null && _inventory.SelectedItem is FoodData)
            {
                return TryConsumeSelectedSlotOnly();
            }

            if (_combat == null)
            {
                _combat = GetComponent<CombatController>();
            }
            return _combat != null && _combat.TryAttack();
        }

        /// <summary>
        /// Consumes food strictly from the currently selected slot.
        /// Returns false without touching other slots when the selected slot is empty or non-food.
        /// </summary>
        public bool TryConsumeSelectedSlotOnly()
        {
            if (_inventory == null)
            {
                _inventory = GetComponent<InventorySystem>();
            }
            if (_inventory == null || _inventory.SelectedSlot == null || _inventory.SelectedSlot.IsEmpty)
            {
                return false;
            }
            if (!(_inventory.SelectedItem is FoodData))
            {
                return false;
            }
            return _inventory.ConsumeSelectedFood();
        }

        private void HandleSlotSelection(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard != null)
            {
                // Keys 1-9 then 0 pick slots 1-10 (Utility Belt adds slots past 5).
                for (int i = 0; i < _inventory.SlotCount && i < 10; i++)
                {
                    Key digit = i == 9 ? Key.Digit0 : Key.Digit1 + i;
                    Key pad = i == 9 ? Key.Numpad0 : Key.Numpad1 + i;
                    if (keyboard[digit].wasPressedThisFrame || keyboard[pad].wasPressedThisFrame)
                    {
                        _inventory.SelectSlot(i);
                    }
                }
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

        private AirDropCrate FindNearestAirDrop()
        {
            Vector2 pos = transform.position;
            AirDropCrate best = null;
            float bestDist = airDropInteractRadius;
            var drops = AirDropCrate.All;
            for (int i = 0; i < drops.Count; i++)
            {
                AirDropCrate d = drops[i];
                if (d == null || !d.IsLanded || d.IsOpen)
                {
                    continue;
                }
                float dist = Vector2.Distance(pos, (Vector2)d.transform.position + new Vector2(0f, 0.45f));
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    best = d;
                }
            }
            return best;
        }

        private void UpdateAirDropHighlight()
        {
            if (_highlightedAirDrop != _nearestAirDrop)
            {
                if (_highlightedAirDrop != null)
                {
                    _highlightedAirDrop.SetPromptVisible(false);
                }
                _highlightedAirDrop = _nearestAirDrop;
                if (_highlightedAirDrop != null && _highlightedAirDrop.IsLanded && !_highlightedAirDrop.IsOpen)
                {
                    GameAudioManager.PlayPromptTick();
                }
            }

            if (_highlightedAirDrop != null)
            {
                _highlightedAirDrop.SetPromptVisible(_highlightedAirDrop.IsLanded && !_highlightedAirDrop.IsOpen);
            }
        }

        private void ClearAirDropHighlight()
        {
            if (_highlightedAirDrop != null)
            {
                _highlightedAirDrop.SetPromptVisible(false);
                _highlightedAirDrop = null;
            }
        }

        private LootChest FindNearestClosedChest()
        {
            Vector2 pos = transform.position;
            LootChest best = null;
            float bestDist = chestInteractRadius;
            var chests = LootChest.All;
            for (int i = 0; i < chests.Count; i++)
            {
                LootChest c = chests[i];
                if (c == null || c.IsOpen)
                {
                    continue;
                }
                float d = Vector2.Distance(pos, (Vector2)c.transform.position + new Vector2(0f, 0.35f));
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        private void UpdateChestHighlight()
        {
            if (_highlightedChest != _nearestChest)
            {
                if (_highlightedChest != null)
                {
                    _highlightedChest.SetPromptVisible(false);
                }
                _highlightedChest = _nearestChest;
                if (_highlightedChest != null && !_highlightedChest.IsOpen)
                {
                    GameAudioManager.PlayPromptTick();
                }
            }

            if (_highlightedChest != null)
            {
                _highlightedChest.SetPromptVisible(!_highlightedChest.IsOpen);
            }
        }

        private void ClearChestHighlight()
        {
            if (_highlightedChest != null)
            {
                _highlightedChest.SetPromptVisible(false);
                _highlightedChest = null;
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
                if (p == null || p.Item == null || p.IsLaunching)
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

            if (_nearestAirDrop != null && _nearestAirDrop.IsLanded && !_nearestAirDrop.IsOpen)
            {
                hud.SetInteractionPrompt("[E] Open Air Drop");
                return;
            }

            if (_nearestChest != null && !_nearestChest.IsOpen)
            {
                hud.SetInteractionPrompt("[E] Open Chest");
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
