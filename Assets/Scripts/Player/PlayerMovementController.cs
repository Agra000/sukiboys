using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sukiboys.Player
{
    [RequireComponent(typeof(TopDownMover))]
    public class PlayerMovementController : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera = null;

        private TopDownMover _mover;
        private HealthSystem _health;

        public void SetCamera(Camera cam)
        {
            targetCamera = cam;
        }

        private void Awake()
        {
            _mover = GetComponent<TopDownMover>();
            _health = GetComponent<HealthSystem>();
        }

        private void Update()
        {
            // Frozen during pre-match 3-2-1 countdown & Game Over; dead players can't move or turn.
            if (!MatchController.IsMovementAllowedStatic || (_health != null && _health.IsDead))
            {
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }

            HandleMovementInput();
            HandleAimInput();
        }

        private void HandleMovementInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }

            float horizontal = 0f;
            float vertical = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;

            bool isSprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            _mover.SetMoveInput(new Vector2(horizontal, vertical), isSprinting);
        }

        private void HandleAimInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null || cam.pixelWidth <= 0 || cam.pixelHeight <= 0)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            if (!float.IsFinite(screenPos.x) || !float.IsFinite(screenPos.y) || !cam.pixelRect.Contains(screenPos))
            {
                return;
            }

            float zDepth = Mathf.Clamp(-cam.transform.position.z, cam.nearClipPlane + 0.01f, cam.farClipPlane - 0.01f);
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, zDepth));
            _mover.SetAimPoint(worldPos);
        }
    }
}
