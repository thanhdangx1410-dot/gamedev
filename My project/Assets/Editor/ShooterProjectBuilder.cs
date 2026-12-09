using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using ShooterGame;

namespace ShooterGameEditor
{
    public static class ShooterProjectBuilder
    {
        private const string ResourcesRoot = "Assets/Resources/Shooter";
        private const string ShopIconsRoot = "Assets/Resources/ShopIcons";

        [MenuItem("Tools/Shooter/Build Complete Shooter Project")]
        public static void BuildAll()
        {
            EnsureFolders();
            CopyCustomAudioToResources();
            ConvertMaterialsToURP();
            BuildAnimatorControllers();
            BuildPrefabs();
            GenerateShopIcons();
            BuildMainMenuScene();
            BuildGameMapScene();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ShooterProjectBuilder] Build Complete Shooter Project finished successfully.");
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets/Resources");
            CreateFolderIfMissing("Assets/Resources/Shooter");
            CreateFolderIfMissing("Assets/Resources/Shooter/Characters");
            CreateFolderIfMissing("Assets/Resources/Shooter/Weapons");
            CreateFolderIfMissing("Assets/Resources/Shooter/Enemies");
            CreateFolderIfMissing("Assets/Resources/Shooter/VFX");
            CreateFolderIfMissing("Assets/Resources/ShopIcons");
            CreateFolderIfMissing("Assets/Resources/Audio");
            CreateFolderIfMissing("Assets/Audio");
            CreateFolderIfMissing("Assets/Scenes");
        }

