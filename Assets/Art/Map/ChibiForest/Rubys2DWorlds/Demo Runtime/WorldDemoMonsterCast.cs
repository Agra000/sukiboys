using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace RubysGameStudio.Worlds.Demo
{
    public interface IWorldDemoNavigation
    {
        bool CanStep(Vector3Int from, Vector3Int to);
    }

    [DisallowMultipleComponent]
    public sealed class WorldDemoMonsterCast : MonoBehaviour
    {
        [Serializable]
        public sealed class Character
        {
            public string name;
            public Sprite idleSprite;
            public AnimationClip idle, walk, happy, sad, jump;
            public float height;

            public AnimationClip[] Clips => new[] { idle, walk, happy, sad, jump };
        }

        [SerializeField] Tilemap ground;
        [SerializeField] MonoBehaviour navigator;
        [SerializeField] Character[] characters = Array.Empty<Character>();
        [SerializeField] Vector3Int firstHome;

        const string GroupName = "Monster Atelier Guests";

        public void Configure(Tilemap map, MonoBehaviour walker, Character[] cast, Vector3Int home)
        {
            ground = map;
            navigator = walker;
            characters = cast;
            firstHome = home;
        }

        void Start() => Populate();

        public GameObject Populate()
        {
            if (transform.Find(GroupName) || !ground || navigator is not IWorldDemoNavigation navigation)
                return null;

            var spawn = ground.WorldToCell(navigator.transform.position);
            var reachable = WorldDemoMonster.FindRoutes(spawn, navigation.CanStep,
                ground.cellBounds.size.x * ground.cellBounds.size.y);
            var available = reachable.Keys.Where(cell => cell != spawn).ToList();
            var group = new GameObject(GroupName);
            group.transform.SetParent(transform, false);

            for (var i = 0; i < characters.Length && available.Count > 0; i++)
            {
                var ideal = i == 0 ? firstHome : new Vector3Int(14, 5);
                var home = available.OrderBy(cell => (cell - ideal).sqrMagnitude).First();
                available.Remove(home);
                var guest = new GameObject(characters[i].name);
                guest.transform.SetParent(group.transform, false);
                guest.transform.position = ground.GetCellCenterWorld(home);
                guest.AddComponent<WorldDemoMonster>().Configure(characters[i], ground, navigation.CanStep,
                    home, i == 0 ? .94f : 1.12f, i == 1);
            }
            return group;
        }
    }
}
