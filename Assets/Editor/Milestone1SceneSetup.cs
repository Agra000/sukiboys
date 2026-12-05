using Sukiboys.CameraSystem;
using Sukiboys.Core;
using Sukiboys.Movement;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sukiboys.Editor
{
    public static class Milestone1SceneSetup
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Sukiboys/Setup Milestone 1 Scene")]
        public static void BuildMilestone1Scene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Configure Arena
            GameObject arenaGo = FindOrCreateRoot(scene, "Arena");
            arenaGo.transform.position = Vector3.zero;
            BasicArenaBuilder arena = GetOrAddComponent<BasicArenaBuilder>(arenaGo);

            // Configure Player
            GameObject playerGo = FindOrCreateRoot(scene, "Player");
            playerGo.layer = GameLayers.Combatant;
            playerGo.transform.position = Vector3.zero;

            Rigidbody2D rb = GetOrAddComponent<Rigidbody2D>(playerGo);
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = GetOrAddComponent<CircleCollider2D>(playerGo);
            col.radius = 0.42f;
            col.isTrigger = false;

            GetOrAddComponent<TopDownMover>(playerGo);
            GetOrAddComponent<PlayerMovementController>(playerGo);
            GetOrAddComponent<SampleCharacterVisual>(playerGo);

            // Configure Main Camera
            Camera mainCam = Object.FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            mainCam.orthographic = true;
            mainCam.orthographicSize = 7.5f;
            mainCam.backgroundColor = new Color(0.08f, 0.11f, 0.09f, 1f);
            mainCam.transform.position = new Vector3(0f, 0f, -10f);

            CameraFollow2D follow = GetOrAddComponent<CameraFollow2D>(mainCam.gameObject);
            follow.SetTarget(playerGo.transform);
            follow.ConfigureBounds(arena.ArenaSize, arena.BorderThickness);

            EditorUtility.SetDirty(arena);
            EditorUtility.SetDirty(playerGo);
            EditorUtility.SetDirty(follow);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Sukiboys] Milestone 1 scene setup complete: " + ScenePath);
        }

        public static void BuildMilestone1SceneBatch()
        {
            BuildMilestone1Scene();
        }

        private static GameObject FindOrCreateRoot(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == objectName)
                {
                    return root;
                }
            }

            GameObject created = new GameObject(objectName);
            SceneManager.MoveGameObjectToScene(created, scene);
            return created;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }
    }
}
