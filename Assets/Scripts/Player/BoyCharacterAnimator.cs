using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Player
{
    /// <summary>
    /// Drives the 4-directional Boy AnimatorController (Idle, Walk, Attack, Dead) from TopDownMover and HealthSystem.
    /// Attaches the Animator onto SampleCharacterVisual.BodyRenderer so damage flash and cover visibility continue working.
    /// </summary>
    public class BoyCharacterAnimator : MonoBehaviour
    {
        public const string DefaultResourcesControllerPath = "Characters/Boy/BoyAnimatorController";

        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");

        [SerializeField] private string skinName = CharacterSkinCatalog.PlayerSkinName;
        [SerializeField] private RuntimeAnimatorController animatorController;
        [SerializeField] private Sprite defaultIdleSprite;
        [SerializeField] private float boyVisualScale = 1.15f;
        [SerializeField] private float sprintAnimSpeedMultiplier = 1.45f;
        [SerializeField] private bool faceAimWhenIdle = true;
        [SerializeField] private bool hideSamplePointerWhenAnimated = true;

        private TopDownMover _mover;
        private HealthSystem _health;
        private SampleCharacterVisual _visual;
        private CombatController _combat;
        private Animator _animator;
        private Vector2 _lastFacing = Vector2.down;
        private bool _isBound;

        public Vector2 LastFacing => _lastFacing;
        public Animator CharacterAnimator => _animator;
        public bool HasController => _animator != null && _animator.runtimeAnimatorController != null;
        public string SkinName => skinName;

        private void Awake()
        {
            _mover = GetComponent<TopDownMover>();
            _health = GetComponent<HealthSystem>();
            _visual = GetComponent<SampleCharacterVisual>();
        }

        private void Start()
        {
            if (!_isBound)
            {
                TryBindAnimator();
            }
        }

        private void OnEnable()
        {
            if (_health == null)
            {
                _health = GetComponent<HealthSystem>();
            }
            if (_health != null)
            {
                _health.OnDied += HandleDied;
                _health.OnRevived += HandleRevived;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnDied -= HandleDied;
                _health.OnRevived -= HandleRevived;
            }
        }

        public void SetFaceAimWhenIdle(bool enabled)
        {
            faceAimWhenIdle = enabled;
        }

        public bool ConfigureSkin(string targetSkinName, float visualScale = 1.15f)
        {
            skinName = string.IsNullOrEmpty(targetSkinName) ? CharacterSkinCatalog.PlayerSkinName : targetSkinName;
            RuntimeAnimatorController loaded = CharacterSkinCatalog.LoadController(skinName);
            if (loaded == null)
            {
                Debug.LogWarning($"[Sukiboys] AnimatorController for skin '{skinName}' not found at Resources/{CharacterSkinCatalog.GetControllerResourcesPath(skinName)}. Run 'Sukiboys/Setup All Character Skins & Animators (Boy + 10 Bots)' in Unity.");
            }
            Configure(loaded, null, visualScale);
            return HasController;
        }

        public void Configure(RuntimeAnimatorController controller, Sprite idleSprite = null, float visualScale = 1.15f)
        {
            animatorController = controller;
            if (idleSprite != null)
            {
                defaultIdleSprite = idleSprite;
            }
            boyVisualScale = visualScale;
            _isBound = false;
            if (animatorController == null && _animator != null)
            {
                _animator.runtimeAnimatorController = null;
            }
            TryBindAnimator();
        }

        public bool TryBindAnimator()
        {
            if (_isBound && HasController)
            {
                return true;
            }

            if (_visual == null)
            {
                _visual = GetComponent<SampleCharacterVisual>();
            }
            if (_visual == null)
            {
                return false;
            }

            _visual.EnsureVisuals();
            SpriteRenderer bodyRenderer = _visual.BodyRenderer;
            if (bodyRenderer == null)
            {
                return false;
            }

            if (animatorController == null)
            {
                string path = string.IsNullOrEmpty(skinName)
                    ? DefaultResourcesControllerPath
                    : CharacterSkinCatalog.GetControllerResourcesPath(skinName);
                animatorController = Resources.Load<RuntimeAnimatorController>(path);
            }

            if (animatorController == null)
            {
                return false;
            }

            if (defaultIdleSprite != null)
            {
                _visual.SetUseWhiteTint(true);
                _visual.SetBodySpriteInPlace(defaultIdleSprite);
            }
            else
            {
                _visual.SetUseWhiteTint(true);
                // Clear the geometric SampleShapeType.Circle placeholder BEFORE Animator binds,
                // so Animator WriteDefaults can NEVER cache the white circle as a fallback sprite.
                _visual.SetBodySpriteInPlace(null);
            }

            _visual.SetBodyScale(boyVisualScale);
            if (hideSamplePointerWhenAnimated)
            {
                _visual.SetPointerVisible(false);
            }

            // Offset body slightly so bottom-center pivot aligns with feet shadow & circle collider.
            bodyRenderer.transform.localPosition = new Vector3(0f, -0.32f, 0f);

            _animator = bodyRenderer.GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = bodyRenderer.gameObject.AddComponent<Animator>();
            }
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.runtimeAnimatorController = animatorController;

            YDepthSorter sorter = GetComponent<YDepthSorter>();
            if (sorter == null)
            {
                sorter = gameObject.AddComponent<YDepthSorter>();
            }
            sorter.Configure(bodyRenderer, -0.32f, false);

            _isBound = true;
            if (_animator.isActiveAndEnabled)
            {
                _animator.Rebind();
                ApplyAnimatorParameters(_lastFacing, false, false);
                _animator.Update(0f);
            }
            else
            {
                ApplyAnimatorParameters(_lastFacing, false, false);
            }

            // Cache the real animated sprite evaluated on frame 0 as a permanent fallback.
            if (bodyRenderer.sprite != null && bodyRenderer.sprite != SampleSpriteFactory.GetSprite(SampleShapeType.Circle))
            {
                defaultIdleSprite = bodyRenderer.sprite;
            }
            return true;
        }

        private void Update()
        {
            if (!_isBound && !TryBindAnimator())
            {
                return;
            }

            if (_health != null && _health.IsDead)
            {
                return;
            }

            bool isMoving = false;
            bool isSprinting = false;
            Vector2 desiredDir = _lastFacing;

            if (_mover != null)
            {
                Vector2 move = _mover.MoveInput;
                isMoving = move.sqrMagnitude > 0.01f;
                isSprinting = _mover.IsSprinting;

                if (_combat == null)
                {
                    _combat = GetComponent<CombatController>();
                }

                if (_combat != null && _combat.IsArmed)
                {
                    // Holding a weapon: always face the mouse so the weapon and body agree.
                    desiredDir = SnapToCardinal(_combat.AimDirection);
                }
                else if (isMoving)
                {
                    desiredDir = SnapToCardinal(move);
                }
                else if (faceAimWhenIdle && _mover.AimDirection.sqrMagnitude > 0.01f)
                {
                    desiredDir = SnapToCardinal(_mover.AimDirection);
                }
            }

            _lastFacing = desiredDir;
            ApplyAnimatorParameters(desiredDir, isMoving, isSprinting);
        }

        private void LateUpdate()
        {
            if (!_isBound || !HasController || _visual == null || _visual.BodyRenderer == null)
            {
                return;
            }

            // Safety guard: never allow an animated character to flash or stick on the white Circle placeholder.
            Sprite current = _visual.BodyRenderer.sprite;
            Sprite placeholderCircle = SampleSpriteFactory.GetSprite(SampleShapeType.Circle);
            if (current == null || current == placeholderCircle)
            {
                _animator.Update(0f);
                if ((_visual.BodyRenderer.sprite == null || _visual.BodyRenderer.sprite == placeholderCircle) && defaultIdleSprite != null)
                {
                    _visual.BodyRenderer.sprite = defaultIdleSprite;
                }
            }
        }

        public void TriggerAttack()
        {
            if (HasController)
            {
                _animator.SetTrigger(AttackHash);
            }
        }

        public void SetDead(bool dead)
        {
            if (HasController)
            {
                _animator.SetBool(IsDeadHash, dead);
            }
        }

        /// <summary>
        /// Maps any 2D vector to one of the four cardinal directions (Up, Down, Left, Right).
        /// </summary>
        public static Vector2 SnapToCardinal(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                return Vector2.down;
            }

            if (Mathf.Abs(direction.x) >= Mathf.Abs(direction.y))
            {
                return direction.x >= 0f ? Vector2.right : Vector2.left;
            }
            return direction.y >= 0f ? Vector2.up : Vector2.down;
        }

        private void ApplyAnimatorParameters(Vector2 cardinalFacing, bool isMoving, bool isSprinting)
        {
            if (!HasController)
            {
                return;
            }

            _animator.SetFloat(MoveXHash, cardinalFacing.x);
            _animator.SetFloat(MoveYHash, cardinalFacing.y);
            _animator.SetBool(IsMovingHash, isMoving);
            _animator.SetFloat(AnimSpeedHash, isSprinting ? sprintAnimSpeedMultiplier : 1f);
        }

        private void HandleDied(DamageInfo _)
        {
            SetDead(true);
        }

        private void HandleRevived()
        {
            SetDead(false);
            ApplyAnimatorParameters(_lastFacing, false, false);
        }
    }
}
