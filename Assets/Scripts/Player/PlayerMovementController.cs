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

        public void SetCamera(Camera cam)
        {
            targetCamera = cam;
        }

        private void Awake()
        {
            _mover = GetComponent<TopDownMover>();
        }

        private void Update()
        {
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
            if (cam == null)
            {
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            Vector2 aimDir = (Vector2)worldPos - (Vector2)transform.position;
            if (aimDir.sqrMagnitude > 0.001f)
            {
                _mover.SetAimDirection(aimDir);
            }
        }
    }
}