        private static void CopyCustomAudioToResources()
        {
            if (!Directory.Exists("Assets/Audio")) return;
            string[] files = Directory.GetFiles("Assets/Audio");
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i];
                if (f.EndsWith(".meta")) continue;
                string name = Path.GetFileName(f);
                if (name.StartsWith("MenuMusic") || name.StartsWith("BattleMusic"))
                {
                    File.Copy(f, "Assets/Resources/Audio/" + name, true);
                }
            }
        }

        private static void CreateFolderIfMissing(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        [MenuItem("Tools/Shooter/1. Convert Assets Materials to URP")]
        public static void ConvertMaterialsToURP()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpParticlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpLit == null)
            {
                Debug.LogWarning("[ShooterProjectBuilder] Universal Render Pipeline/Lit shader not found.");
                return;
            }

            string[] folders =
            {
                "Assets/Mini Nature Pack",
                "Assets/Low Poly Weapons VOL.1",
                "Assets/Low Poly Weapon Series V 1",
                "Assets/npc_casual_set_00",
                "Assets/MONS 6",
                "Assets/MonsterMutant 7",
                "Assets/MONSTER X",
                "Assets/Rocks and Vegetation Pack",
                "Assets/JMO Assets/WarFX"
            };

            HashSet<Material> uniqueMaterials = new HashSet<Material>();

            string[] matGuids = AssetDatabase.FindAssets("t:Material", folders);
            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) uniqueMaterials.Add(mat);
            }

            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Mini Nature Pack", "Assets/Rocks and Vegetation Pack" });
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (int j = 0; j < subAssets.Length; j++)
                {
                    if (subAssets[j] is Material subMat)
                    {
                        uniqueMaterials.Add(subMat);
                    }
                }
            }

            int converted = 0;
            Texture2D rockDiffuse = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Rocks and Vegetation Pack/Textures/Rock_DIFFUSE.tif");
            Texture2D rockNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Rocks and Vegetation Pack/Textures/Rock_NORMAL.tif");

            foreach (Material mat in uniqueMaterials)
            {
                if (mat == null || mat.shader == null) continue;

                string shaderName = mat.shader.name;
                string matPath = AssetDatabase.GetAssetPath(mat);
                string matLower = (mat.name + " " + matPath).ToLowerInvariant();

                if (matLower.Contains("rocks and vegetation pack") && matLower.Contains("rock"))
                {
                    if (!shaderName.Contains("Universal Render Pipeline")) mat.shader = urpLit;
                    if (rockDiffuse != null && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null)
                    {
                        mat.SetTexture("_BaseMap", rockDiffuse);
                    }
                    if (rockNormal != null && mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") == null)
                    {
                        mat.SetTexture("_BumpMap", rockNormal);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.72f, 0.72f, 0.74f, 1f));
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.14f);
                    EditorUtility.SetDirty(mat);
                    converted++;
                    continue;
                }

                if (shaderName.Contains("Universal Render Pipeline")) continue;

                if (matLower.Contains("warfx") && !matLower.Contains("demo") && urpParticlesUnlit != null)
                {
                    Texture pTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    if (pTex == null && mat.HasProperty("_BaseMap")) pTex = mat.GetTexture("_BaseMap");
                    Color pCol = Color.white;
                    if (mat.HasProperty("_TintColor")) pCol = mat.GetColor("_TintColor");
                    else if (mat.HasProperty("_Color")) pCol = mat.GetColor("_Color");
                    else if (mat.HasProperty("_BaseColor")) pCol = mat.GetColor("_BaseColor");

                    bool isAdditive = shaderName.ToLowerInvariant().Contains("additive") ||
                                      matLower.Contains("flame") ||
                                      matLower.Contains("muzzle") ||
                                      matLower.Contains("spark") ||
                                      matLower.Contains("flash") ||
                                      matLower.Contains("fire");

                    mat.shader = urpParticlesUnlit;
                    if (pTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", pTex);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", pCol);
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.SetInt("_ZWrite", 0);

                    if (isAdditive)
                    {
                        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                        mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    }
                    else
                    {
                        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    }
                    mat.renderQueue = 3000;
                    EditorUtility.SetDirty(mat);
                    converted++;
                    continue;
                }

                Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
                if (mainTex == null && mat.HasProperty("_MainTex")) mainTex = mat.GetTexture("_MainTex");

                Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                Color baseCol = Color.white;
                if (mat.HasProperty("_BaseColor")) baseCol = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color")) baseCol = mat.GetColor("_Color");
                if (baseCol.a < 0.05f) baseCol.a = 1f;

                bool isFoliage = matLower.Contains("leaf") ||
                                 matLower.Contains("leaves") ||
                                 matLower.Contains("bush") ||
                                 matLower.Contains("grass") ||
                                 matLower.Contains("fern") ||
                                 shaderName.Contains("Tree Creator Leaves") ||
                                 shaderName.Contains("Cutout");

                mat.shader = urpLit;

                if (mainTex != null && mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                }
                if (bumpMap != null && mat.HasProperty("_BumpMap"))
                {
                    mat.SetTexture("_BumpMap", bumpMap);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", baseCol);
                }
                if (mat.HasProperty("_Smoothness"))
                {
                    mat.SetFloat("_Smoothness", isFoliage ? 0.1f : 0.25f);
                }

                if (isFoliage)
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.38f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetFloat("_Cull", 0f);
                    mat.renderQueue = 2450;
                }

                EditorUtility.SetDirty(mat);
                converted++;
            }

            Debug.Log($"[ShooterProjectBuilder] Converted {converted} materials to URP Lit.");
        }

        [MenuItem("Tools/Shooter/2. Build Animator Controllers")]
        public static void BuildAnimatorControllers()
        {
            BuildPlayerAnimator();
            BuildMonsterAnimator(
                ResourcesRoot + "/Enemy_Mons6.controller",
                "Assets/MONS 6/FBX/IDLE.fbx",
                "Assets/MONS 6/FBX/RUN.fbx",
                "Assets/MONS 6/FBX/ATTACK.fbx",
                "Assets/MONS 6/FBX/DEATH.fbx"
            );
            BuildMonsterAnimator(
                ResourcesRoot + "/Enemy_Mutant7.controller",
                "Assets/MonsterMutant 7/Animations/MutantMonster2@idle1.fbx",
                "Assets/MonsterMutant 7/Animations/MutantMonster2@run1.fbx",
                "Assets/MonsterMutant 7/Animations/MutantMonster2@attack1.fbx",
                "Assets/MonsterMutant 7/Animations/MutantMonster2@death1.fbx"
            );
            BuildMonsterAnimator(
                ResourcesRoot + "/Enemy_MonsterX.controller",
                "Assets/MONSTER X/FBX/IDOL.FBX",
                "Assets/MONSTER X/FBX/RUN.FBX",
                "Assets/MONSTER X/FBX/ATTACK.FBX",
                "Assets/MONSTER X/FBX/DEATH.FBX"
            );
        }

        private static void BuildPlayerAnimator()
        {
            string ctrlPath = ResourcesRoot + "/PlayerShooterController.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("WeaponType", AnimatorControllerParameterType.Int);
            controller.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@MilitaryIdle01.fbx", true);
            if (idleClip == null) idleClip = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx", true);

            AnimationClip runFwd = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx", true);
            AnimationClip runBack = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Backward.fbx", true);
            AnimationClip runLeft = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Left.fbx", true);
            AnimationClip runRight = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Right.fbx", true);
            AnimationClip runFL = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_ForwardLeft.fbx", true);
            AnimationClip runFR = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_ForwardRight.fbx", true);
            AnimationClip runBL = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_BackwardLeft.fbx", true);
            AnimationClip runBR = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_BackwardRight.fbx", true);

            AnimationClip jumpClip = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Jump/HumanM@Jump01.fbx", false);
            AnimationClip aimRifle = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/AssaultRifle/HumanM@AssaultRifle_Aim01.fbx", true);
            AnimationClip shootRifle = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/AssaultRifle/HumanM@AssaultRifle_Aim01_Shoot01.fbx", false);
            AnimationClip aimDual = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Gun/HumanM@DualGun_Aim01.fbx", true);
            AnimationClip shootDual = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Gun/HumanM@DualGun_Aim01_Shoot01.fbx", false);
            if (aimDual == null) aimDual = aimRifle;
            if (shootDual == null) shootDual = shootRifle;
            AnimationClip deathClip = LoadFirstClip("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Death01.fbx", false);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState locoState = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
            blendTree.blendType = BlendTreeType.FreeformDirectional2D;
            blendTree.blendParameter = "MoveX";
            blendTree.blendParameterY = "MoveY";
            if (idleClip != null) blendTree.AddChild(idleClip, Vector2.zero);
            if (runFwd != null) blendTree.AddChild(runFwd, new Vector2(0f, 1f));
            if (runBack != null) blendTree.AddChild(runBack, new Vector2(0f, -1f));
            if (runLeft != null) blendTree.AddChild(runLeft, new Vector2(-1f, 0f));
            if (runRight != null) blendTree.AddChild(runRight, new Vector2(1f, 0f));
            if (runFL != null) blendTree.AddChild(runFL, new Vector2(-0.7f, 0.7f));
            if (runFR != null) blendTree.AddChild(runFR, new Vector2(0.7f, 0.7f));
            if (runBL != null) blendTree.AddChild(runBL, new Vector2(-0.7f, -0.7f));
            if (runBR != null) blendTree.AddChild(runBR, new Vector2(0.7f, -0.7f));
            sm.defaultState = locoState;

            AnimatorState jumpState = sm.AddState("Jump");
            jumpState.motion = jumpClip != null ? jumpClip : idleClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            AnimatorStateTransition tToJump = locoState.AddTransition(jumpState);
            tToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            tToJump.hasExitTime = false;
            tToJump.duration = 0.08f;

            AnimatorStateTransition tFromJump = jumpState.AddTransition(locoState);
            tFromJump.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            tFromJump.hasExitTime = false;
            tFromJump.duration = 0.1f;

            AnimatorStateTransition tAnyDeath = sm.AddAnyStateTransition(deathState);
            tAnyDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");
            tAnyDeath.hasExitTime = false;
            tAnyDeath.duration = 0.08f;

            AvatarMask upperMask = new AvatarMask();
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, false);
            upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, false);
            AssetDatabase.CreateAsset(upperMask, ResourcesRoot + "/UpperBodyMask.mask");

            AnimatorControllerLayer upperLayer = new AnimatorControllerLayer
            {
                name = "UpperBody",
                defaultWeight = 1f,
                avatarMask = upperMask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = new AnimatorStateMachine { name = "UpperBodySM", hideFlags = HideFlags.HideInHierarchy }
            };
            AssetDatabase.AddObjectToAsset(upperLayer.stateMachine, controller);
            controller.AddLayer(upperLayer);

            AnimatorState aimRifleState = upperLayer.stateMachine.AddState("AimRifle");
            aimRifleState.motion = aimRifle != null ? aimRifle : idleClip;

            AnimatorState aimDualState = upperLayer.stateMachine.AddState("AimDual");
            aimDualState.motion = aimDual != null ? aimDual : aimRifleState.motion;
            upperLayer.stateMachine.defaultState = aimRifleState;

            AnimatorStateTransition tToDual = aimRifleState.AddTransition(aimDualState);
            tToDual.AddCondition(AnimatorConditionMode.Equals, 0, "WeaponType");
            tToDual.hasExitTime = false;
            tToDual.duration = 0.05f;

            AnimatorStateTransition tToRifle = aimDualState.AddTransition(aimRifleState);
            tToRifle.AddCondition(AnimatorConditionMode.NotEqual, 0, "WeaponType");
            tToRifle.hasExitTime = false;
            tToRifle.duration = 0.05f;

            AnimatorState shootRifleState = upperLayer.stateMachine.AddState("ShootRifle");
            shootRifleState.motion = shootRifle != null ? shootRifle : aimRifleState.motion;

            AnimatorState shootDualState = upperLayer.stateMachine.AddState("ShootDual");
            shootDualState.motion = shootDual != null ? shootDual : shootRifleState.motion;

            AnimatorStateTransition tAnyShootRifle = upperLayer.stateMachine.AddAnyStateTransition(shootRifleState);
            tAnyShootRifle.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
            tAnyShootRifle.AddCondition(AnimatorConditionMode.NotEqual, 0, "WeaponType");
            tAnyShootRifle.hasExitTime = false;
            tAnyShootRifle.duration = 0.04f;

            AnimatorStateTransition tAnyShootDual = upperLayer.stateMachine.AddAnyStateTransition(shootDualState);
            tAnyShootDual.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");
            tAnyShootDual.AddCondition(AnimatorConditionMode.Equals, 0, "WeaponType");
            tAnyShootDual.hasExitTime = false;
            tAnyShootDual.duration = 0.04f;

            AnimatorStateTransition tShootRifleBack = shootRifleState.AddTransition(aimRifleState);
            tShootRifleBack.hasExitTime = true;
            tShootRifleBack.exitTime = 0.85f;
            tShootRifleBack.duration = 0.08f;

            AnimatorStateTransition tShootDualBack = shootDualState.AddTransition(aimDualState);
            tShootDualBack.hasExitTime = true;
            tShootDualBack.exitTime = 0.85f;
            tShootDualBack.duration = 0.08f;

            EditorUtility.SetDirty(controller);
        }

        private static void BuildMonsterAnimator(string ctrlPath, string idleFbx, string runFbx, string attackFbx, string deathFbx)
        {
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = LoadFirstClip(idleFbx, true);
            AnimationClip runClip = LoadFirstClip(runFbx, true);
            AnimationClip attackClip = LoadFirstClip(attackFbx, false);
            AnimationClip deathClip = LoadFirstClip(deathFbx, false);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            AnimatorStateTransition tIdleToRun = idleState.AddTransition(runState);
            tIdleToRun.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
            tIdleToRun.hasExitTime = false;
            tIdleToRun.duration = 0.1f;

            AnimatorStateTransition tRunToIdle = runState.AddTransition(idleState);
            tRunToIdle.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed");
            tRunToIdle.hasExitTime = false;
            tRunToIdle.duration = 0.1f;

            AnimatorStateTransition tAnyAttack = sm.AddAnyStateTransition(attackState);
            tAnyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            tAnyAttack.hasExitTime = false;
            tAnyAttack.duration = 0.08f;

            AnimatorStateTransition tAttackToIdle = attackState.AddTransition(idleState);
            tAttackToIdle.hasExitTime = true;
            tAttackToIdle.exitTime = 0.9f;
            tAttackToIdle.duration = 0.1f;

            AnimatorStateTransition tAnyDeath = sm.AddAnyStateTransition(deathState);
            tAnyDeath.AddCondition(AnimatorConditionMode.If, 0f, "Death");
            tAnyDeath.hasExitTime = false;
            tAnyDeath.duration = 0.08f;

            EditorUtility.SetDirty(controller);
        }

        private static AnimationClip LoadFirstClip(string fbxPath, bool shouldLoop)
        {
            if (string.IsNullOrEmpty(fbxPath) || !File.Exists(fbxPath)) return null;

            if (shouldLoop)
            {
                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer != null && importer.clipAnimations != null && importer.clipAnimations.Length > 0)
                {
                    bool changed = false;
                    ModelImporterClipAnimation[] clips = importer.clipAnimations;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (!clips[i].loopTime)
                        {
                            clips[i].loopTime = true;
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        importer.clipAnimations = clips;
                        importer.SaveAndReimport();
                    }
                }
            }

            UnityEngine.Object[] objs = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < objs.Length; i++)
            {
                if (objs[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        [MenuItem("Tools/Shooter/3. Build Shooter Prefabs")]
        public static void BuildPrefabs()
        {
            string[] charSources =
            {
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_01m_01.prefab",
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_01f_01.prefab",
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_02m_01.prefab",
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_02f_01.prefab",
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_01m_02.prefab",
                "Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_01f_02.prefab"
            };
            for (int i = 0; i < charSources.Length; i++)
            {
                CopyOrCreatePrefab(charSources[i], $"{ResourcesRoot}/Characters/{Path.GetFileName(charSources[i])}");
            }

            string[] weaponSources =
            {
                "Assets/Low Poly Weapon Series V 1/Prefabs/New/Weapons/Weapon_PreSet/Pistol_R_PreSet.prefab",
                "Assets/Low Poly Weapon Series V 1/Prefabs/New/Weapons/Weapon_PreSet/AR_W_PreSet.prefab",
                "Assets/Low Poly Weapon Series V 1/Prefabs/New/Weapons/Weapon_PreSet/AR_X_PreSet.prefab",
                "Assets/Low Poly Weapon Series V 1/Prefabs/New/Weapons/Weapon_PreSet/ShotGun_P_PreSet.prefab",
                "Assets/Low Poly Weapon Series V 1/Prefabs/New/Weapons/Weapon_PreSet/Launcher_G_PreSet.prefab"
            };
            for (int i = 0; i < weaponSources.Length; i++)
            {
                CopyOrCreatePrefab(weaponSources[i], $"{ResourcesRoot}/Weapons/{Path.GetFileName(weaponSources[i])}");
            }

            CreateBulletPrefab();
            CreateCoinPickupPrefab();

            CopyOrCreatePrefab("Assets/JMO Assets/WarFX/_Effects/MuzzleFlashes/FPS/WFX_MF FPS RIFLE1.prefab", ResourcesRoot + "/VFX/VFX_MuzzleFlash.prefab");
            CopyOrCreatePrefab("Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/WFX_BImpact SoftBody.prefab", ResourcesRoot + "/VFX/VFX_ImpactEnemy.prefab");
            CopyOrCreatePrefab("Assets/JMO Assets/WarFX/_Effects/Bullet Impacts/WFX_BImpact Concrete.prefab", ResourcesRoot + "/VFX/VFX_ImpactEnv.prefab");
            CopyOrCreatePrefab("Assets/JMO Assets/WarFX/_Effects/Explosions/WFX_Explosion Small.prefab", ResourcesRoot + "/VFX/VFX_BossExplosion.prefab");

            CreateEnemyPrefab(
                "Assets/MONS 6/PREFABS/IDLE Prefab 2.prefab",
                ResourcesRoot + "/Enemy_Mons6.controller",
                ResourcesRoot + "/Enemies/Enemy_Mons6.prefab",
                1.0f, 1.8f, 0.5f, 3.8f
            );
            CreateEnemyPrefab(
                "Assets/MonsterMutant 7/Prefab/Base mesh MonsterMutant7 skin1.prefab",
                ResourcesRoot + "/Enemy_Mutant7.controller",
                ResourcesRoot + "/Enemies/Enemy_Mutant7.prefab",
                1.05f, 2.2f, 0.65f, 3.5f
            );
            CreateEnemyPrefab(
                "Assets/MONSTER X/PREFABS/IDOL Prefab.prefab",
                ResourcesRoot + "/Enemy_MonsterX.controller",
                ResourcesRoot + "/Enemies/Enemy_MonsterX.prefab",
                1.25f, 2.8f, 0.85f, 3.0f
            );
        }

        private static void CopyOrCreatePrefab(string sourcePath, string destPath)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (src == null)
            {
                Debug.LogWarning($"[ShooterProjectBuilder] Missing source prefab: {sourcePath}");
                return;
            }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.SaveAsPrefabAsset(inst, destPath);
            UnityEngine.Object.DestroyImmediate(inst);
        }

        private static void CreateBulletPrefab()
        {
            GameObject bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bullet.name = "Bullet";
            bullet.transform.localScale = new Vector3(0.14f, 0.14f, 0.45f);

            SphereCollider col = bullet.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.7f;

            Renderer r = bullet.GetComponent<Renderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(s);
            mat.color = new Color(1f, 0.82f, 0.2f, 1f);
            AssetDatabase.CreateAsset(mat, ResourcesRoot + "/BulletMat.mat");
            r.sharedMaterial = mat;

            TrailRenderer trail = bullet.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = 0.08f;
            trail.endWidth = 0.01f;
            trail.sharedMaterial = mat;

            bullet.AddComponent<BulletProjectile>();

            PrefabUtility.SaveAsPrefabAsset(bullet, ResourcesRoot + "/Bullet.prefab");
            UnityEngine.Object.DestroyImmediate(bullet);
        }

        private static void CreateCoinPickupPrefab()
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin 1.prefab");
            GameObject coinObj = src != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(src)
                : GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            coinObj.name = "CoinPickup";

            MonoBehaviour[] oldScripts = coinObj.GetComponents<MonoBehaviour>();
            for (int i = 0; i < oldScripts.Length; i++)
            {
                if (oldScripts[i] != null && oldScripts[i].GetType().Name == "Coin")
                {
                    UnityEngine.Object.DestroyImmediate(oldScripts[i]);
                }
            }

            SphereCollider trigger = coinObj.GetComponent<SphereCollider>();
            if (trigger == null) trigger = coinObj.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;

            if (coinObj.GetComponent<LootCoin>() == null)
            {
                coinObj.AddComponent<LootCoin>();
            }

            PrefabUtility.SaveAsPrefabAsset(coinObj, ResourcesRoot + "/CoinPickup.prefab");
            UnityEngine.Object.DestroyImmediate(coinObj);
        }

        private static void CreateEnemyPrefab(string sourcePath, string controllerPath, string destPath, float scale, float height, float radius, float baseSpeed)
        {
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (src == null)
            {
                Debug.LogWarning($"[ShooterProjectBuilder] Missing enemy source: {sourcePath}");
                return;
            }

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(destPath));
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(src);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * scale;

            Animator anim = visual.GetComponentInChildren<Animator>();
            if (anim == null) anim = visual.AddComponent<Animator>();
            anim.applyRootMotion = false;
            RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.height = height;
            col.radius = radius;
            col.center = new Vector3(0f, height * 0.5f, 0f);

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.speed = baseSpeed;
            agent.radius = radius;
            agent.height = height;
            agent.angularSpeed = 360f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 1.6f;

            root.AddComponent<EnemyHealth>();
            root.AddComponent<EnemyAI>();

            PrefabUtility.SaveAsPrefabAsset(root, destPath);
            UnityEngine.Object.DestroyImmediate(root);
        }

        [MenuItem("Tools/Shooter/Generate Shop Icons")]
        public static void GenerateShopIcons()
        {
            CreateFolderIfMissing("Assets/Resources");
            CreateFolderIfMissing(ShopIconsRoot);

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            GameObject camGo = new GameObject("IconPreviewCam", typeof(Camera));
            EditorSceneManager.MoveGameObjectToScene(camGo, previewScene);
            Camera cam = camGo.GetComponent<Camera>();
            cam.scene = previewScene;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.orthographic = false;
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;

            GameObject lightGo = new GameObject("IconPreviewLight", typeof(Light));
            EditorSceneManager.MoveGameObjectToScene(lightGo, previewScene);
            Light keyLight = lightGo.GetComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.6f;
            keyLight.color = Color.white;
            lightGo.transform.rotation = Quaternion.Euler(28f, -145f, 0f);

            RenderTexture rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            for (int i = 0; i < GameDataManager.Weapons.Length; i++)
            {
                WeaponInfo w = GameDataManager.Weapons[i];
                GameObject prefab = Resources.Load<GameObject>(w.resourcePath);
                if (prefab != null)
                {
                    RenderPrefabIcon(prefab, previewScene, cam, rt, $"{ShopIconsRoot}/{w.id}.png", true);
                }
            }

            for (int i = 0; i < GameDataManager.Characters.Length; i++)
            {
                ShooterGame.CharacterInfo c = GameDataManager.Characters[i];
                GameObject prefab = Resources.Load<GameObject>(c.resourcePath);
                if (prefab != null)
                {
                    RenderPrefabIcon(prefab, previewScene, cam, rt, $"{ShopIconsRoot}/{c.id}.png", false);
                }
            }

            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            EditorSceneManager.ClosePreviewScene(previewScene);

            CreateAuraCircleIcon($"{ShopIconsRoot}/aura_circle.png");

            AssetDatabase.Refresh();

            string[] iconGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ShopIconsRoot });
            for (int i = 0; i < iconGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(iconGuids[i]);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.alphaIsTransparency = true;
                    imp.SaveAndReimport();
                }
            }

            Debug.Log("[ShooterProjectBuilder] Generated Shop Icons in Assets/Resources/ShopIcons.");
        }

        private static void RenderPrefabIcon(GameObject prefab, Scene previewScene, Camera cam, RenderTexture rt, string outputPngPath, bool isWeapon)
        {
            GameObject inst = UnityEngine.Object.Instantiate(prefab);
            EditorSceneManager.MoveGameObjectToScene(inst, previewScene);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = isWeapon ? Quaternion.Euler(10f, 38f, -12f) : Quaternion.Euler(0f, 165f, 0f);

            Renderer[] renderers = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds(Vector3.zero, Vector3.one * 0.5f);
            if (renderers.Length > 0)
            {
                b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            }

            Vector3 focus = b.center;
            float radius = Mathf.Max(0.15f, b.extents.magnitude);
            float dist = (radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * (isWeapon ? 0.78f : 0.85f);
            if (!isWeapon)
            {
                focus = new Vector3(b.center.x, b.min.y + b.size.y * 0.55f, b.center.z);
            }

            cam.transform.position = focus + new Vector3(0f, b.size.y * 0.08f, -dist);
            cam.transform.LookAt(focus);
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            File.WriteAllBytes(outputPngPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(inst);
        }

        private static void CreateAuraCircleIcon(string outputPngPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float outerR = size * 0.44f;
            float innerR = size * 0.30f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = 0f;
                    if (d <= outerR)
                    {
                        float edge = Mathf.Clamp01((outerR - d) / 3f);
                        alpha = d >= innerR ? 0.95f * edge : 0.42f * edge;
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(outputPngPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        [MenuItem("Tools/Shooter/4. Build MainMenu Scene")]
        public static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 1f);
            }

            CreateEventSystem();

            GameObject dataGo = new GameObject("GameDataManager");
            dataGo.AddComponent<GameDataManager>();

            GameObject settingsMgrGo = new GameObject("GameSettingsManager");
            settingsMgrGo.AddComponent<GameSettingsManager>();

            GameObject canvasGo = CreateCanvas("MainMenuCanvas");
            MainMenuUI menuUI = canvasGo.AddComponent<MainMenuUI>();

            GameObject menuPanel = CreatePanel(canvasGo.transform, "MainMenuPanel", new Color(0.02f, 0.03f, 0.05f, 1f));
            SetupMainMenuVideoBackground(menuPanel.transform);

            GameObject darkOverlay = CreatePanel(menuPanel.transform, "DarkOverlay", new Color(0f, 0f, 0f, 0.42f));
            darkOverlay.GetComponent<Image>().raycastTarget = false;

            TMP_Text title = CreateTMPText(menuPanel.transform, "Title", "GHOST SURVIVOR", 68, FontStyles.Bold, new Color(0.86f, 0.89f, 0.93f, 1f));
            RectTransform titleRt = title.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.80f);
            titleRt.anchorMax = new Vector2(0.5f, 0.80f);
            titleRt.sizeDelta = new Vector2(960f, 95f);
            title.alignment = TextAlignmentOptions.Center;

            TMP_Text subtitle = CreateTMPText(menuPanel.transform, "Subtitle", "TACTICAL MONSTER SHOOTER", 20, FontStyles.Bold, new Color(0.65f, 0.72f, 0.78f, 0.95f));
            RectTransform subRt = subtitle.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.72f);
            subRt.anchorMax = new Vector2(0.5f, 0.72f);
            subRt.sizeDelta = new Vector2(600f, 36f);
            subtitle.alignment = TextAlignmentOptions.Center;

            Button playBtn = CreateGhostMenuButton(menuPanel.transform, "PlayButton", "PLAY", new Vector2(0f, 65f));
            Button shopBtn = CreateGhostMenuButton(menuPanel.transform, "ShopButton", "SHOP", new Vector2(0f, -5f));
            Button settingsBtn = CreateGhostMenuButton(menuPanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -75f));
            Button quitBtn = CreateGhostMenuButton(menuPanel.transform, "QuitButton", "QUIT", new Vector2(0f, -145f));

            GameObject shopPanel = CreatePanel(canvasGo.transform, "ShopPanel", new Color(0.03f, 0.04f, 0.06f, 1f));
            SetupShopBackgroundImage(shopPanel.transform);

            Color accentOrange = new Color(0.91f, 0.608f, 0.176f, 1f);

            TMP_Text shopTitle = CreateTMPText(shopPanel.transform, "ShopTitle", "SHOP", 44, FontStyles.Bold, Color.white);
            RectTransform stRt = shopTitle.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.04f, 1f);
            stRt.anchorMax = new Vector2(0.04f, 1f);
            stRt.pivot = new Vector2(0f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -24f);
            stRt.sizeDelta = new Vector2(360f, 54f);

            TMP_Text coinsTxt = CreateTMPText(shopPanel.transform, "CoinsText", "Coins: 100", 30, FontStyles.Bold, accentOrange);
            RectTransform ctRt = coinsTxt.GetComponent<RectTransform>();
            ctRt.anchorMin = new Vector2(0.96f, 1f);
            ctRt.anchorMax = new Vector2(0.96f, 1f);
            ctRt.pivot = new Vector2(1f, 1f);
            ctRt.anchoredPosition = new Vector2(0f, -30f);
            ctRt.sizeDelta = new Vector2(320f, 46f);
            coinsTxt.alignment = TextAlignmentOptions.Right;

            GameObject leftCol = new GameObject("LeftSidebar", typeof(RectTransform));
            leftCol.transform.SetParent(shopPanel.transform, false);
            RectTransform leftRt = leftCol.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0.04f, 0.06f);
            leftRt.anchorMax = new Vector2(0.24f, 0.85f);
            leftRt.offsetMin = Vector2.zero;
            leftRt.offsetMax = Vector2.zero;

            Button tabWeapon = CreateShopSidebarButton(leftCol.transform, "TabWeaponButton", "VU KHI", -40f, true);
            Button tabChar = CreateShopSidebarButton(leftCol.transform, "TabCharButton", "NHAN VAT", -114f, false);
            Button tabAura = CreateShopSidebarButton(leftCol.transform, "TabAuraButton", "LOP BOC MAU", -188f, false);

            Button backBtn = CreateStyledButton(leftCol.transform, "BackButton", "BACK", new Vector2(0f, 56f), new Color(0.14f, 0.08f, 0.08f, 0.90f));
            RectTransform backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0f);
            backRt.anchorMax = new Vector2(1f, 0f);
            backRt.pivot = new Vector2(0.5f, 0f);
            backRt.anchoredPosition = new Vector2(0f, 0f);
            backRt.sizeDelta = new Vector2(0f, 54f);
            Outline backOut = backBtn.gameObject.AddComponent<Outline>();
            backOut.effectColor = new Color(0.85f, 0.25f, 0.25f, 0.85f);
            backOut.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject rightFrame = new GameObject("RightCatalogFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            rightFrame.transform.SetParent(shopPanel.transform, false);
            RectTransform rightRt = rightFrame.GetComponent<RectTransform>();
            rightRt.anchorMin = new Vector2(0.26f, 0.06f);
            rightRt.anchorMax = new Vector2(0.96f, 0.85f);
            rightRt.offsetMin = Vector2.zero;
            rightRt.offsetMax = Vector2.zero;
            rightFrame.GetComponent<Image>().color = new Color(0.043f, 0.055f, 0.078f, 0.78f);
            Outline frameOutline = rightFrame.GetComponent<Outline>();
            frameOutline.effectColor = accentOrange;
            frameOutline.effectDistance = new Vector2(2.2f, -2.2f);

            Transform itemsContainer = CreateScrollGrid(rightFrame.transform);
            SettingsPanelUI settingsPanelUI = CreateSettingsPanel(canvasGo.transform);

            SerializedObject so = new SerializedObject(menuUI);
            so.FindProperty("mainMenuPanel").objectReferenceValue = menuPanel;
            so.FindProperty("shopPanel").objectReferenceValue = shopPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanelUI;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("shopButton").objectReferenceValue = shopBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("coinsText").objectReferenceValue = coinsTxt;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.FindProperty("tabWeaponsButton").objectReferenceValue = tabWeapon;
            so.FindProperty("tabCharactersButton").objectReferenceValue = tabChar;
            so.FindProperty("tabAurasButton").objectReferenceValue = tabAura;
            so.FindProperty("itemsContainer").objectReferenceValue = itemsContainer;
            so.ApplyModifiedPropertiesWithoutUndo();

            shopPanel.SetActive(false);
            settingsPanelUI.gameObject.SetActive(false);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static Button CreateShopSidebarButton(Transform parent, string name, string label, float topY, bool active)
        {
            Color accentOrange = new Color(0.91f, 0.608f, 0.176f, 1f);
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, topY);
            rt.sizeDelta = new Vector2(0f, 56f);

            go.GetComponent<Image>().color = active
                ? new Color(accentOrange.r, accentOrange.g, accentOrange.b, 0.92f)
                : new Color(0.06f, 0.08f, 0.12f, 0.78f);

            Outline outline = go.GetComponent<Outline>();
            outline.effectColor = active ? accentOrange : new Color(1f, 1f, 1f, 0.28f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            TMP_Text txt = CreateTMPText(go.transform, "Label", label, 20, FontStyles.Bold, active ? new Color(0.05f, 0.06f, 0.08f, 1f) : Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return go.GetComponent<Button>();
        }

        private static void SetupMainMenuVideoBackground(Transform menuPanel)
        {
            VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Media/MainMenuBg.webm");
            if (clip == null) clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Media/MainMenuBg.mp4");

            RenderTexture rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            rt.name = "MainMenuVideoRT";
            AssetDatabase.CreateAsset(rt, ResourcesRoot + "/MainMenuVideoRT.renderTexture");

            GameObject rawGo = new GameObject("VideoBackgroundRaw", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter), typeof(VideoPlayer), typeof(MainMenuVideoBackground));
            rawGo.transform.SetParent(menuPanel, false);
            RectTransform rawRt = rawGo.GetComponent<RectTransform>();
            rawRt.anchorMin = Vector2.zero;
            rawRt.anchorMax = Vector2.one;
            rawRt.offsetMin = Vector2.zero;
            rawRt.offsetMax = Vector2.zero;

            RawImage raw = rawGo.GetComponent<RawImage>();
            raw.texture = rt;
            raw.color = Color.white;
            raw.raycastTarget = false;

            AspectRatioFitter fitter = rawGo.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            VideoPlayer vp = rawGo.GetComponent<VideoPlayer>();
            vp.source = VideoSource.VideoClip;
            vp.clip = clip;
            vp.playOnAwake = true;
            vp.isLooping = true;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;

            MainMenuVideoBackground bgCtrl = rawGo.GetComponent<MainMenuVideoBackground>();
            SerializedObject bgSo = new SerializedObject(bgCtrl);
            bgSo.FindProperty("videoPlayer").objectReferenceValue = vp;
            bgSo.FindProperty("targetRawImage").objectReferenceValue = raw;
            bgSo.FindProperty("aspectFitter").objectReferenceValue = fitter;
            bgSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupShopBackgroundImage(Transform shopPanel)
        {
            string shopBgPath = "Assets/Media/ShopBg.jpg";
            if (!File.Exists(shopBgPath))
            {
                shopBgPath = "Assets/Media/ShopBg.png";
            }

            if (File.Exists(shopBgPath))
            {
                TextureImporter importer = AssetImporter.GetAtPath(shopBgPath) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.SaveAndReimport();
                }

                Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(shopBgPath);
                if (bgSprite != null)
                {
                    GameObject bgGo = new GameObject("ShopBgImage", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                    bgGo.transform.SetParent(shopPanel, false);
                    RectTransform bgRt = bgGo.GetComponent<RectTransform>();
                    bgRt.anchorMin = Vector2.zero;
                    bgRt.anchorMax = Vector2.one;
                    bgRt.offsetMin = Vector2.zero;
                    bgRt.offsetMax = Vector2.zero;

                    Image bgImg = bgGo.GetComponent<Image>();
                    bgImg.sprite = bgSprite;
                    bgImg.color = Color.white;
                    bgImg.raycastTarget = false;

                    AspectRatioFitter fitter = bgGo.GetComponent<AspectRatioFitter>();
                    fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fitter.aspectRatio = bgSprite.rect.width / Mathf.Max(1f, bgSprite.rect.height);
                }
            }

            GameObject overlay = CreatePanel(shopPanel, "ShopDarkOverlay", new Color(0.02f, 0.03f, 0.05f, 0.52f));
            overlay.GetComponent<Image>().raycastTarget = false;
        }

        private static Button CreateGhostMenuButton(Transform parent, string name, string label, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(MenuButtonHoverEffect));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(300f, 58f);
            SetAnchorPos(rt, new Vector2(0.5f, 0.5f), anchoredPos);

            Image bg = go.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);

            TMP_Text txt = CreateTMPText(go.transform, "Label", label, 34, FontStyles.Bold, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            return go.GetComponent<Button>();
        }

        [MenuItem("Tools/Shooter/5. Build GameMap Scene")]
        public static void BuildGameMapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Terrain terrain = CreateMiniNatureTerrain();
            SpawnMiniNatureScenery(terrain);
            CreateMapBoundaries(new Bounds(Vector3.zero, new Vector3(184f, 20f, 184f)));
            BakeSceneNavMesh();

            Light dirLight = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (dirLight != null)
            {
                dirLight.color = new Color(0.45f, 0.56f, 0.85f, 1f);
                dirLight.intensity = 0.32f;
                dirLight.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.08f, 0.13f, 1f);
            Color nightFog = new Color(0.039f, 0.055f, 0.078f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = nightFog;
            RenderSettings.fogDensity = 0.028f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = nightFog;
            if (cam.GetComponent<ThirdPersonShooterCamera>() == null)
            {
                cam.gameObject.AddComponent<ThirdPersonShooterCamera>();
            }

            CreateEventSystem();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                player = new GameObject("Player");
                player.tag = "Player";
            }
            float startY = terrain != null ? terrain.SampleHeight(Vector3.zero) + terrain.transform.position.y : 0f;
            player.transform.position = new Vector3(0f, startY + 0.15f, 0f);

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc == null) cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            if (player.GetComponent<PlayerShooterController>() == null)
            {
                player.AddComponent<PlayerShooterController>();
            }

            GameObject spawnerGo = new GameObject("WaveSpawner");
            spawnerGo.AddComponent<WaveSpawner>();

            SetupGameHUDAndManagers();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameMap.unity");
        }

        private static Terrain CreateMiniNatureTerrain()
        {
            const float sizeXZ = 200f;
            const float maxHeight = 18f;
            const int heightRes = 129;
            const int alphaRes = 128;

            TerrainData tData = new TerrainData();
            tData.heightmapResolution = heightRes;
            tData.size = new Vector3(sizeXZ, maxHeight, sizeXZ);
            tData.alphamapResolution = alphaRes;
            AssetDatabase.CreateAsset(tData, ResourcesRoot + "/GameMapTerrainData.asset");

            float[,] heights = new float[heightRes, heightRes];
            for (int z = 0; z < heightRes; z++)
            {
                for (int x = 0; x < heightRes; x++)
                {
                    float nx = (float)x / (heightRes - 1) * 2f - 1f;
                    float nz = (float)z / (heightRes - 1) * 2f - 1f;
                    float dist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(nz));
                    float hill = 0f;
                    if (dist > 0.78f)
                    {
                        float t = Mathf.InverseLerp(0.78f, 1.0f, dist);
                        hill = t * t * 0.45f;
                    }
                    float gentle = Mathf.PerlinNoise(x * 0.06f, z * 0.06f) * 0.03f;
                    heights[z, x] = Mathf.Clamp01(hill + gentle);
                }
            }
            tData.SetHeights(0, 0, heights);

            TerrainLayer grassLayer = new TerrainLayer();
            grassLayer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Textures/FD_Grass_1.bmp");
            grassLayer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Textures/FD_Grass_NM_1.bmp");
            grassLayer.tileSize = new Vector2(8f, 8f);
            AssetDatabase.CreateAsset(grassLayer, ResourcesRoot + "/Layer_Grass.terrainlayer");

            TerrainLayer gravelLayer = new TerrainLayer();
            gravelLayer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Textures/FD_Gravel_1.bmp");
            gravelLayer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Textures/FD_Gravel_NM_1.bmp");
            gravelLayer.tileSize = new Vector2(6f, 6f);
            AssetDatabase.CreateAsset(gravelLayer, ResourcesRoot + "/Layer_Gravel.terrainlayer");

            tData.terrainLayers = new TerrainLayer[] { grassLayer, gravelLayer };

            float[,,] alphamaps = new float[alphaRes, alphaRes, 2];
            for (int z = 0; z < alphaRes; z++)
            {
                for (int x = 0; x < alphaRes; x++)
                {
                    float wx = ((float)x / (alphaRes - 1) - 0.5f) * sizeXZ;
                    float wz = ((float)z / (alphaRes - 1) - 0.5f) * sizeXZ;
                    bool onPath = Mathf.Abs(wx) < 3.5f || Mathf.Abs(wz) < 3.5f;
                    alphamaps[z, x, 0] = onPath ? 0.25f : 1.0f;
                    alphamaps[z, x, 1] = onPath ? 0.75f : 0.0f;
                }
            }
            tData.SetAlphamaps(0, 0, alphamaps);

            SetupTerrainGrassDetails(tData);
            EditorUtility.SetDirty(tData);

            GameObject terrainGo = Terrain.CreateTerrainGameObject(tData);
            terrainGo.name = "Terrain";
            terrainGo.transform.position = new Vector3(-sizeXZ * 0.5f, 0f, -sizeXZ * 0.5f);
            terrainGo.isStatic = true;

            Terrain terrain = terrainGo.GetComponent<Terrain>();
            terrain.detailObjectDistance = 60f;
            terrain.detailObjectDensity = 1.0f;
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                Material terrainMat = new Material(terrainShader);
                AssetDatabase.CreateAsset(terrainMat, ResourcesRoot + "/GameMapTerrainMat.mat");
                terrain.materialTemplate = terrainMat;
            }

            TerrainCollider tc = terrainGo.GetComponent<TerrainCollider>();
            if (tc == null) tc = terrainGo.AddComponent<TerrainCollider>();
            tc.terrainData = tData;

            return terrain;
        }

        private static void SetupTerrainGrassDetails(TerrainData tData)
        {
            Texture2D grassTex1 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Grass/grass_1.psd");
            Texture2D grassTex2 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Mini Nature Pack/Grass/grass_2.psd");

            List<DetailPrototype> prototypes = new List<DetailPrototype>();
            if (grassTex1 != null)
            {
                prototypes.Add(new DetailPrototype
                {
                    prototypeTexture = grassTex1,
                    renderMode = DetailRenderMode.GrassBillboard,
                    usePrototypeMesh = false,
                    minWidth = 0.7f,
                    maxWidth = 1.4f,
                    minHeight = 0.55f,
                    maxHeight = 1.15f,
                    healthyColor = new Color(0.14f, 0.28f, 0.11f, 1f),
                    dryColor = new Color(0.09f, 0.18f, 0.08f, 1f)
                });
            }
            if (grassTex2 != null)
            {
                prototypes.Add(new DetailPrototype
                {
                    prototypeTexture = grassTex2,
                    renderMode = DetailRenderMode.GrassBillboard,
                    usePrototypeMesh = false,
                    minWidth = 0.75f,
                    maxWidth = 1.45f,
                    minHeight = 0.5f,
                    maxHeight = 1.05f,
                    healthyColor = new Color(0.16f, 0.30f, 0.12f, 1f),
                    dryColor = new Color(0.11f, 0.20f, 0.09f, 1f)
                });
            }

            if (prototypes.Count == 0) return;

            const int detailRes = 256;
            tData.SetDetailResolution(detailRes, 16);
            tData.detailPrototypes = prototypes.ToArray();

            for (int p = 0; p < prototypes.Count; p++)
            {
                int[,] layer = new int[detailRes, detailRes];
                for (int z = 0; z < detailRes; z++)
                {
                    for (int x = 0; x < detailRes; x++)
                    {
                        float n = Mathf.PerlinNoise(x * 0.12f + p * 31f, z * 0.12f + p * 17f);
                        layer[z, x] = n > 0.32f ? Mathf.RoundToInt(Mathf.Lerp(2f, 7f, n)) : 0;
                    }
                }
                tData.SetDetailLayer(0, 0, p, layer);
            }
        }

        private static void SpawnMiniNatureScenery(Terrain terrain)
        {
            GameObject sceneryRoot = new GameObject("MiniNatureScenery");
            System.Random rng = new System.Random(2026);

            string[] treePaths =
            {
                "Assets/Mini Nature Pack/Models/Tree 1.prefab",
                "Assets/Mini Nature Pack/Models/Tree 2.prefab",
                "Assets/Mini Nature Pack/Models/Tree 3.prefab",
                "Assets/Mini Nature Pack/Models/Tree 4.prefab",
                "Assets/Mini Nature Pack/Models/Tree 5.prefab",
                "Assets/Mini Nature Pack/Models/Tree 6.prefab",
                "Assets/Mini Nature Pack/Models/Tree 7.prefab"
            };
            string[] bushPaths =
            {
                "Assets/Mini Nature Pack/Models/Bush1.prefab",
                "Assets/Mini Nature Pack/Models/Bush2.prefab",
                "Assets/Mini Nature Pack/Models/Bush3.prefab",
                "Assets/Mini Nature Pack/Models/Bush4.prefab"
            };
            string[] rockPaths =
            {
                "Assets/Rocks and Vegetation Pack/Prefabs/Rock 1.prefab",
                "Assets/Rocks and Vegetation Pack/Prefabs/Rock 2.prefab",
                "Assets/Rocks and Vegetation Pack/Prefabs/Rock 3.prefab",
                "Assets/Rocks and Vegetation Pack/Prefabs/Rock 5.prefab"
            };

            SpawnPropBatch(sceneryRoot.transform, terrain, treePaths, 95, 13f, 88f, 1.0f, 1.4f, true, false, rng);
            SpawnPropBatch(sceneryRoot.transform, terrain, bushPaths, 140, 6f, 88f, 0.55f, 1.05f, false, false, rng);
            SpawnPropBatch(sceneryRoot.transform, terrain, rockPaths, 55, 12f, 85f, 0.9f, 1.7f, false, true, rng);
        }

        private static void SpawnPropBatch(Transform parent, Terrain terrain, string[] prefabPaths, int count, float minR, float maxR, float minScale, float maxScale, bool isTree, bool isRock, System.Random rng)
        {
            List<GameObject> loaded = new List<GameObject>();
            for (int i = 0; i < prefabPaths.Length; i++)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPaths[i]);
                if (p != null) loaded.Add(p);
            }
            if (loaded.Count == 0) return;

            for (int i = 0; i < count; i++)
            {
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double radius = minR + rng.NextDouble() * (maxR - minR);
                float x = (float)(Math.Cos(angle) * radius);
                float z = (float)(Math.Sin(angle) * radius);
                if (Mathf.Abs(x) < 4.5f || Mathf.Abs(z) < 4.5f) continue;

                float y = terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f;
                GameObject prefab = loaded[rng.Next(loaded.Count)];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetParent(parent, true);
                inst.transform.position = new Vector3(x, y - 0.05f, z);
                inst.transform.Rotate(Vector3.up, (float)(rng.NextDouble() * 360.0), Space.World);
                float s = minScale + (float)rng.NextDouble() * (maxScale - minScale);
                inst.transform.localScale = inst.transform.localScale * s;

                if (isTree && inst.GetComponent<Collider>() == null)
                {
                    CapsuleCollider cap = inst.AddComponent<CapsuleCollider>();
                    cap.radius = 0.45f;
                    cap.height = 4f;
                    cap.center = new Vector3(0f, 2f, 0f);
                }
                else if (isRock && inst.GetComponent<Collider>() == null)
                {
                    SphereCollider sc = inst.AddComponent<SphereCollider>();
                    sc.radius = 1.0f;
                }
                else if (!isTree && !isRock)
                {
                    Collider[] cols = inst.GetComponentsInChildren<Collider>();
                    for (int c = 0; c < cols.Length; c++) UnityEngine.Object.DestroyImmediate(cols[c]);
                }
            }
        }

        private static void CreateMapBoundaries(Bounds mapBounds)
        {
            float halfX = 92f;
            float halfZ = 92f;
            Vector3 center = mapBounds.center;

            GameObject boundsRoot = new GameObject("MapBoundaries");
            CreateInvisibleWall(boundsRoot.transform, "Wall_North", new Vector3(center.x, 6f, center.z + halfZ), new Vector3(halfX * 2f + 4f, 16f, 2f));
            CreateInvisibleWall(boundsRoot.transform, "Wall_South", new Vector3(center.x, 6f, center.z - halfZ), new Vector3(halfX * 2f + 4f, 16f, 2f));
            CreateInvisibleWall(boundsRoot.transform, "Wall_East", new Vector3(center.x + halfX, 6f, center.z), new Vector3(2f, 16f, halfZ * 2f + 4f));
            CreateInvisibleWall(boundsRoot.transform, "Wall_West", new Vector3(center.x - halfX, 6f, center.z), new Vector3(2f, 16f, halfZ * 2f + 4f));
        }

        private static Bounds CalculateMapBounds(GameObject[] roots)
        {
            Bounds b = new Bounds(Vector3.zero, new Vector3(80f, 2f, 80f));
            bool init = false;
            for (int i = 0; i < roots.Length; i++)
            {
                Terrain t = roots[i].GetComponentInChildren<Terrain>();
                if (t != null && t.terrainData != null)
                {
                    Vector3 size = t.terrainData.size;
                    return new Bounds(t.transform.position + size * 0.5f, size);
                }
                Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>();
                for (int j = 0; j < rs.Length; j++)
                {
                    if (!init)
                    {
                        b = rs[j].bounds;
                        init = true;
                    }
                    else
                    {
                        b.Encapsulate(rs[j].bounds);
                    }
                }
            }
            return b;
        }

        private static void CreateInvisibleWall(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            BoxCollider col = wall.AddComponent<BoxCollider>();
            col.size = size;
        }

        private static Vector3 FindSafeGroundPoint(Vector3 desired)
        {
            if (Physics.Raycast(new Vector3(desired.x, 40f, desired.z), Vector3.down, out RaycastHit hit, 100f))
            {
                return hit.point + Vector3.up * 0.1f;
            }
            return desired + Vector3.up * 0.5f;
        }

        private static void BakeSceneNavMesh()
        {
            Type surfaceType = Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (surfaceType != null)
            {
                GameObject navGo = new GameObject("NavMeshSurface");
                Component surface = navGo.AddComponent(surfaceType);
                MethodInfo buildMethod = surfaceType.GetMethod("BuildNavMesh");
                if (buildMethod != null)
                {
                    buildMethod.Invoke(surface, null);
                    Debug.Log("[ShooterProjectBuilder] NavMeshSurface baked successfully.");
                    return;
                }
            }

            UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
            Debug.Log("[ShooterProjectBuilder] Built legacy NavMesh via NavMeshBuilder.");
        }

        private static void SetupGameHUDAndManagers()
        {
            GameObject brPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Battle Royale UI - V1.2/Prefabs/Managers/BR UI Manager.prefab");
            GameObject brRoot = null;
            Image healthImage = null;
            Image[] armorImages = new Image[3];
            TMP_Text cashText = null;
            TMP_Text armorText = null;
            Image flashImage = null;

            if (brPrefab != null)
            {
                brRoot = (GameObject)PrefabUtility.InstantiatePrefab(brPrefab);
                MonoBehaviour[] brScripts = brRoot.GetComponents<MonoBehaviour>();
                for (int i = 0; i < brScripts.Length; i++)
                {
                    if (brScripts[i] != null && brScripts[i].GetType().Namespace == "BattleRoyaleUI")
                    {
                        UnityEngine.Object.DestroyImmediate(brScripts[i]);
                    }
                }

                healthImage = FindComponentByName<Image>(brRoot.transform, "UI - Main Health Bar Slider");
                armorImages[0] = FindComponentByName<Image>(brRoot.transform, "UI - Armour Bar Slider 1");
                armorImages[1] = FindComponentByName<Image>(brRoot.transform, "UI - Armour Bar Slider 2");
                armorImages[2] = FindComponentByName<Image>(brRoot.transform, "UI - Armour Bar Slider 3");
                cashText = FindComponentByName<TMP_Text>(brRoot.transform, "UI - Cash Amount Text (TMP)");
                armorText = FindComponentByName<TMP_Text>(brRoot.transform, "UI - Armour Amount Text (TMP)");
                flashImage = FindComponentByName<Image>(brRoot.transform, "Blue Flash Panel");
            }

            GameObject canvasGo = CreateCanvas("ShooterGameCanvas");
            ShooterHUD hud = canvasGo.AddComponent<ShooterHUD>();
            ShooterGameManager gm = canvasGo.AddComponent<ShooterGameManager>();

            Image[] crosshairBars = CreateCrosshair(canvasGo.transform, out Transform crosshairRt);

            GameObject infoPanel = CreatePanel(canvasGo.transform, "TopRightInfoPanel", new Color(0.04f, 0.06f, 0.09f, 0.72f));
            RectTransform infoRt = infoPanel.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(1f, 1f);
            infoRt.anchorMax = new Vector2(1f, 1f);
            infoRt.pivot = new Vector2(1f, 1f);
            infoRt.anchoredPosition = new Vector2(-20f, -20f);
            infoRt.sizeDelta = new Vector2(310f, 160f);

            TMP_Text timerTxt = CreateTMPText(infoPanel.transform, "TimerText", "00:00", 34, FontStyles.Bold, Color.white);
            SetAnchorPos(timerTxt.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(276f, 40f));
            timerTxt.alignment = TextAlignmentOptions.Right;

            TMP_Text waveTxt = CreateTMPText(infoPanel.transform, "WaveText", "WAVE 1", 22, FontStyles.Bold, new Color(1f, 0.85f, 0.25f));
            SetAnchorPos(waveTxt.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(276f, 30f));
            waveTxt.alignment = TextAlignmentOptions.Right;

            TMP_Text killsTxt = CreateTMPText(infoPanel.transform, "KillsText", "Kills: 0", 20, FontStyles.Bold, new Color(0.86f, 0.90f, 0.95f));
            SetAnchorPos(killsTxt.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(276f, 28f));
            killsTxt.alignment = TextAlignmentOptions.Right;

            TMP_Text weaponTxt = CreateTMPText(infoPanel.transform, "WeaponText", "Weapon: M1911", 18, FontStyles.Normal, new Color(0.68f, 0.86f, 1f));
            SetAnchorPos(weaponTxt.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(276f, 28f));
            weaponTxt.alignment = TextAlignmentOptions.Right;

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("mainHealthImage").objectReferenceValue = healthImage;
            SerializedProperty arrProp = hudSo.FindProperty("armorImages");
            arrProp.arraySize = 3;
            for (int i = 0; i < 3; i++) arrProp.GetArrayElementAtIndex(i).objectReferenceValue = armorImages[i];
            hudSo.FindProperty("cashAmountText").objectReferenceValue = cashText;
            hudSo.FindProperty("armorAmountText").objectReferenceValue = armorText;
            hudSo.FindProperty("damageFlashPanel").objectReferenceValue = flashImage;
            hudSo.FindProperty("timerText").objectReferenceValue = timerTxt;
            hudSo.FindProperty("weaponNameText").objectReferenceValue = weaponTxt;
            hudSo.FindProperty("waveText").objectReferenceValue = waveTxt;
            hudSo.FindProperty("killsText").objectReferenceValue = killsTxt;
            hudSo.FindProperty("crosshairTransform").objectReferenceValue = crosshairRt;
            SerializedProperty chProp = hudSo.FindProperty("crosshairBars");
            chProp.arraySize = crosshairBars.Length;
            for (int i = 0; i < crosshairBars.Length; i++) chProp.GetArrayElementAtIndex(i).objectReferenceValue = crosshairBars[i];
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject pausePanel = CreatePanel(canvasGo.transform, "PausePanel", new Color(0.02f, 0.03f, 0.05f, 0.85f));
            TMP_Text pauseTitle = CreateTMPText(pausePanel.transform, "PauseTitle", "TAM DUNG", 48, FontStyles.Bold, new Color(0.86f, 0.90f, 0.94f));
            SetAnchorPos(pauseTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(500f, 70f));
            pauseTitle.alignment = TextAlignmentOptions.Center;

            Button resumeBtn = CreateTacticalButton(pausePanel.transform, "ResumeButton", "TIEP TUC", new Vector2(0f, 20f));
            Button pauseMenuBtn = CreateTacticalButton(pausePanel.transform, "PauseMenuButton", "VE MAIN MENU", new Vector2(0f, -65f));
            pausePanel.SetActive(false);

            GameObject gameOverPanel = CreatePanel(canvasGo.transform, "GameOverPanel", new Color(0.024f, 0.031f, 0.047f, 0.88f));
            TMP_Text goTitle = CreateTMPText(gameOverPanel.transform, "GameOverTitle", "GAME OVER", 64, FontStyles.Bold, new Color(0.85f, 0.17f, 0.17f, 1f));
            SetAnchorPos(goTitle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(680f, 84f));
            goTitle.alignment = TextAlignmentOptions.Center;

            GameObject divider = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            divider.transform.SetParent(gameOverPanel.transform, false);
            SetAnchorPos(divider.GetComponent<RectTransform>(), new Vector2(0.5f, 0.71f), Vector2.zero, new Vector2(440f, 2f));
            divider.GetComponent<Image>().color = new Color(0.85f, 0.17f, 0.17f, 0.65f);

            GameObject statsBox = new GameObject("StatsBox", typeof(RectTransform), typeof(Image), typeof(Outline));
            statsBox.transform.SetParent(gameOverPanel.transform, false);
            SetAnchorPos(statsBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(440f, 150f));
            statsBox.GetComponent<Image>().color = new Color(0.07f, 0.086f, 0.118f, 0.92f);
            Outline statsOutline = statsBox.GetComponent<Outline>();
            statsOutline.effectColor = new Color(1f, 1f, 1f, 0.18f);
            statsOutline.effectDistance = new Vector2(1f, -1f);

            TMP_Text timeSummary = CreateTMPText(statsBox.transform, "TimeSummary", "Thoi gian song sot: 00:00", 22, FontStyles.Bold, new Color(0.88f, 0.91f, 0.95f));
            SetAnchorPos(timeSummary.GetComponent<RectTransform>(), new Vector2(0.5f, 0.75f), Vector2.zero, new Vector2(400f, 34f));
            timeSummary.alignment = TextAlignmentOptions.Center;

            TMP_Text killsSummary = CreateTMPText(statsBox.transform, "KillsSummary", "Quai da ha: 0", 22, FontStyles.Bold, Color.white);
            SetAnchorPos(killsSummary.GetComponent<RectTransform>(), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(400f, 34f));
            killsSummary.alignment = TextAlignmentOptions.Center;

            TMP_Text coinsSummary = CreateTMPText(statsBox.transform, "CoinsSummary", "Xu kiem duoc: +0 Xu", 22, FontStyles.Bold, new Color(1f, 0.82f, 0.25f));
            SetAnchorPos(coinsSummary.GetComponent<RectTransform>(), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(400f, 34f));
            coinsSummary.alignment = TextAlignmentOptions.Center;

            Button restartBtn = CreateTacticalButton(gameOverPanel.transform, "RestartButton", "CHOI LAI", new Vector2(0f, -65f));
            Button goMenuBtn = CreateTacticalButton(gameOverPanel.transform, "GameOverMenuButton", "SHOP", new Vector2(0f, -135f));
            Button goSettingsBtn = CreateTacticalButton(gameOverPanel.transform, "GameOverSettingsButton", "SETTINGS", new Vector2(0f, -205f));
            Button goQuitBtn = CreateTacticalButton(gameOverPanel.transform, "GameOverQuitButton", "THOAT GAME", new Vector2(0f, -275f));
            gameOverPanel.SetActive(false);

            SettingsPanelUI settingsPanelUI = CreateSettingsPanel(canvasGo.transform);
            settingsPanelUI.gameObject.SetActive(false);

            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            gmSo.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            gmSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanelUI;
            gmSo.FindProperty("timeSummaryText").objectReferenceValue = timeSummary;
            gmSo.FindProperty("killsSummaryText").objectReferenceValue = killsSummary;
            gmSo.FindProperty("coinsSummaryText").objectReferenceValue = coinsSummary;
            gmSo.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            gmSo.FindProperty("pauseMainMenuButton").objectReferenceValue = pauseMenuBtn;
            gmSo.FindProperty("restartButton").objectReferenceValue = restartBtn;
            gmSo.FindProperty("gameOverMainMenuButton").objectReferenceValue = goMenuBtn;
            gmSo.FindProperty("gameOverSettingsButton").objectReferenceValue = goSettingsBtn;
            gmSo.FindProperty("gameOverQuitButton").objectReferenceValue = goQuitBtn;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SettingsPanelUI CreateSettingsPanel(Transform canvasTransform)
        {
            GameObject panel = CreatePanel(canvasTransform, "SettingsPanel", new Color(0.02f, 0.03f, 0.05f, 0.90f));

            GameObject box = new GameObject("SettingsContainer", typeof(RectTransform), typeof(Image), typeof(Outline));
            box.transform.SetParent(panel.transform, false);
            SetAnchorPos(box.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 520f));
            box.GetComponent<Image>().color = new Color(0.055f, 0.07f, 0.10f, 0.96f);
            Outline boxOutline = box.GetComponent<Outline>();
            boxOutline.effectColor = new Color(0.91f, 0.608f, 0.176f, 0.65f);
            boxOutline.effectDistance = new Vector2(1.5f, -1.5f);

            TMP_Text header = CreateTMPText(box.transform, "Header", "CAI DAT (SETTINGS)", 32, FontStyles.Bold, Color.white);
            SetAnchorPos(header.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(660f, 46f));
            header.alignment = TextAlignmentOptions.Center;

            Slider volSlider = CreateSettingsSliderRow(box.transform, "Master Volume", -125f, out TMP_Text volVal);
            Slider sensSlider = CreateSettingsSliderRow(box.transform, "Mouse Sensitivity", -200f, out TMP_Text sensVal);
            Slider brightSlider = CreateSettingsSliderRow(box.transform, "Brightness / Fog", -275f, out TMP_Text brightVal);

            CreateSettingsRowLabel(box.transform, "Do kho", -355f);
            Button diffEasy = CreateSmallOptionButton(box.transform, "DiffEasy", "DE", new Vector2(20f, -355f));
            Button diffNormal = CreateSmallOptionButton(box.transform, "DiffNormal", "THUONG", new Vector2(150f, -355f));
            Button diffHard = CreateSmallOptionButton(box.transform, "DiffHard", "KHO", new Vector2(280f, -355f));

            Button resetBtn = CreateStyledButton(box.transform, "ResetButton", "MAC DINH", new Vector2(210f, 48f), new Color(0.18f, 0.21f, 0.27f, 1f));
            SetAnchorPos(resetBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-135f, 56f));

            Button backBtn = CreateStyledButton(box.transform, "SettingsBackButton", "QUAY LAI", new Vector2(210f, 48f), new Color(0.91f, 0.608f, 0.176f, 1f));
            SetAnchorPos(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(135f, 56f));

            SettingsPanelUI ui = panel.AddComponent<SettingsPanelUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("volumeValueText").objectReferenceValue = volVal;
            so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
            so.FindProperty("sensitivityValueText").objectReferenceValue = sensVal;
            so.FindProperty("brightnessSlider").objectReferenceValue = brightSlider;
            so.FindProperty("brightnessValueText").objectReferenceValue = brightVal;
            so.FindProperty("diffEasyButton").objectReferenceValue = diffEasy;
            so.FindProperty("diffNormalButton").objectReferenceValue = diffNormal;
            so.FindProperty("diffHardButton").objectReferenceValue = diffHard;
            so.FindProperty("resetButton").objectReferenceValue = resetBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return ui;
        }

        private static void CreateSettingsRowLabel(Transform parent, string label, float yOffset)
        {
            TMP_Text txt = CreateTMPText(parent, "Lbl_" + label, label, 20, FontStyles.Bold, new Color(0.86f, 0.90f, 0.94f));
            RectTransform rt = txt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(45f, yOffset);
            rt.sizeDelta = new Vector2(240f, 36f);
            txt.alignment = TextAlignmentOptions.Left;
        }

        private static Slider CreateSettingsSliderRow(Transform parent, string label, float yOffset, out TMP_Text valueText)
        {
            CreateSettingsRowLabel(parent, label, yOffset);

            GameObject sliderGo = new GameObject("Slider_" + label, typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(parent, false);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 1f);
            srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(85f, yOffset);
            srt.sizeDelta = new Vector2(280f, 22f);

            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.16f, 0.19f, 0.25f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.92f, 0.58f, 0.16f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = Vector2.zero;
            haRt.offsetMax = Vector2.zero;

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 28f);
            handle.GetComponent<Image>().color = Color.white;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();

            valueText = CreateTMPText(parent, "Val_" + label, "100%", 18, FontStyles.Bold, new Color(1f, 0.85f, 0.28f));
            RectTransform vrt = valueText.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(1f, 1f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.pivot = new Vector2(1f, 0.5f);
            vrt.anchoredPosition = new Vector2(-42f, yOffset);
            vrt.sizeDelta = new Vector2(80f, 34f);
            valueText.alignment = TextAlignmentOptions.Right;

            return slider;
        }

        private static Button CreateSmallOptionButton(Transform parent, string name, string label, Vector2 topCenterOffset)
        {
            Button btn = CreateStyledButton(parent, name, label, new Vector2(118f, 38f), new Color(0.12f, 0.15f, 0.20f, 0.95f));
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = topCenterOffset;
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null) txt.fontSize = 15;
            return btn;
        }

        private static Toggle CreateSettingsToggle(Transform parent, Vector2 topCenterOffset)
        {
            GameObject toggleGo = new GameObject("FullscreenToggle", typeof(RectTransform), typeof(Toggle));
            toggleGo.transform.SetParent(parent, false);
            RectTransform trt = toggleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = topCenterOffset;
            trt.sizeDelta = new Vector2(36f, 36f);

            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(toggleGo.transform, false);
            RectTransform bRt = bg.GetComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.16f, 0.19f, 0.25f, 1f);

            GameObject check = new GameObject("Checkmark", typeof(RectTransform), typeof(Image));
            check.transform.SetParent(bg.transform, false);
            RectTransform cRt = check.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.18f, 0.18f);
            cRt.anchorMax = new Vector2(0.82f, 0.82f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;
            check.GetComponent<Image>().color = new Color(0.92f, 0.58f, 0.16f, 1f);

            Toggle t = toggleGo.GetComponent<Toggle>();
            t.targetGraphic = bg.GetComponent<Image>();
            t.graphic = check.GetComponent<Image>();
            t.isOn = true;
            return t;
        }

        private static Button CreateTacticalButton(Transform parent, string name, string label, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(MenuButtonHoverEffect));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, 56f);
            SetAnchorPos(rt, new Vector2(0.5f, 0.5f), anchoredPos);

            go.GetComponent<Image>().color = new Color(0.086f, 0.106f, 0.133f, 0.90f);
            Outline outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.55f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text txt = CreateTMPText(go.transform, "Label", label, 22, FontStyles.Bold, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameMap.unity", true)
            };
            if (File.Exists("Assets/Scenes/SampleScene.unity"))
            {
                scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static T FindComponentByName<T>(Transform root, string exactName) where T : Component
        {
            T[] items = root.GetComponentsInChildren<T>(true);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].gameObject.name == exactName) return items[i];
            }
            return null;
        }

        private static void CreateEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static GameObject CreateCanvas(string name)
        {
            GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TMP_Text CreateTMPText(Transform parent, string name, string text, float size, FontStyles style, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            return tmp;
        }

        private static Button CreateMenuButton(Transform parent, string name, string label, Vector2 anchoredPos, Color bgColor)
        {
            Button btn = CreateStyledButton(parent, name, label, new Vector2(320f, 64f), bgColor);
            SetAnchorPos(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), anchoredPos);
            return btn;
        }

        private static Button CreateStyledButton(Transform parent, string name, string label, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bgColor;

            TMP_Text txt = CreateTMPText(go.transform, "Label", label, 24, FontStyles.Bold, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            RectTransform txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private static void SetAnchorPos(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2? size = null)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            if (size.HasValue) rt.sizeDelta = size.Value;
        }

        private static Transform CreateScrollGrid(Transform parent)
        {
            GameObject scrollGo = new GameObject("ShopScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            scrollGo.transform.SetParent(parent, false);
            RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.02f, 0.02f);
            scrollRt.anchorMax = new Vector2(0.98f, 0.98f);
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;

            GridLayoutGroup grid = contentGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(280f, 300f);
            grid.spacing = new Vector2(22f, 22f);
            grid.padding = new RectOffset(22, 22, 22, 22);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            return contentGo.transform;
        }

        private static Image[] CreateCrosshair(Transform parent, out Transform crosshairTransform)
        {
            GameObject cross = new GameObject("Crosshair", typeof(RectTransform));
            cross.transform.SetParent(parent, false);
            RectTransform rt = cross.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 24f);
            crosshairTransform = cross.transform;

            Image h = CreateCrosshairBar(cross.transform, "H", new Vector2(18f, 2f));
            Image v = CreateCrosshairBar(cross.transform, "V", new Vector2(2f, 18f));
            return new Image[] { h, v };
        }

        private static Image CreateCrosshairBar(Transform parent, string name, Vector2 size)
        {
            GameObject bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            bar.GetComponent<RectTransform>().sizeDelta = size;
            Image img = bar.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.85f);
            img.raycastTarget = false;
            return img;
        }
    }
}
