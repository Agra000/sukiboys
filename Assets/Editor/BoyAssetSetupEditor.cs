using System.Collections.Generic;
using System.Linq;
using Sukiboys.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Slices 16x16 4-directional character sprite sheets (Boy + all Bot skins)
    /// and builds AnimationClips + AnimatorControllers in Assets/Resources/Characters/<Name>/.
    /// </summary>
    [InitializeOnLoad]
    public static class BoyAssetSetupEditor
    {
        public const string BoyAnimFolder = ProjectPaths.CharactersArtRoot + "/Boy/SeparateAnim";
        public const string ClipsFolder = ProjectPaths.CharacterAnimationsRoot + "/Boy";
        public const string ControllerResourcesFolder = ProjectPaths.CharacterResourcesRoot + "/Boy";
        public const string ControllerAssetPath = ControllerResourcesFolder + "/BoyAnimatorController.controller";

        private const string AutoSetupSessionKey = "Sukiboys_AutoSetupAllCharacterSkins_v3";
        private static readonly string[] Directions = { "Down", "Up", "Left", "Right" };
        private static readonly Vector2 CharacterPivot = new Vector2(0.5f, 0.12f);

        static BoyAssetSetupEditor()
        {
            EditorApplication.delayCall += EnsureMissingBotControllersOnEditorLoad;
        }

        private static void EnsureMissingBotControllersOnEditorLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }
            if (SessionState.GetBool(AutoSetupSessionKey, false))
            {
                return;
            }

            bool anyMissing = LoadCharacterController(CharacterSkinCatalog.PlayerSkinName) == null;
            if (!anyMissing)
            {
                for (int i = 0; i < CharacterSkinCatalog.BotSkinNames.Length; i++)
                {
                    if (LoadCharacterController(CharacterSkinCatalog.BotSkinNames[i]) == null)
                    {
                        anyMissing = true;
                        break;
                    }
                }
            }

            if (!anyMissing)
            {
                return;
            }

            SessionState.SetBool(AutoSetupSessionKey, true);
            Debug.Log($"[Sukiboys] Missing character AnimatorControllers detected. Auto-generating Boy + {CharacterSkinCatalog.BotCount} Bot skins...");
            SetupAllCharacterSpritesAndAnimators();
        }

        [MenuItem("Sukiboys/2. Setup Boy Sprites & Animator")]
        public static void SetupBoySpritesAndAnimator()
        {
            SetupCharacterSpritesAndAnimator(CharacterSkinCatalog.PlayerSkinName);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Sukiboys/Setup All Character Skins & Animators (Boy + All Bots)")]
        public static void SetupAllCharacterSpritesAndAnimators()
        {
            int succeeded = 0;

            if (SetupCharacterSpritesAndAnimator(CharacterSkinCatalog.PlayerSkinName))
            {
                succeeded++;
            }

            for (int i = 0; i < CharacterSkinCatalog.BotSkinNames.Length; i++)
            {
                if (SetupCharacterSpritesAndAnimator(CharacterSkinCatalog.BotSkinNames[i]))
                {
                    succeeded++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int total = 1 + CharacterSkinCatalog.BotSkinNames.Length;
            Debug.Log($"[Sukiboys] Finished setting up character skins & animators: {succeeded}/{total} ready.");
        }

        public static bool SetupCharacterSpritesAndAnimator(string characterName)
        {
            if (string.IsNullOrEmpty(characterName))
            {
                return false;
            }

            string animFolder = $"{ProjectPaths.CharactersArtRoot}/{characterName}/SeparateAnim";
            string clipsFolder = $"{ProjectPaths.CharacterAnimationsRoot}/{characterName}";
            string controllerFolder = $"{ProjectPaths.CharacterResourcesRoot}/{characterName}";
            string controllerPath = $"{controllerFolder}/{characterName}AnimatorController.controller";

            if (!AssetDatabase.IsValidFolder(animFolder))
            {
                Debug.LogError($"[Sukiboys] Character SeparateAnim folder not found at {animFolder}.");
                return false;
            }

            SliceCharacterSheets(animFolder);
            ProjectPaths.EnsureFolder(clipsFolder);
            ProjectPaths.EnsureFolder(controllerFolder);

            Dictionary<string, Sprite> idleSprites = LoadSpritesByName(animFolder + "/Idle.png");
            Dictionary<string, Sprite> walkSprites = LoadSpritesByName(animFolder + "/Walk.png");
            Dictionary<string, Sprite> attackSprites = LoadSpritesByName(animFolder + "/Attack.png");
            Sprite deadSprite = AssetDatabase.LoadAssetAtPath<Sprite>(animFolder + "/Dead.png");

            if (idleSprites.Count < 4 || walkSprites.Count < 16)
            {
                Debug.LogError($"[Sukiboys] Expected 4 Idle and 16 Walk sprites for {characterName}, found Idle={idleSprites.Count}, Walk={walkSprites.Count}.");
                return false;
            }

            Dictionary<string, AnimationClip> idleClips = new Dictionary<string, AnimationClip>();
            Dictionary<string, AnimationClip> walkClips = new Dictionary<string, AnimationClip>();
            Dictionary<string, AnimationClip> attackClips = new Dictionary<string, AnimationClip>();

            foreach (string dir in Directions)
            {
                idleClips[dir] = CreateSpriteClip(
                    $"{clipsFolder}/{characterName}_Idle_{dir}.anim",
                    new[] { idleSprites[$"Idle_{dir}"] },
                    4f,
                    true
                );

                Sprite[] walkFrames =
                {
                    walkSprites[$"Walk_{dir}_0"],
                    walkSprites[$"Walk_{dir}_1"],
                    walkSprites[$"Walk_{dir}_2"],
                    walkSprites[$"Walk_{dir}_3"]
                };
                walkClips[dir] = CreateSpriteClip(
                    $"{clipsFolder}/{characterName}_Walk_{dir}.anim",
                    walkFrames,
                    8f,
                    true
                );

                if (attackSprites.TryGetValue($"Attack_{dir}", out Sprite atkSprite))
                {
                    attackClips[dir] = CreateSpriteClip(
                        $"{clipsFolder}/{characterName}_Attack_{dir}.anim",
                        new[] { atkSprite, idleSprites[$"Idle_{dir}"] },
                        10f,
                        false
                    );
                }
            }

            AnimationClip deadClip = null;
            if (deadSprite != null)
            {
                deadClip = CreateSpriteClip($"{clipsFolder}/{characterName}_Dead.anim", new[] { deadSprite }, 2f, false);
            }

            BuildAnimatorController(controllerPath, idleClips, walkClips, attackClips, deadClip);
            Debug.Log($"[Sukiboys] {characterName} sprites sliced (16x16 Point, PPU 16) and AnimatorController built at {controllerPath}");
            return true;
        }

        public static Sprite LoadDefaultIdleSprite(string characterName = CharacterSkinCatalog.PlayerSkinName)
        {
            string animFolder = $"{ProjectPaths.CharactersArtRoot}/{characterName}/SeparateAnim";
            Dictionary<string, Sprite> idleSprites = LoadSpritesByName(animFolder + "/Idle.png");
            if (idleSprites.TryGetValue("Idle_Down", out Sprite down))
            {
                return down;
            }
            return idleSprites.Values.FirstOrDefault();
        }

        public static RuntimeAnimatorController LoadBoyController()
        {
            return LoadCharacterController(CharacterSkinCatalog.PlayerSkinName);
        }

        public static RuntimeAnimatorController LoadCharacterController(string characterName)
        {
            string path = $"{ProjectPaths.CharacterResourcesRoot}/{characterName}/{characterName}AnimatorController.controller";
            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
        }

        private static void SliceCharacterSheets(string animFolder)
        {
            SliceStrip4Directions(animFolder + "/Idle.png", "Idle");
            SliceStrip4Directions(animFolder + "/Attack.png", "Attack");
            SliceStrip4Directions(animFolder + "/Jump.png", "Jump");
            SliceWalkGrid(animFolder + "/Walk.png");
            ConfigureSingleSprite(animFolder + "/Dead.png");
            ConfigureSingleSprite(animFolder + "/Item.png");
            ConfigureSingleSprite(animFolder + "/Special1.png");
            ConfigureSingleSprite(animFolder + "/Special2.png");
        }

        private static void SliceStrip4Directions(string path, string prefix)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            ConfigureCommonImporter(importer, SpriteImportMode.Multiple);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(4);
            for (int col = 0; col < 4; col++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{Directions[col]}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(col * 16f, 0f, 16f, 16f),
                    alignment = SpriteAlignment.Custom,
                    pivot = CharacterPivot
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void SliceWalkGrid(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            ConfigureCommonImporter(importer, SpriteImportMode.Multiple);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(16);
            // Walk.png is 64x64: 4 columns (Down, Up, Left, Right) x 4 rows (top-to-bottom).
            for (int col = 0; col < 4; col++)
            {
                for (int row = 0; row < 4; row++)
                {
                    float yBottom = (3 - row) * 16f;
                    rects.Add(new SpriteRect
                    {
                        name = $"Walk_{Directions[col]}_{row}",
                        spriteID = GUID.Generate(),
                        rect = new Rect(col * 16f, yBottom, 16f, 16f),
                        alignment = SpriteAlignment.Custom,
                        pivot = CharacterPivot
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void ConfigureSingleSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            ConfigureCommonImporter(importer, SpriteImportMode.Single);
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = CharacterPivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void ConfigureCommonImporter(TextureImporter importer, SpriteImportMode mode)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string assetPath)
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sprite)
                {
                    map[sprite.name] = sprite;
                }
            }
            return map;
        }

        private static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float frameRate, bool loop)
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

            if (created)
            {
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }

            return clip;
        }

        private static void BuildAnimatorController(
            string controllerPath,
            Dictionary<string, AnimationClip> idleClips,
            Dictionary<string, AnimationClip> walkClips,
            Dictionary<string, AnimationClip> attackClips,
            AnimationClip deadClip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "AnimSpeed",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = CreateDirectionalBlendState(controller, sm, "Idle", idleClips, false);
            AnimatorState walkState = CreateDirectionalBlendState(controller, sm, "Walk", walkClips, true);
            sm.defaultState = idleState;

            AnimatorStateTransition idleToWalk = idleState.AddTransition(walkState);
            idleToWalk.hasExitTime = false;
            idleToWalk.duration = 0f;
            idleToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition walkToIdle = walkState.AddTransition(idleState);
            walkToIdle.hasExitTime = false;
            walkToIdle.duration = 0f;
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            if (attackClips.Count == 4)
            {
                AnimatorState attackState = CreateDirectionalBlendState(controller, sm, "Attack", attackClips, false);

                AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
                anyToAttack.hasExitTime = false;
                anyToAttack.duration = 0f;
                anyToAttack.canTransitionToSelf = false;
                anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                anyToAttack.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");

                AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
                attackToIdle.hasExitTime = true;
                attackToIdle.exitTime = 1f;
                attackToIdle.duration = 0f;
            }

            if (deadClip != null)
            {
                AnimatorState deadState = sm.AddState("Dead");
                deadState.motion = deadClip;
                deadState.writeDefaultValues = false;

                AnimatorStateTransition anyToDead = sm.AddAnyStateTransition(deadState);
                anyToDead.hasExitTime = false;
                anyToDead.duration = 0f;
                anyToDead.canTransitionToSelf = false;
                anyToDead.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

                // Allow respawning bots to transition cleanly back to Idle when revived.
                AnimatorStateTransition deadToIdle = deadState.AddTransition(idleState);
                deadToIdle.hasExitTime = false;
                deadToIdle.duration = 0f;
                deadToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsDead");
            }

            EditorUtility.SetDirty(controller);
        }

        private static AnimatorState CreateDirectionalBlendState(
            AnimatorController controller,
            AnimatorStateMachine sm,
            string stateName,
            Dictionary<string, AnimationClip> clips,
            bool useAnimSpeed)
        {
            BlendTree tree = new BlendTree
            {
                name = stateName + "BlendTree",
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = "MoveX",
                blendParameterY = "MoveY"
            };

            AssetDatabase.AddObjectToAsset(tree, controller);

            tree.AddChild(clips["Down"], new Vector2(0f, -1f));
            tree.AddChild(clips["Up"], new Vector2(0f, 1f));
            tree.AddChild(clips["Left"], new Vector2(-1f, 0f));
            tree.AddChild(clips["Right"], new Vector2(1f, 0f));

            AnimatorState state = sm.AddState(stateName);
            state.motion = tree;
            state.writeDefaultValues = false;
            if (useAnimSpeed)
            {
                state.speedParameterActive = true;
                state.speedParameter = "AnimSpeed";
            }
            return state;
        }
    }
}
