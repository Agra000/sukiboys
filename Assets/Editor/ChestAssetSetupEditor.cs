using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Slices 2D Chests & Coins/Chest.png (42x18 -> Chest_Closed 21x18 & Chest_Open 21x18)
    /// and builds Chest open/close AnimationClips + AnimatorController in Assets/Resources/Chest/.
    /// </summary>
    public static class ChestAssetSetupEditor
    {
        public const string SourceChestPath = "Assets/2D Chests & Coins/2D Chests & Coins/Chest.png";
        public const string ClipsFolder = "Assets/Animations/Chest";
        public const string ResourcesChestFolder = "Assets/Resources/Chest";
        public const string ControllerAssetPath = ResourcesChestFolder + "/ChestAnimatorController.controller";

        private static readonly Vector2 ChestPivot = new Vector2(0.5f, 0.10f);

        [MenuItem("Sukiboys/Setup Chest Sprites & Animator")]
        public static void SetupChestAssets()
        {
            TextureImporter importer = AssetImporter.GetAtPath(SourceChestPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError("[Sukiboys] Chest.png not found at " + SourceChestPath);
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            SpriteRect[] rects =
            {
                new SpriteRect
                {
                    name = "Chest_Closed",
                    spriteID = GUID.Generate(),
                    rect = new Rect(0f, 0f, 21f, 18f),
                    alignment = SpriteAlignment.Custom,
                    pivot = ChestPivot
                },
                new SpriteRect
                {
                    name = "Chest_Open",
                    spriteID = GUID.Generate(),
                    rect = new Rect(21f, 0f, 21f, 18f),
                    alignment = SpriteAlignment.Custom,
                    pivot = ChestPivot
                }
            };

            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            importer.SaveAndReimport();

            EnsureFolder("Assets/Animations");
            EnsureFolder(ClipsFolder);
            EnsureFolder("Assets/Resources");
            EnsureFolder(ResourcesChestFolder);

            LoadChestSprites(out Sprite closedSprite, out Sprite openSprite);
            if (closedSprite == null || openSprite == null)
            {
                Debug.LogError("[Sukiboys] Failed to load Chest_Closed / Chest_Open sprites from " + SourceChestPath);
                return;
            }

            AnimationClip closedClip = CreateClip($"{ClipsFolder}/Chest_Closed.anim", new[] { closedSprite }, 4f, true);
            AnimationClip openClip = CreateClip($"{ClipsFolder}/Chest_Open.anim", new[] { openSprite }, 4f, true);
            AnimationClip openingClip = CreateClip($"{ClipsFolder}/Chest_Opening.anim", new[] { closedSprite, openSprite }, 12f, false);
            AnimationClip closingClip = CreateClip($"{ClipsFolder}/Chest_Closing.anim", new[] { openSprite, closedSprite }, 12f, false);

            BuildController(closedClip, openingClip, openClip, closingClip);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sukiboys] Chest sprites sliced (21x18 Point, PPU 16) and open/close Animator built at " + ControllerAssetPath);
        }

        public static void LoadChestSprites(out Sprite closed, out Sprite open)
        {
            closed = null;
            open = null;
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(SourceChestPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp)
                {
                    if (sp.name == "Chest_Closed") closed = sp;
                    else if (sp.name == "Chest_Open") open = sp;
                }
            }
        }

        public static RuntimeAnimatorController LoadChestController()
        {
            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerAssetPath);
        }

        private static AnimationClip CreateClip(string path, Sprite[] frames, float frameRate, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            bool created = clip == null;
            if (created)
            {
                clip = new AnimationClip();
            }
            else
            {
                clip.ClearCurves();
            }

            clip.frameRate = frameRate;

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / frameRate,
                    value = frames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (created) AssetDatabase.CreateAsset(clip, path);
            else EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void BuildController(AnimationClip closed, AnimationClip opening, AnimationClip open, AnimationClip closing)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerAssetPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerAssetPath);
            controller.AddParameter("IsOpen", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState closedState = sm.AddState("Closed");
            closedState.motion = closed;

            AnimatorState openingState = sm.AddState("Opening");
            openingState.motion = opening;

            AnimatorState openState = sm.AddState("Open");
            openState.motion = open;

            AnimatorState closingState = sm.AddState("Closing");
            closingState.motion = closing;

            sm.defaultState = closedState;

            AnimatorStateTransition toOpening = closedState.AddTransition(openingState);
            toOpening.hasExitTime = false;
            toOpening.duration = 0f;
            toOpening.AddCondition(AnimatorConditionMode.If, 0f, "IsOpen");

            AnimatorStateTransition toOpen = openingState.AddTransition(openState);
            toOpen.hasExitTime = true;
            toOpen.exitTime = 1f;
            toOpen.duration = 0f;

            AnimatorStateTransition toClosing = openState.AddTransition(closingState);
            toClosing.hasExitTime = false;
            toClosing.duration = 0f;
            toClosing.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsOpen");

            AnimatorStateTransition toClosed = closingState.AddTransition(closedState);
            toClosed.hasExitTime = true;
            toClosed.exitTime = 1f;
            toClosed.duration = 0f;

            EditorUtility.SetDirty(controller);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
