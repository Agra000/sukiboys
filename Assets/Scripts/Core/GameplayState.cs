using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Global gameplay gate. While inactive (e.g. match countdown or after Victory), movement input,
    /// hunger drain, loot pickup and attacks are frozen. Defaults to active so isolated scenes/tests just work.
    /// </summary>
    public static class GameplayState
    {
        public static bool IsActive { get; private set; } = true;

        public static void SetActive(bool active)
        {
            IsActive = active;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            IsActive = true;
        }
    }
}
