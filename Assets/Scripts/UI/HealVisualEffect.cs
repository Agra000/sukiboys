using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.UI
{
    /// <summary>
    /// World-space heal visual feedback: spawns clean floating green "+" symbols around any entity
    /// (Player or Bot) that eats food or restores health.
    /// Automatically respects CoverVisibilityTarget so bots hidden behind trees do not leak their position.
    /// With the Ninja Adventure art, one particle is the heart-plus Heal icon and the rest play the Boost sparkle sheet.
    /// </summary>
    public class HealVisualEffect : MonoBehaviour
    {
        private const int PlusParticleCount = 6;
        private const float EffectDuration = 1.1f;

        private static readonly Color PlusBrightGreen = new Color(0.28f, 1f, 0.48f, 1f);
        private static readonly Color PlusMintGreen = new Color(0.72f, 1f, 0.80f, 1f);

        private static readonly Dictionary<int, int> LastSpawnFrameByTarget = new Dictionary<int, int>();
        private static bool _listenerRegistered;

        private Transform _followTarget;
        private CoverVisibilityTarget _targetCover;
        private readonly List<PlusParticle> _particles = new List<PlusParticle>(PlusParticleCount);
        private float _elapsed;

        public int PlusCount => _particles.Count;

        private class PlusParticle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 LocalOffset;
            public float RiseSpeed;
            public float SwayPhase;
            public float SwayAmplitude;
            public float BaseScale;
            public float Delay;
            public Color BaseColor;
            public Sprite[] Frames;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            UnsubscribeEvents();
            LastSpawnFrameByTarget.Clear();
        }

        public static void EnsureListener()
        {
            if (_listenerRegistered)
            {
                return;
            }
            HealthSystem.OnAnyHealed += HandleAnyHealed;
            HungerSystem.OnAnyAteFood += HandleAnyAteFood;
            _listenerRegistered = true;
        }

        private static void UnsubscribeEvents()
        {
            if (!_listenerRegistered)
            {
                return;
            }
            HealthSystem.OnAnyHealed -= HandleAnyHealed;
            HungerSystem.OnAnyAteFood -= HandleAnyAteFood;
            _listenerRegistered = false;
        }

        private static void HandleAnyHealed(HealthSystem health, float healed)
        {
            if (health != null && healed > 0f)
            {
                HungerSystem hunger = health.GetComponent<HungerSystem>();
                if (hunger != null && hunger.LastEatWasPoisoned && hunger.LastEatFrame == Time.frameCount)
                {
                    return;
                }
                SpawnFor(health.transform);
            }
        }

        private static void HandleAnyAteFood(HungerSystem hunger, FoodData food)
        {
            if (hunger != null && food != null && !hunger.LastEatWasPoisoned)
            {
                SpawnFor(hunger.transform);
            }
        }

        /// <summary>
        /// Spawns floating green "+" symbols around target.
        /// Returns null if target is hidden behind tree cover or already spawned this frame.
        /// </summary>
        public static HealVisualEffect SpawnFor(Transform target)
        {
            if (target == null)
            {
                return null;
            }

            // Do not leak the position of a bot currently concealed behind a tree.
            CoverVisibilityTarget cover = target.GetComponent<CoverVisibilityTarget>();
            if (cover != null && cover.IsHidden)
            {
                return null;
            }

            // Deduplicate when HungerSystem.Eat() calls HealthSystem.Heal() in the same frame.
            int id = target.gameObject.GetInstanceID();
            int frame = Time.frameCount;
            if (LastSpawnFrameByTarget.TryGetValue(id, out int lastFrame) && lastFrame == frame)
            {
                return null;
            }
            LastSpawnFrameByTarget[id] = frame;

            GameObject go = new GameObject("HealVisualEffect");
            go.transform.position = target.position;
            HealVisualEffect fx = go.AddComponent<HealVisualEffect>();
            fx.Initialize(target, cover);
            return fx;
        }

        private void Initialize(Transform target, CoverVisibilityTarget cover)
        {
            _followTarget = target;
            _targetCover = cover;

            // Spawn only crisp, outlined green "+" symbols around the entity.
            for (int i = 0; i < PlusParticleCount; i++)
            {
                float angle = (i / (float)PlusParticleCount) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                float radius = Random.Range(0.38f, 0.72f);
                Vector2 offset = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.55f + 0.24f);

                GameObject pGo = new GameObject($"HealPlus_{i}");
                pGo.transform.SetParent(transform, false);
                pGo.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

                Color tint = Color.Lerp(PlusBrightGreen, PlusMintGreen, Random.Range(0f, 1f));
                SpriteRenderer sr = SampleSpriteFactory.ConfigureRenderer(pGo, SampleShapeType.Plus, tint, SortingOrders.WorldUIFill + 10);
                float baseScale = Random.Range(0.45f, 0.60f);
                pGo.transform.localScale = Vector3.zero;
                Sprite[] frames = null;
                Sprite heart = NinjaSkin.HealIcon;
                if (heart != null && i == 0)
                {
                    sr.sprite = heart;
                    tint = Color.white;
                    offset = new Vector2(0f, 0.55f);
                }
                else if (NinjaSkin.HealFrames.Length > 0)
                {
                    frames = NinjaSkin.HealFrames;
                    sr.sprite = frames[0];
                    baseScale *= 0.45f;
                }

                _particles.Add(new PlusParticle
                {
                    Transform = pGo.transform,
                    Renderer = sr,
                    LocalOffset = offset,
                    RiseSpeed = Random.Range(0.9f, 1.3f),
                    SwayPhase = Random.Range(0f, Mathf.PI * 2f),
                    SwayAmplitude = Random.Range(0.06f, 0.12f),
                    BaseScale = baseScale,
                    Delay = i * 0.05f,
                    BaseColor = tint,
                    Frames = frames
                });
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= EffectDuration)
            {
                Destroy(gameObject);
                return;
            }

            if (_followTarget != null)
            {
                transform.position = _followTarget.position;
            }

            float coverAlpha = _targetCover != null ? _targetCover.CurrentVisibility : 1f;

            for (int i = 0; i < _particles.Count; i++)
            {
                PlusParticle p = _particles[i];
                if (p.Transform == null || p.Renderer == null)
                {
                    continue;
                }

                float localElapsed = _elapsed - p.Delay;
                if (localElapsed < 0f)
                {
                    p.Transform.localScale = Vector3.zero;
                    continue;
                }

                float life = Mathf.Max(0.1f, EffectDuration - p.Delay);
                float t = Mathf.Clamp01(localElapsed / life);

                float pop = t < 0.16f ? Mathf.Lerp(0.25f, 1.25f, t / 0.16f) : Mathf.Lerp(1.25f, 0.90f, (t - 0.16f) / 0.84f);
                float scale = p.BaseScale * pop;
                p.Transform.localScale = new Vector3(scale, scale, 1f);

                float swayX = Mathf.Sin(localElapsed * 6.5f + p.SwayPhase) * p.SwayAmplitude;
                float riseY = p.RiseSpeed * localElapsed * (1.15f - 0.35f * t);
                p.Transform.localPosition = new Vector3(p.LocalOffset.x + swayX, p.LocalOffset.y + riseY, 0f);

                float alpha = t > 0.65f ? Mathf.Clamp01(1f - (t - 0.65f) / 0.35f) : 1f;
                Color c = p.BaseColor;
                c.a = alpha * coverAlpha;
                p.Renderer.color = c;
                if (p.Frames != null)
                {
                    p.Renderer.sprite = p.Frames[Mathf.Min((int)(t * p.Frames.Length), p.Frames.Length - 1)];
                }
                p.Renderer.enabled = c.a > 0.01f;
            }
        }
    }
}
