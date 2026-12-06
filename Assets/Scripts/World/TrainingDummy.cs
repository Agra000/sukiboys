using Sukiboys.Audio;
using Sukiboys.Combat;
using Sukiboys.Movement;
using Sukiboys.Player;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Practice / bot target lifecycle: takes damage, plays a brief death pose (when animated),
    /// disappears while knocked out, and respawns at full health a few seconds later.
    /// </summary>
    [RequireComponent(typeof(HealthSystem))]
    public class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private float respawnSeconds = 5f;
        [SerializeField] private float animatedDeathHoldSeconds = 0.55f;

        private HealthSystem _health;
        private TopDownMover _mover;
        private BoyCharacterAnimator _animator;
        private bool _subscribed;
        private float _respawnTimer;
        private float _hideDelayTimer;
        private bool _visualsHidden;

        public bool IsDown { get; private set; }

        private HealthSystem Health => _health != null ? _health : (_health = GetComponent<HealthSystem>());

        public void Initialize()
        {
            Subscribe();
        }

        private void Awake()
        {
            Subscribe();
        }

        private void OnDestroy()
        {
            if (_subscribed && Health != null)
            {
                Health.OnDied -= HandleDied;
            }
        }

        private void Subscribe()
        {
            if (_subscribed || Health == null)
            {
                return;
            }
            _mover = GetComponent<TopDownMover>();
            _animator = GetComponent<BoyCharacterAnimator>();
            Health.OnDied += HandleDied;
            _subscribed = true;
        }

        private void HandleDied(DamageInfo info)
        {
            IsDown = true;
            _respawnTimer = respawnSeconds;

            if (_mover != null)
            {
                _mover.StopImmediately();
            }

            SetCollidersEnabled(false);

            bool hasDeathAnim = _animator != null && _animator.HasController && animatedDeathHoldSeconds > 0f;
            if (hasDeathAnim)
            {
                _hideDelayTimer = animatedDeathHoldSeconds;
                _visualsHidden = false;
            }
            else
            {
                _hideDelayTimer = 0f;
                SetVisualsActive(false);
            }
        }

        private void Update()
        {
            if (!IsDown)
            {
                return;
            }

            if (!_visualsHidden && _hideDelayTimer > 0f)
            {
                _hideDelayTimer -= Time.deltaTime;
                if (_hideDelayTimer <= 0f)
                {
                    SetVisualsActive(false);
                }
            }

            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                IsDown = false;
                SetVisualsActive(true);
                SetCollidersEnabled(true);
                Health.Revive();
                GameAudioManager.PlayDummyRespawn(transform.position);
            }
        }

        private void SetCollidersEnabled(bool enabledState)
        {
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.enabled = enabledState;
            }
        }

        private void SetVisualsActive(bool active)
        {
            _visualsHidden = !active;
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(active);
            }
        }
    }
}
