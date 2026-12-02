using System;
using System.Collections.Generic;
using BoxSouls;
using Cinemachine;
using FTGameWorld.Data;
using FTGameWorld.Diagnostics;
using FTGameWorld.Editor;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FeiTuGameWorld.WorldIntegration.Editor
{
    /// <summary>
    /// 《废土中的正义》5x5 灰盒大世界与常驻引导场景一键构建器。
    /// 复用 FTGameWorld.Editor 的区块生成管线，并自动装配 BoxSouls 的 Player1、Cinemachine 相机与 HUD。
    /// </summary>
    public static class FeiTuWorldBuilder
    {
        private const string OutputRootFolder = "Assets/FeiTuGameWorld";
        private const string PersistentScenePath = "Assets/FeiTuGameWorld/Scenes/PersistentWorld.unity";
        private const string PlayerPrefabPath = "Assets/BoxSouls/Prefabs/Characters/Player1.prefab";
        private const string StatsPanelPrefabPath = "Assets/BoxSouls/Prefabs/UI/StatsPanel.prefab";
        private const string WeaponPanelPrefabPath = "Assets/BoxSouls/Prefabs/UI/WeaponPanel.prefab";
        private const string ModuleName = nameof(FeiTuWorldBuilder);

        [MenuItem("FeiTuGameWorld/Build 5x5 Greybox World (with Player1)")]
        public static void BuildFiveByFiveWorldMenu()
        {
            BuildFiveByFiveWorldInternal();
        }

        /// <summary>
        /// Unity 无头批处理命令行入口（-executeMethod FeiTuGameWorld.WorldIntegration.Editor.FeiTuWorldBuilder.BuildFiveByFiveWorldBatchMode）。
        /// </summary>
        public static void BuildFiveByFiveWorldBatchMode()
        {
            try
            {
                BuildFiveByFiveWorldInternal();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogError(ModuleName, $"批处理构建 5x5 大世界失败：{exception}");
                EditorApplication.Exit(1);
            }
        }

        private static void BuildFiveByFiveWorldInternal()
        {
            WorldChunkGeneratorWindow.GenerateGreyboxChunksBatch(
                targetOutputRootFolder: OutputRootFolder,
                targetScenePrefix: "WorldChunk",
                targetMinChunkX: -2,
                targetMaxChunkX: 2,
                targetMinChunkZ: -2,
                targetMaxChunkZ: 2,
                allowOverwriteExistingScenes: true,
                out WorldStreamingSettings streamingSettings,
                out WorldChunkCatalog chunkCatalog);

            BuildPersistentWorldScene(streamingSettings, chunkCatalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            WorldStreamingLogger.LogInfo(
                ModuleName,
                "5x5（500m x 500m）灰盒大世界与 PersistentWorld.unity 构建完成。");
        }

        private static void BuildPersistentWorldScene(
            WorldStreamingSettings streamingSettings,
            WorldChunkCatalog chunkCatalog)
        {
            Scene persistentScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. 调整太阳光为《废土中的正义》灰白天光基调。
            Light directionalLight = UnityEngine.Object.FindObjectOfType<Light>();
            if (directionalLight != null)
            {
                directionalLight.color = new Color(0.90f, 0.91f, 0.92f, 1f);
                directionalLight.intensity = 1.15f;
                directionalLight.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            // 2. 创建集中编排器节点。
            GameObject orchestratorRoot = new GameObject("WorldOrchestrators");
            FloatingOriginOrchestrator floatingOriginOrchestrator =
                orchestratorRoot.AddComponent<FloatingOriginOrchestrator>();
            WorldStreamingOrchestrator worldStreamingOrchestrator =
                orchestratorRoot.AddComponent<WorldStreamingOrchestrator>();
            WorldStreamingDebugOverlay debugOverlay =
                orchestratorRoot.AddComponent<WorldStreamingDebugOverlay>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator =
                orchestratorRoot.AddComponent<PlayerWorldIntegrationOrchestrator>();

            // 3. 实例化 BoxSouls Player1 预制体并挂接刚体原点漂移适配器。
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                throw new InvalidOperationException($"找不到玩家预制体：{PlayerPrefabPath}");
            }

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "Player1";
            playerInstance.transform.position = new Vector3(50f, 0.5f, 50f);

            PlayerControl playerControl = playerInstance.GetComponent<PlayerControl>();
            if (playerControl == null)
            {
                throw new InvalidOperationException("Player1 预制体上缺少 PlayerControl 组件。");
            }

            RigidbodyFloatingOriginAdapter rigidbodyAdapter =
                playerInstance.AddComponent<RigidbodyFloatingOriginAdapter>();

            // 4. 配置主相机 CinemachineBrain 与第三人称跟随虚拟相机。
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.GetComponent<CinemachineBrain>() == null)
            {
                mainCamera.gameObject.AddComponent<CinemachineBrain>();
            }

            GameObject virtualCameraObject = new GameObject("PlayerVirtualCamera");
            CinemachineVirtualCamera virtualCamera = virtualCameraObject.AddComponent<CinemachineVirtualCamera>();
            Cinemachine3rdPersonFollow thirdPersonFollow =
                virtualCamera.AddCinemachineComponent<Cinemachine3rdPersonFollow>();
            thirdPersonFollow.Damping = new Vector3(0.1f, 0.2f, 0.1f);
            thirdPersonFollow.ShoulderOffset = new Vector3(0.45f, 0.35f, 0f);
            thirdPersonFollow.CameraDistance = 4.2f;
            thirdPersonFollow.CameraSide = 0.5f;

            Transform followTarget = playerControl.cameraLookTarget != null
                ? playerControl.cameraLookTarget
                : playerInstance.transform;
            virtualCamera.Follow = followTarget;
            virtualCamera.LookAt = followTarget;
            playerControl.virtualCamera = virtualCamera;

            CinemachineFloatingOriginAdapter cameraOriginAdapter =
                virtualCameraObject.AddComponent<CinemachineFloatingOriginAdapter>();

            // 5. 装配 HUD Canvas（StatsPanel + WeaponPanel）并绑定到 PlayerUIControl，避免空引用异常。
            WirePlayerHudCanvas(playerControl);

            // 6. 统一绑定所有序列化引用。
            BindSerializedReference(floatingOriginOrchestrator, "streamingSettings", streamingSettings);
            BindSerializedReference(floatingOriginOrchestrator, "trackedTransform", playerInstance.transform);

            BindSerializedReference(worldStreamingOrchestrator, "streamingSettings", streamingSettings);
            BindSerializedReference(worldStreamingOrchestrator, "chunkCatalog", chunkCatalog);
            BindSerializedReference(worldStreamingOrchestrator, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(worldStreamingOrchestrator, "trackedTransform", playerInstance.transform);

            BindSerializedReference(debugOverlay, "streamingOrchestrator", worldStreamingOrchestrator);
            BindSerializedReference(rigidbodyAdapter, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(cameraOriginAdapter, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(cameraOriginAdapter, "virtualCamera", virtualCamera);

            BindSerializedReference(integrationOrchestrator, "worldStreamingOrchestrator", worldStreamingOrchestrator);
            BindSerializedReference(integrationOrchestrator, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(integrationOrchestrator, "playerControl", playerControl);
            BindSerializedReference(integrationOrchestrator, "playerVirtualCamera", virtualCamera);

            EditorSceneManager.SaveScene(persistentScene, PersistentScenePath);
            SetSceneAsPrimaryInBuildSettings(PersistentScenePath);
        }

        private static void WirePlayerHudCanvas(PlayerControl playerControl)
        {
            GameObject canvasObject = new GameObject("PlayerHUDCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject statsPanelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StatsPanelPrefabPath);
            if (statsPanelPrefab != null)
            {
                GameObject statsPanelInstance = (GameObject)PrefabUtility.InstantiatePrefab(statsPanelPrefab, canvasObject.transform);
                Slider[] sliders = statsPanelInstance.GetComponentsInChildren<Slider>(includeInactive: true);
                for (int index = 0; index < sliders.Length; index++)
                {
                    if (sliders[index].name == "HPSlider")
                    {
                        playerControl.playerUIControl.hpBarSlider = sliders[index];
                    }
                    else if (sliders[index].name == "EnergySlider")
                    {
                        playerControl.playerUIControl.energyBarSlider = sliders[index];
                    }
                }
            }

            GameObject weaponPanelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPanelPrefabPath);
            if (weaponPanelPrefab != null)
            {
                GameObject weaponPanelInstance = (GameObject)PrefabUtility.InstantiatePrefab(weaponPanelPrefab, canvasObject.transform);
                Image[] images = weaponPanelInstance.GetComponentsInChildren<Image>(includeInactive: true);
                for (int index = 0; index < images.Length; index++)
                {
                    if (images[index].name == "Left")
                    {
                        playerControl.playerUIControl.leftWeapon = images[index];
                    }
                    else if (images[index].name == "Right")
                    {
                        playerControl.playerUIControl.rightWeapon = images[index];
                    }
                }
            }

            EditorUtility.SetDirty(playerControl);
        }

        private static void SetSceneAsPrimaryInBuildSettings(string primaryScenePath)
        {
            List<EditorBuildSettingsScene> updatedScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(primaryScenePath, true)
            };

            EditorBuildSettingsScene[] existingScenes = EditorBuildSettings.scenes;
            for (int index = 0; index < existingScenes.Length; index++)
            {
                if (!string.Equals(existingScenes[index].path, primaryScenePath, StringComparison.OrdinalIgnoreCase))
                {
                    updatedScenes.Add(existingScenes[index]);
                }
            }

            EditorBuildSettings.scenes = updatedScenes.ToArray();
        }

        private static void BindSerializedReference(
            UnityEngine.Object targetObject,
            string fieldName,
            UnityEngine.Object referenceValue)
        {
            SerializedObject serializedObject = new SerializedObject(targetObject);
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.objectReferenceValue = referenceValue;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
