using Sukiboys.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sukiboys.Editor
{
    public static class Milestone2SceneSetup
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Sukiboys/Setup Milestone 2 Scene (Forest + Cover)")]
        public static void BuildMilestone2Scene()
        {
            Milestone1SceneSetup.BuildMilestone1Scene();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject playerGo = GameObject.Find("Player");
            BasicArenaBuilder arena = Object.FindFirstObjectByType<BasicArenaBuilder>();

            GameObject coverGo = FindOrCreateRoot(scene, "CoverVisibilitySystem");
            CoverVisibilitySystem coverSystem = coverGo.GetComponent<CoverVisibilitySystem>();
            if (coverSystem == null)
            {
                coverSystem = coverGo.AddComponent<CoverVisibilitySystem>();
            }

            if (playerGo != null)
            {
                coverSystem.SetViewer(playerGo.transform);
            }
            if (arena != null)
            {
                coverSystem.Configure(arena.CloseRevealRadius);
            }

            EditorUtility.SetDirty(coverSystem);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Sukiboys] Milestone 2 scene setup complete: " + ScenePath);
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
    }
}
