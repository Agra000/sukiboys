using Sukiboys.Combat;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Stationary practice target for the combat system: takes damage, disappears when its health
    /// runs out and comes back at full health a few seconds later.
    /// </summary>
    [RequireComponent(typeof(HealthSystem))]
    public class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private float respawnSeconds = 5f;

        private HealthSystem _health;
        private bool _subscribed;
        private float _respawnTimer;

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
            Health.OnDied += HandleDied;
            _subscribed = true;
        }

        private void HandleDied(DamageInfo info)
        {
            IsDown = true;
            _respawnTimer = respawnSeconds;
            SetPresent(false);
        }

        private void Update()
        {
            if (!IsDown)
            {
                return;
            }
            _respawnTimer -= Time.deltaTime;
            if (_respawnTimer <= 0f)
            {
                IsDown = false;
                Health.Revive();
                SetPresent(true);
            }
        }

        private void SetPresent(bool present)
        {
            foreach (Collider2D col in GetComponents<Collider2D>())
            {
                col.enabled = present;
            }
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(present);
            }
        }
    }
}
