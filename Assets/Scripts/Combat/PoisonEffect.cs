using System;
using System.Collections.Generic;
using Sukiboys.Core;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Combat
{
    /// <summary>
    /// 15-second poison status effect shared by Player and Bots (triggered by poisoned Apples/Berries).
    /// Deals periodic poison damage to BOTH Health and Hunger, notifies HUD / WorldHealthBar so the HP bar turns green,
    /// and emits Minecraft-style rising green poison bubble particles while respecting tree cover visibility.
    /// </summary>
    public class PoisonEffect : MonoBehaviour
    {
        public const string DamageCause = "Poison";
        public const float DefaultDuration = 15f;
        public const float DefaultDamagePerSecond = 1f;
        public const float DefaultHungerDrainPerSecond = 1f;
        public const float DefaultTickInterval = 1f;
        public const string BubbleSpritePath = "Status/PoisonBubble";
        private const int BubbleParticleCount = 5;

        private static readonly Color BubbleBrightGreen = new Color(0.42f, 0.88f, 0.18f, 0.92f);
        private static readonly Color BubbleOliveGreen = new Color(0.62f, 0.92f, 0.28f, 0.85f);

        [SerializeField] private bool canKill = true;
        [SerializeField] private float tickInterval = DefaultTickInterval;

        private HealthSystem _health;
        private HungerSystem _hunger;
        private CoverVisibilityTarget _cover;
        private bool _subscribed;

        private bool _isActive;
        private float _remainingTime;
        private float _totalDuration = DefaultDuration;
        private float _damagePerSecond = DefaultDamagePerSecond;
        private float _hungerDrainPerSecond = DefaultHungerDrainPerSecond;
        private float _remainingDamage;
        private float _remainingHungerDrain;
        private float _tickAccumulator;
        private float _bubbleElapsed;

        private Transform _bubbleRoot;
        private readonly List<BubbleParticle> _bubbles = new List<BubbleParticle>(BubbleParticleCount);

        private class BubbleParticle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Angle;
            public float Radius;
            public float Phase;
            public float Speed;
            public float BaseScale;
            public Color BaseColor;
        }

        public static event Action<PoisonEffect> OnAnyPoisonApplied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnAnyPoisonApplied = null;
        }

        public event Action<float> OnPoisonApplied;
        public event Action OnPoisonEnded;

        public bool IsPoisoned => _isActive && _remainingTime > 0f && (_health == null || !_health.IsDead);
        public float RemainingTime => IsPoisoned ? _remainingTime : 0f;
        public float TotalDuration => _totalDuration;
        public float NormalizedRemaining => _totalDuration > 0f ? Mathf.Clamp01(RemainingTime / _totalDuration) : 0f;
        public bool CanKill
        {
            get => canKill;
            set => canKill = value;
        }

        private void Awake()
        {
            CacheComponents();
            Subscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void CacheComponents()
        {
            if (_health == null) _health = GetComponent<HealthSystem>();
            if (_hunger == null) _hunger = GetComponent<HungerSystem>();
            if (_cover == null) _cover = GetComponent<CoverVisibilityTarget>();
        }

        private void Subscribe()
        {
            if (_subscribed || _health == null)
            {
                return;
            }
            _health.OnDied += HandleDied;
            _health.OnRevived += HandleRevived;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed || _health == null)
            {
                return;
            }
            _health.OnDied -= HandleDied;
            _health.OnRevived -= HandleRevived;
            _subscribed = false;
        }

        private void HandleDied(DamageInfo _)
        {
            ClearPoison();
        }

        private void HandleRevived()
        {
            ClearPoison();
        }

        /// <summary>Applies or refreshes poison for the given duration (default 15 seconds), draining HP and Hunger.</summary>
        public void ApplyPoison(
            float duration = DefaultDuration,
            float damagePerSecond = DefaultDamagePerSecond,
            float hungerDrainPerSecond = DefaultHungerDrainPerSecond)
        {
            CacheComponents();
            Subscribe();

            if (duration <= 0f || (_health != null && _health.IsDead))
            {
                return;
            }

            bool wasPoisoned = IsPoisoned;
            if (wasPoisoned)
            {
                _remainingTime = Mathf.Max(_remainingTime, duration);
                _totalDuration = Mathf.Max(_totalDuration, _remainingTime);
                _damagePerSecond = Mathf.Max(_damagePerSecond, Mathf.Max(0f, damagePerSecond));
                _hungerDrainPerSecond = Mathf.Max(_hungerDrainPerSecond, Mathf.Max(0f, hungerDrainPerSecond));
                _remainingDamage = _remainingTime * _damagePerSecond;
                _remainingHungerDrain = _remainingTime * _hungerDrainPerSecond;
            }
            else
            {
                _totalDuration = duration;
                _remainingTime = duration;
                _damagePerSecond = Mathf.Max(0f, damagePerSecond);
                _hungerDrainPerSecond = Mathf.Max(0f, hungerDrainPerSecond);
                _remainingDamage = _totalDuration * _damagePerSecond;
                _remainingHungerDrain = _totalDuration * _hungerDrainPerSecond;
                // Start halfway toward the first tick so damage feedback feels immediate.
                _tickAccumulator = Mathf.Max(0.1f, tickInterval) * 0.45f;
                _bubbleElapsed = 0f;
            }
            _isActive = true;

            EnsureBubbleVisuals();
            SetBubblesActive(true);
            UpdateBubbleVisuals(0f);

            OnPoisonApplied?.Invoke(duration);
            OnAnyPoisonApplied?.Invoke(this);
        }

        public void ClearPoison()
        {
            bool wasActive = _isActive || _remainingTime > 0f;
            _isActive = false;
            _remainingTime = 0f;
            _totalDuration = 0f;
            _damagePerSecond = 0f;
            _hungerDrainPerSecond = 0f;
            _remainingDamage = 0f;
            _remainingHungerDrain = 0f;
            _tickAccumulator = 0f;
            _bubbleElapsed = 0f;
            SetBubblesActive(false);
            if (wasActive)
            {
                OnPoisonEnded?.Invoke();
            }
        }

        private void Update()
        {
            if (Application.isPlaying)
            {
                Tick(Time.deltaTime);
            }
        }

        /// <summary>Advances poison timer, periodic HP damage, and bubble particles. Public for EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            CacheComponents();
            Subscribe();

            if (!_isActive || _remainingTime <= 0f || deltaTime <= 0f)
            {
                if (_isActive && _remainingTime <= 0f)
                {
                    ClearPoison();
                }
                return;
            }

            if (_health != null && _health.IsDead)
            {
                ClearPoison();
                return;
            }

            if (!GameplayState.IsActive)
            {
                return;
            }

            float step = Mathf.Min(deltaTime, _remainingTime);
            _remainingTime = Mathf.Max(0f, _remainingTime - step);
            _tickAccumulator += step;

            float interval = Mathf.Max(0.1f, tickInterval);
            while (_tickAccumulator >= interval && (_remainingDamage > 0.001f || _remainingHungerDrain > 0.001f) && (_health == null || !_health.IsDead))
            {
                _tickAccumulator -= interval;

                if (_remainingHungerDrain > 0.001f && _hunger != null)
                {
                    float tickHunger = Mathf.Min(_hungerDrainPerSecond * interval, _remainingHungerDrain);
                    _remainingHungerDrain = Mathf.Max(0f, _remainingHungerDrain - tickHunger);
                    _hunger.Spend(tickHunger);
                }

                if (_remainingDamage > 0.001f)
                {
                    float tickDmg = Mathf.Min(_damagePerSecond * interval, _remainingDamage);
                    _remainingDamage = Mathf.Max(0f, _remainingDamage - tickDmg);
                    ApplyPoisonTickDamage(tickDmg);
                }
            }

            if (_remainingTime <= 0f || (_health != null && _health.IsDead))
            {
                // Flush any remaining drain so totals match duration * rate exactly.
                if (_remainingHungerDrain > 0.001f && _hunger != null && (_health == null || !_health.IsDead))
                {
                    float finalHunger = _remainingHungerDrain;
                    _remainingHungerDrain = 0f;
                    _hunger.Spend(finalHunger);
                }
                if (_remainingDamage > 0.001f && _health != null && !_health.IsDead)
                {
                    float finalDmg = _remainingDamage;
                    _remainingDamage = 0f;
                    ApplyPoisonTickDamage(finalDmg);
                }
                ClearPoison();
                return;
            }

            UpdateBubbleVisuals(step);
        }

        private void ApplyPoisonTickDamage(float amount)
        {
            if (_health == null || _health.IsDead || amount <= 0f)
            {
                return;
            }

            float actualDamage = amount;
            if (!canKill)
            {
                float maxAllowed = Mathf.Max(0f, _health.CurrentHealth - 1f);
                actualDamage = Mathf.Min(actualDamage, maxAllowed);
                if (actualDamage <= 0f)
                {
                    return;
                }
            }

            _health.TakeDamage(actualDamage, null, DamageCause, false);
        }

        // ---------------------------------------------------------------- Bubble VFX

        private void EnsureBubbleVisuals()
        {
            if (_bubbleRoot != null)
            {
                return;
            }

            GameObject rootGo = new GameObject("PoisonBubbles");
            rootGo.transform.SetParent(transform, false);
            _bubbleRoot = rootGo.transform;

            Sprite bubbleSprite = Resources.Load<Sprite>(BubbleSpritePath);

            _bubbles.Clear();
            for (int i = 0; i < BubbleParticleCount; i++)
            {
                GameObject pGo = new GameObject($"PoisonBubble_{i}");
                pGo.transform.SetParent(_bubbleRoot, false);
                Color tint = i % 2 == 0 ? BubbleBrightGreen : BubbleOliveGreen;
                SpriteRenderer sr;
                float baseScale;
                if (bubbleSprite != null)
                {
                    sr = pGo.AddComponent<SpriteRenderer>();
                    sr.sprite = bubbleSprite;
                    sr.color = tint;
                    sr.sortingOrder = SortingOrders.WorldUIFill + 8;
                    baseScale = 0.24f + (i % 2) * 0.08f;
                }
                else
                {
                    sr = SampleSpriteFactory.ConfigureRenderer(
                        pGo,
                        SampleShapeType.Ring,
                        tint,
                        SortingOrders.WorldUIFill + 8
                    );
                    baseScale = 0.16f + (i % 2) * 0.05f;
                }

                _bubbles.Add(new BubbleParticle
                {
                    Transform = pGo.transform,
                    Renderer = sr,
                    Angle = (i / (float)BubbleParticleCount) * Mathf.PI * 2f,
                    Radius = 0.24f + (i % 3) * 0.11f,
                    Phase = i / (float)BubbleParticleCount,
                    Speed = 0.85f + (i % 3) * 0.18f,
                    BaseScale = baseScale,
                    BaseColor = tint
                });
            }
        }

        private void SetBubblesActive(bool active)
        {
            if (_bubbleRoot != null && _bubbleRoot.gameObject.activeSelf != active)
            {
                _bubbleRoot.gameObject.SetActive(active);
            }
            if (!active)
            {
                for (int i = 0; i < _bubbles.Count; i++)
                {
                    if (_bubbles[i].Renderer != null)
                    {
                        _bubbles[i].Renderer.enabled = false;
                    }
                }
            }
        }

        private void UpdateBubbleVisuals(float deltaTime)
        {
            if (_bubbleRoot == null || !_bubbleRoot.gameObject.activeSelf)
            {
                return;
            }

            _bubbleElapsed += deltaTime;
            float coverAlpha = _cover != null ? _cover.CurrentVisibility : 1f;

            for (int i = 0; i < _bubbles.Count; i++)
            {
                BubbleParticle b = _bubbles[i];
                if (b.Transform == null || b.Renderer == null)
                {
                    continue;
                }

                float cycle = Mathf.Repeat(_bubbleElapsed * b.Speed + b.Phase, 1f);
                float swirlAngle = b.Angle + _bubbleElapsed * 2.2f;
                float x = Mathf.Cos(swirlAngle) * b.Radius;
                float y = 0.12f + cycle * 0.92f;
                b.Transform.localPosition = new Vector3(x, y, 0f);

                float scale = b.BaseScale * Mathf.Lerp(0.65f, 1.25f, cycle);
                b.Transform.localScale = new Vector3(scale, scale, 1f);

                float alpha = Mathf.Sin(cycle * Mathf.PI) * coverAlpha;
                Color c = b.BaseColor;
                c.a = b.BaseColor.a * alpha;
                b.Renderer.color = c;
                b.Renderer.enabled = c.a > 0.02f;
            }
        }
    }
}
