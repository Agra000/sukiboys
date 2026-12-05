using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RubysGameStudio.ChibiPackage.Forest
{
    [DisallowMultipleComponent]
    public sealed class PixelWorldWalker : MonoBehaviour, RubysGameStudio.Worlds.Demo.IWorldDemoNavigation
    {
        [SerializeField] Tilemap ground;
        [SerializeField] Tilemap surface;
        [SerializeField] Tilemap ledge;
        [SerializeField] Tilemap access;
        [SerializeField] TileBase[] ramps;
        [SerializeField] TileBase[] connectedRamps = Array.Empty<TileBase>();
        [SerializeField] Transform[] solidProps = Array.Empty<Transform>();
        [SerializeField] Tilemap orchardFence;
        [SerializeField] SpriteRenderer avatar;
        [SerializeField] Transform[] wind;
        [SerializeField] SpriteRenderer[] ripples;
        [SerializeField] Camera worldCamera;
        [SerializeField] SpriteRenderer[] foregroundProps = Array.Empty<SpriteRenderer>();

        [SerializeField] Shader explorerOcclusionShader;

        static readonly int ExplorerFadeId = Shader.PropertyToID("_ExplorerFade");
        readonly Dictionary<SpriteRenderer, Material> originalMaterials = new();
        Material explorerFadeMaterial;

        const float CloseUpSize = 1.65f;
        const float ZoomStep = .12f;
        const float CameraSmoothTime = .18f;
        float zoom = 1;
        float sizeVelocity;
        Vector3 cameraVelocity;

        const float Speed = 2.8f;
        static readonly Vector3Int[] Sides = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        public bool CanStep(Vector3Int from, Vector3Int to)
        {
            if (!ground.HasTile(to) || surface.HasTile(to) || HasSolidProp(to))
                return false;

            var fromHigh = ledge.HasTile(from);
            var toHigh = ledge.HasTile(to);
            if (fromHigh == toHigh)
                return true;

            var high = fromHigh ? from : to;
            var low = fromHigh ? to : from;
            var direction = Array.IndexOf(Sides, low - high);
            if (direction < 0)
                return false;

            var ramp = access.GetTile(high);
            return ramp && (ramp == ramps[direction] ||
                (direction < connectedRamps.Length && ramp == connectedRamps[direction]));
        }

        bool HasSolidProp(Vector3Int cell)
        {
            if (orchardFence && orchardFence.HasTile(cell))
                return true;

            foreach (var prop in solidProps)
                if (prop && prop.gameObject.activeInHierarchy && ground.WorldToCell(prop.position) == cell)
                    return true;

            return false;
        }

        void Update()
        {
            var input = ReadKeyboard();
            if (input.sqrMagnitude > 1)
                input.Normalize();

            var position = transform.position;
            var movement = input * (Speed * Mathf.Min(Time.deltaTime, .08f));
            var moved = Move(ref position, new Vector3(movement.x, 0));
            moved |= Move(ref position, new Vector3(0, movement.y));
            transform.position = position;

            if (input.x != 0)
                avatar.flipX = input.x < 0;
            avatar.sortingOrder = 11 + Mathf.RoundToInt((12 - position.y) * 32);
            avatar.transform.localPosition = new Vector3(0, moved && (int)(Time.time * 10) % 2 == 0 ? 1f / 32 : 0);

            for (var i = 0; i < wind.Length; i++)
                wind[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * (1.1f + .09f * i) + i) * 2.3f);
            for (var i = 0; i < ripples.Length; i++)
            {
                var color = ripples[i].color;
                color.a = .18f + .42f * (.5f + .5f * Mathf.Sin(Time.time * 1.7f + 1.6f * i));
                ripples[i].color = color;
            }
        }

        void LateUpdate()
        {
            UpdateExplorerVisibility();

            if (!worldCamera)
                return;

#if ENABLE_INPUT_SYSTEM
            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0;
            // Input System reports one step as either 1 or 120, depending on the scroll setting.
            if (Mathf.Abs(scroll) > 12)
                scroll /= 120;
            bool overview = Keyboard.current?.homeKey.wasPressedThisFrame ?? false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            float scroll = Input.mouseScrollDelta.y;
            bool overview = Input.GetKeyDown(KeyCode.Home);
#else
            float scroll = 0;
            bool overview = false;
#endif
            UpdateCamera(scroll, overview, Time.unscaledDeltaTime);
        }

        void UpdateExplorerVisibility()
        {
            if (!avatar || !avatar.sprite || !explorerOcclusionShader)
                return;

            var bounds = avatar.bounds;
            var center = bounds.center;
            float radius = Mathf.Max(.4f, Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.9f);
            var fadeBounds = new Bounds(center, new Vector3(2 * radius, 2 * radius, 1));
            var fade = new Vector4(center.x, center.y, radius * .51f, radius);

            if (explorerFadeMaterial)
                explorerFadeMaterial.SetVector(ExplorerFadeId, fade);

            foreach (var prop in foregroundProps)
            {
                if (!prop)
                    continue;

                bool inFront = prop.sortingOrder > avatar.sortingOrder ||
                    (prop.sortingOrder == avatar.sortingOrder && prop.transform.position.y < transform.position.y);
                if (prop.enabled && prop.gameObject.activeInHierarchy && inFront && prop.bounds.Intersects(fadeBounds))
                {
                    if (!originalMaterials.ContainsKey(prop))
                    {
                        if (!explorerFadeMaterial)
                        {
                            explorerFadeMaterial = new Material(explorerOcclusionShader);
                            explorerFadeMaterial.SetVector(ExplorerFadeId, fade);
                        }

                        originalMaterials.Add(prop, prop.sharedMaterial);
                        prop.sharedMaterial = explorerFadeMaterial;
                    }
                }
                else if (originalMaterials.Remove(prop, out var original))
                {
                    prop.sharedMaterial = original;
                }
            }
        }

        void OnDisable()
        {
            foreach (var (prop, material) in originalMaterials)
                if (prop)
                    prop.sharedMaterial = material;
            originalMaterials.Clear();
        }

        void OnDestroy()
        {
            if (explorerFadeMaterial)
                Destroy(explorerFadeMaterial);
        }

        void UpdateCamera(float scroll, bool overview, float deltaTime)
        {
            if (deltaTime <= 0)
                return;

            zoom = overview ? 1 : Mathf.Clamp01(zoom - Mathf.Clamp(scroll, -3, 3) * ZoomStep);
            var map = ground.cellBounds;
            Vector3 min = ground.CellToWorld(map.min);
            Vector3 max = ground.CellToWorld(map.max);
            var aspect = Mathf.Max(worldCamera.aspect, .01f);
            var overviewSize = Mathf.Max((max.y - min.y) * .5f, (max.x - min.x) * .5f / aspect);
            var size = Mathf.Lerp(CloseUpSize, overviewSize, zoom);
            var cameraTransform = worldCamera.transform;
            var focus = transform.position;
            float halfWidth = size * aspect;
            Vector3 center = (min + max) * .5f;
            var position = new Vector3(
                FrameAxis(focus.x, min.x, max.x, center.x, halfWidth, zoom),
                FrameAxis(focus.y, min.y, max.y, center.y, size, zoom),
                cameraTransform.position.z);

            worldCamera.orthographicSize = Mathf.SmoothDamp(worldCamera.orthographicSize, size,
                ref sizeVelocity, CameraSmoothTime, Mathf.Infinity, deltaTime);
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, position,
                ref cameraVelocity, CameraSmoothTime, Mathf.Infinity, deltaTime);
        }

        static float FrameAxis(float focus, float min, float max, float center, float halfExtent, float zoom)
        {
            if (2 * halfExtent >= max - min)
                return center;
            return Mathf.Clamp(Mathf.Lerp(focus, center, zoom * zoom), min + halfExtent, max - halfExtent);
        }

        bool Move(ref Vector3 position, Vector3 delta)
        {
            if (delta == Vector3.zero)
                return false;
            var candidate = position + delta;
            if (!CanStep(ground.WorldToCell(position), ground.WorldToCell(candidate)))
                return false;
            position = candidate;
            return true;
        }

        static Vector2 ReadKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return Vector2.zero;
            return new Vector2(
                (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0),
                (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
#elif ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(
                (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0) -
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
#else
            return Vector2.zero;
#endif
        }
    }
}

