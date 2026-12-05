using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Tilemaps;
using Random = UnityEngine.Random;

namespace RubysGameStudio.Worlds.Demo
{
    public sealed class WorldDemoMonster : MonoBehaviour
    {
        enum Action { Idle, Walk, Happy, Sad, Jump }

        static readonly Vector3Int[] Directions =
            { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

        readonly Queue<Vector3Int> route = new();
        WorldDemoMonsterCast.Character character;
        Tilemap ground;
        Func<Vector3Int, Vector3Int, bool> canStep;
        Vector3Int home;
        float speed;
        bool pauseFirst;

        SpriteRenderer sprite;
        Animator animator;
        PlayableGraph graph;
        AnimationPlayableOutput animationOutput;
        AnimationClipPlayable[] animations;
        Action action;
        float timeLeft;

        internal void Configure(WorldDemoMonsterCast.Character guest, Tilemap tilemap,
            Func<Vector3Int, Vector3Int, bool> navigation, Vector3Int origin, float travelSpeed, bool startWithPause)
        {
            character = guest;
            ground = tilemap;
            canStep = navigation;
            home = origin;
            speed = travelSpeed;
            pauseFirst = startWithPause;

            var visual = new GameObject("Sprite");
            visual.transform.SetParent(transform, false);
            sprite = visual.AddComponent<SpriteRenderer>();
            sprite.sprite = character.idleSprite;
            float scale = character.height / sprite.sprite.bounds.size.y;
            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = new Vector3(0, -sprite.sprite.bounds.min.y * scale);
            sprite.flipX = pauseFirst;
            animator = visual.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            UpdateSorting();
        }

        void Start()
        {
            graph = PlayableGraph.Create(name + " showcase animations");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            animationOutput = AnimationPlayableOutput.Create(graph, "Sprite animation", animator);
            var clips = character.Clips;
            animations = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++)
                animations[i] = AnimationClipPlayable.Create(graph, clips[i]);

            graph.Play();
            if (pauseFirst)
                Play(Action.Idle, Random.Range(2f, 3.3f));
            else
                StartWalk();
        }

        void Update() => Advance(Time.deltaTime);

        void Advance(float deltaTime)
        {
            if (action == Action.Walk)
                FollowRoute(deltaTime);
            else
            {
                timeLeft -= deltaTime;
                if (timeLeft <= 0)
                {
                    if (action == Action.Idle)
                        StartWalk();
                    else
                        Play(Action.Idle, Random.Range(1.35f, 2.8f));
                }
            }

            graph.Evaluate(deltaTime);
            UpdateSorting();
        }

        void StartWalk()
        {
            var start = ground.WorldToCell(transform.position);
            var routes = FindRoutes(start, canStep, 5);
            var destinations = new List<Vector3Int>();
            foreach (var (cell, hop) in routes)
                if (hop.steps >= 2 && (cell - home).sqrMagnitude <= 25)
                    destinations.Add(cell);
            if (destinations.Count == 0)
            {
                Play(Action.Idle, 2);
                return;
            }

            var target = destinations[Random.Range(0, destinations.Count)];
            var reverse = new Stack<Vector3Int>();
            for (var cell = target; cell != start; cell = routes[cell].previous)
                reverse.Push(cell);
            route.Clear();
            foreach (var cell in reverse)
                route.Enqueue(cell);
            Play(Action.Walk, 0);
        }

        void FollowRoute(float deltaTime)
        {
            Vector3 target = ground.GetCellCenterWorld(route.Peek());
            Vector3 current = transform.position;
            float horizontal = target.x - current.x;
            if (Mathf.Abs(horizontal) > .001f)
                sprite.flipX = horizontal < 0;

            transform.position = Vector3.MoveTowards(current, target, speed * deltaTime);
            if (transform.position != target)
                return;

            route.Dequeue();
            if (route.Count == 0)
            {
                var expression = (Action)Random.Range((int)Action.Happy, (int)Action.Jump + 1);
                Play(expression, animations[(int)expression].GetAnimationClip().length);
            }
        }

        void Play(Action next, float seconds)
        {
            action = next;
            timeLeft = seconds;
            var playable = animations[(int)action];
            playable.SetTime(0);
            animationOutput.SetSourcePlayable(playable);
        }

        void UpdateSorting() =>
            sprite.sortingOrder = 11 + Mathf.RoundToInt((12 - transform.position.y) * 32);

        void OnDestroy()
        {
            if (graph.IsValid())
                graph.Destroy();
        }

        internal static Dictionary<Vector3Int, (Vector3Int previous, int steps)> FindRoutes(
            Vector3Int start, Func<Vector3Int, Vector3Int, bool> canStep, int maxSteps)
        {
            var visited = new Dictionary<Vector3Int, (Vector3Int previous, int steps)> { [start] = (start, 0) };
            var pending = new Queue<Vector3Int>();
            pending.Enqueue(start);
            while (pending.TryDequeue(out var cell))
            {
                int steps = visited[cell].steps;
                if (steps >= maxSteps)
                    continue;
                foreach (var direction in Directions)
                {
                    var next = cell + direction;
                    if (visited.ContainsKey(next) || !canStep(cell, next))
                        continue;
                    visited.Add(next, (cell, steps + 1));
                    pending.Enqueue(next);
                }
            }
            return visited;
        }
    }
}
