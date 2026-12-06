using System;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Combat
{
    public struct DamageInfo
    {
        public float Amount;
        public GameObject Attacker;
        public string Cause;

        public DamageInfo(float amount, GameObject attacker, string cause)
        {
            Amount = amount;
            Attacker = attacker;
            Cause = cause;
        }
    }

    /// <summary>
    /// Reusable health component for Player, Bots and test dummies.
    /// </summary>
    public class HealthSystem : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float flashDuration = 0.14f;
        [SerializeField] private Color flashColor = new Color(1f, 0.35f, 0.3f, 1f);

        private float _currentHealth;
        private bool _initialized;
        private bool _isDead;
        private float _flashTimer;
        private SpriteRenderer _flashRenderer;
        private Color _flashBaseColor;
        private SpriteRenderer _flashOverlay;
        private static Material _flashMaterial;

        public const string HitFlashName = "HitFlash";
        /// <summary>How long a hit shows the solid white silhouette (snaps back, no fade).</summary>
        public const float HitFlashSeconds = 0.1f;

        public float MaxHealth => maxHealth;
        public float CurrentHealth
        {
            get
            {
                EnsureInitialized();
                return _currentHealth;
            }
        }
        public float Normalized => MaxHealth > 0f ? CurrentHealth / MaxHealth : 0f;
        public bool IsDead => _isDead;
        public bool IsInvulnerable { get; set; }
        public DamageInfo LastDamage { get; private set; }

        /// <summary>Global notification fired whenever any HealthSystem receives damage (used by HUD damage popups).</summary>
        public static event Action<HealthSystem, DamageInfo> OnAnyDamaged;
        /// <summary>Global notification fired whenever any HealthSystem restores health (used by world heal effects).</summary>
        public static event Action<HealthSystem, float> OnAnyHealed;
        /// <summary>Global notification fired whenever any HealthSystem dies (used by audio & feedback).</summary>
        public static event Action<HealthSystem, DamageInfo> OnAnyDied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnAnyDamaged = null;
            OnAnyHealed = null;
            OnAnyDied = null;
        }

        /// <summary>(current, max)</summary>
        public event Action<float, float> OnHealthChanged;
        public event Action<DamageInfo> OnDamaged;
        public event Action<DamageInfo> OnDied;
        public event Action OnRevived;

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
            _currentHealth = maxHealth;
            _initialized = true;
        }

        public void Configure(float max, bool refill = true)
        {
            maxHealth = Mathf.Max(1f, max);
            EnsureInitialized();
            _currentHealth = refill ? maxHealth : Mathf.Min(_currentHealth, maxHealth);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        public bool TakeDamage(float amount, GameObject attacker = null, string cause = "Damage", bool flash = true)
        {
            return TakeDamage(new DamageInfo(amount, attacker, cause), flash);
        }

        public bool TakeDamage(DamageInfo info, bool flash = true)
        {
            EnsureInitialized();
            if (_isDead || IsInvulnerable || info.Amount <= 0f)
            {
                return false;
            }

            _currentHealth = Mathf.Max(0f, _currentHealth - info.Amount);
            LastDamage = info;

            if (flash)
            {
                TriggerFlash();
            }

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnDamaged?.Invoke(info);
            OnAnyDamaged?.Invoke(this, info);

            if (_currentHealth <= 0f)
            {
                _isDead = true;
                OnDied?.Invoke(info);
                OnAnyDied?.Invoke(this, info);
            }
            return true;
        }

        /// <summary>Returns the amount actually healed.</summary>
        public float Heal(float amount)
        {
            EnsureInitialized();
            if (_isDead || amount <= 0f)
            {
                return 0f;
            }

            float before = _currentHealth;
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            float healed = _currentHealth - before;
            if (healed > 0f)
            {
                OnHealthChanged?.Invoke(_currentHealth, maxHealth);
                OnAnyHealed?.Invoke(this, healed);
            }
            return healed;
        }

        public void SetFlashColor(Color color)
        {
            flashColor = color;
        }

        public void Revive()
        {
            EnsureInitialized();
            _isDead = false;
            _currentHealth = maxHealth;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnRevived?.Invoke();
        }

        private void TriggerFlash()
        {
            if (_flashRenderer == null)
            {
                SampleCharacterVisual visual = GetComponent<SampleCharacterVisual>();
                if (visual == null || visual.BodyRenderer == null)
                {
                    return;
                }
                _flashRenderer = visual.BodyRenderer;
                _flashBaseColor = visual.BodyColor;
                _flashOverlay = CreateFlashOverlay(_flashRenderer);
            }
            _flashTimer = _flashOverlay != null ? HitFlashSeconds : flashDuration;
        }

        /// <summary>White silhouette child on the body. Null when no flash shader exists (then the body is tinted instead).</summary>
        private static SpriteRenderer CreateFlashOverlay(SpriteRenderer body)
        {
            if (_flashMaterial == null)
            {
                Shader shader = Shader.Find("Sukiboys/SpriteFlash");
                if (shader == null)
                {
                    shader = Shader.Find("GUI/Text Shader");
                }
                if (shader == null)
                {
                    return null;
                }
                _flashMaterial = new Material(shader) { name = "HitFlash" };
            }

            GameObject go = new GameObject(HitFlashName);
            go.transform.SetParent(body.transform, false);
            SpriteRenderer overlay = go.AddComponent<SpriteRenderer>();
            overlay.sharedMaterial = _flashMaterial;
            // Kept inactive between flashes so CoverVisibilityTarget never adopts and re-enables it.
            go.SetActive(false);
            overlay.enabled = false;
            return overlay;
        }

        /// <summary>Advances the hit flash. Public for deterministic EditMode tests.</summary>
        public void TickFlash(float deltaTime)
        {
            if (_flashRenderer == null)
            {
                return;
            }

            if (_flashOverlay == null)
            {
                if (_flashTimer <= 0f)
                {
                    return;
                }
                _flashTimer = Mathf.Max(0f, _flashTimer - deltaTime);
                float t = flashDuration > 0f ? _flashTimer / flashDuration : 0f;
                Color c = Color.Lerp(_flashBaseColor, flashColor, t);
                c.a = _flashRenderer.color.a; // keep alpha owned by CoverVisibilityTarget
                _flashRenderer.color = c;
                return;
            }

            _flashTimer = Mathf.Max(0f, _flashTimer - deltaTime);
            bool showing = _flashTimer > 0f;
            if (showing)
            {
                SpriteRenderer body = _flashRenderer;
                _flashOverlay.sprite = body.sprite;
                _flashOverlay.flipX = body.flipX;
                _flashOverlay.flipY = body.flipY;
                _flashOverlay.sortingLayerID = body.sortingLayerID;
                _flashOverlay.sortingOrder = body.sortingOrder + 1;
                _flashOverlay.color = new Color(1f, 1f, 1f, body.color.a);
                _flashOverlay.enabled = body.enabled;
            }
            if (_flashOverlay.gameObject.activeSelf != showing)
            {
                _flashOverlay.gameObject.SetActive(showing);
            }
            if (!showing)
            {
                _flashOverlay.enabled = false;
            }
        }

        // LateUpdate so the overlay copies the sprite after the animator picked this frame's one.
        private void LateUpdate()
        {
            TickFlash(Time.deltaTime);
        }
    }
}
