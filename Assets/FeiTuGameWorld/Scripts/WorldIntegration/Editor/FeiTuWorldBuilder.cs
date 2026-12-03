using System;
using System.Collections.Generic;
using BoxSouls;
using Cinemachine;
using FeiTuGameWorld.Combat.Audio;
using FeiTuGameWorld.Combat.Data;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Feedback;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Shelter;
using FeiTuGameWorld.Combat.Ui;
using FTGameWorld.Coordinates;
using FTGameWorld.Data;
using FTGameWorld.Diagnostics;
using FTGameWorld.Editor;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using PowerUtilities.AICode.CsvBinaryTable.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FeiTuGameWorld.WorldIntegration.Editor
{
    /// <summary>
    /// 《废土中的正义》5x5 灰盒大世界与常驻引导场景一键构建器。
    /// 复用 FTGameWorld.Editor 的区块生成管线，并自动装配 BoxSouls 的 Player1、Cinemachine 相机、
    /// HUD、03 号掩体安全点以及分布在多个区块中的天启初级抹杀者原型敌人。
    /// </summary>
    public static class FeiTuWorldBuilder
    {
        private const string OutputRootFolder = "Assets/FeiTuGameWorld";
        private const string PersistentScenePath = "Assets/FeiTuGameWorld/Scenes/PersistentWorld.unity";
        private const string EnemyProfileAssetPath = "Assets/FeiTuGameWorld/Data/ApocalypseHunterProfile.asset";
        private const string SteelFangHoundProfileAssetPath = "Assets/FeiTuGameWorld/Data/SteelFangHoundProfile.asset";
        private const string CsvTableSourceFolder = "Assets/FeiTuGameWorld/DataTables/Csv";
        private const string BinaryTableOutputFolder = "Assets/FeiTuGameWorld/DataTables/Binary";
        private const string EnemyBinaryTableAssetPath = "Assets/FeiTuGameWorld/DataTables/Binary/EnemyCombatTable.bytes";
        private const string ScavengeBinaryTableAssetPath = "Assets/FeiTuGameWorld/DataTables/Binary/ScavengeLootTable.bytes";
        private const string PlayerPrefabPath = "Assets/BoxSouls/Prefabs/Characters/Player1.prefab";
        private const string PowerVfxHitSparkMaterialPath = "Assets/FeiTuGameWorld/Data/VfxMaterials/PowerVfxHitSpark.mat";
        private const string McpBridgePrefabPath = "Packages/com.simplemcpbridge/Prefabs/MCPBridge.prefab";
        private const string ModuleName = nameof(FeiTuWorldBuilder);

        [MenuItem("FeiTuGameWorld/Build 5x5 Greybox World (with Player1 + Combat)")]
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
            // 先编译全部策划 CSV 数值表为二进制 .bytes，确保运行期敌人与搜刮物资直接读取最新平衡数值。
            CsvBinaryTableConverterWindow.ConvertDirectoryBatch(CsvTableSourceFolder, BinaryTableOutputFolder);
            TextAsset enemyBinaryTableAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(EnemyBinaryTableAssetPath);
            TextAsset scavengeBinaryTableAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(ScavengeBinaryTableAssetPath);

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

            UpdateChunkCatalogRegionNames(chunkCatalog);

            EnemyCombatProfile hunterProfile = EnsureDefaultEnemyProfileAsset();
            EnemyCombatProfile houndProfile = EnsureSteelFangHoundProfileAsset();
            UpgradeGreyboxGroundMaterialsToFastLitWastelandPalette();
            PopulateCombatEncountersAndShelter(
                chunkCatalog,
                hunterProfile,
                houndProfile,
                enemyBinaryTableAsset,
                scavengeBinaryTableAsset);
            BuildPersistentWorldScene(streamingSettings, chunkCatalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            WorldStreamingLogger.LogInfo(
                ModuleName,
                "5x5（500m x 500m）大世界、03 号掩体、天启初级抹杀者、钢牙猎犬、搜刮物资箱与 PersistentWorld.unity 构建完成。");
        }

        private static void UpdateChunkCatalogRegionNames(WorldChunkCatalog chunkCatalog)
        {
            if (chunkCatalog == null)
            {
                return;
            }

            IReadOnlyList<WorldChunkEntry> entries = chunkCatalog.Entries;
            for (int index = 0; index < entries.Count; index++)
            {
                WorldChunkEntry entry = entries[index];
                if (entry == null)
                {
                    continue;
                }

                string narrativeRegionTitle = WastelandRegionNameResolver.ResolveRegionTitle(entry.Coordinate);
                chunkCatalog.UpsertEntry(
                    entry.Coordinate,
                    narrativeRegionTitle,
                    entry.SceneName,
                    entry.SceneAssetPath);
            }

            EditorUtility.SetDirty(chunkCatalog);
        }

        private static EnemyCombatProfile EnsureDefaultEnemyProfileAsset()
        {
            EnemyCombatProfile existingProfile = AssetDatabase.LoadAssetAtPath<EnemyCombatProfile>(EnemyProfileAssetPath);
            if (existingProfile != null)
            {
                return existingProfile;
            }

            EnemyCombatProfile createdProfile = ScriptableObject.CreateInstance<EnemyCombatProfile>();
            AssetDatabase.CreateAsset(createdProfile, EnemyProfileAssetPath);
            return createdProfile;
        }

        private static EnemyCombatProfile EnsureSteelFangHoundProfileAsset()
        {
            EnemyCombatProfile profile = AssetDatabase.LoadAssetAtPath<EnemyCombatProfile>(SteelFangHoundProfileAssetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<EnemyCombatProfile>();
                AssetDatabase.CreateAsset(profile, SteelFangHoundProfileAssetPath);
            }

            // 钢牙猎犬：高机动快速突袭型机械四足敌人，与人形天启抹杀者形成差异化节奏。
            SerializedObject serializedProfile = new SerializedObject(profile);
            SetSerializedString(serializedProfile, "enemyDisplayName", "钢牙猎犬");
            SetSerializedInt(serializedProfile, "maxHealth", 45);
            SetSerializedInt(serializedProfile, "attackPower", 14);
            SetSerializedInt(serializedProfile, "defencePower", 1);
            SetSerializedFloat(serializedProfile, "detectionRadiusMeters", 16f);
            SetSerializedFloat(serializedProfile, "loseTargetRadiusMeters", 24f);
            SetSerializedFloat(serializedProfile, "attackRangeMeters", 2.0f);
            SetSerializedFloat(serializedProfile, "attackHitRadiusMeters", 2.4f);
            SetSerializedFloat(serializedProfile, "patrolSpeedMetersPerSecond", 3.2f);
            SetSerializedFloat(serializedProfile, "chaseSpeedMetersPerSecond", 5.6f);
            SetSerializedFloat(serializedProfile, "attackWindupSeconds", 0.50f);
            SetSerializedFloat(serializedProfile, "attackRecoverySeconds", 0.65f);
            serializedProfile.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void PopulateCombatEncountersAndShelter(
            WorldChunkCatalog chunkCatalog,
            EnemyCombatProfile hunterProfile,
            EnemyCombatProfile houndProfile,
            TextAsset enemyBinaryTableAsset,
            TextAsset scavengeBinaryTableAsset)
        {
            Material shelterMaterial = GetOrCreateUrpMaterial(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/ShelterWarmBeacon.mat",
                new Color(1.0f, 0.82f, 0.36f, 1f));
            Material enemyBodyMaterial = GetOrCreateUrpMaterial(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/ApocalypseHunterBody.mat",
                new Color(0.20f, 0.22f, 0.25f, 1f));
            Material enemyVisorMaterial = GetOrCreateUrpMaterial(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/ApocalypseHunterVisor.mat",
                new Color(0.16f, 0.66f, 1.0f, 1f));

            // 区块 (0, 0)：03 号掩体安全点 & 后勤宿舍外围 + 应急补给箱（3001）+ 1 个天启初级抹杀者。
            DecorateChunkScene(
                chunkCatalog,
                new WorldChunkCoordinate(0, 0),
                chunkRoot =>
                {
                    WastelandSliceDresser.DressChunkIfApplicable(new WorldChunkCoordinate(0, 0), chunkRoot);
                    CreateShelterCheckpointObject(chunkRoot, new Vector3(50f, 0f, 58f), shelterMaterial);
                    CreateScavengeLootNode(
                        chunkRoot,
                        "ScavengeNode_0_0_EmergencyCache",
                        new Vector3(45f, 0f, 56f),
                        scavengeBinaryTableAsset,
                        lootTableId: 3001,
                        shelterMaterial);
                    CreateApocalypseHunterEnemy(
                        chunkRoot,
                        "ApocalypseHunter_0_0",
                        new Vector3(64f, 1f, 50f),
                        hunterProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1001,
                        visualScale: 1.0f,
                        enemyBodyMaterial,
                        enemyVisorMaterial);
                });

            // 区块 (1, 0)：废墟公路 & 废车阵 + 2 名天启巡逻单位 + 1 只高速钢牙猎犬（1002）+ 军用弹药箱（3002）。
            DecorateChunkScene(
                chunkCatalog,
                new WorldChunkCoordinate(1, 0),
                chunkRoot =>
                {
                    WastelandSliceDresser.DressChunkIfApplicable(new WorldChunkCoordinate(1, 0), chunkRoot);
                    CreateScavengeLootNode(
                        chunkRoot,
                        "ScavengeNode_1_0_HighwayAmmoBox",
                        new Vector3(48f, 0f, 46f),
                        scavengeBinaryTableAsset,
                        lootTableId: 3002,
                        shelterMaterial);
                    CreateApocalypseHunterEnemy(
                        chunkRoot,
                        "ApocalypseHunter_1_0_West",
                        new Vector3(40f, 1f, 44f),
                        hunterProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1001,
                        visualScale: 1.0f,
                        enemyBodyMaterial,
                        enemyVisorMaterial);
                    CreateSteelFangHoundEnemy(
                        chunkRoot,
                        "SteelFangHound_1_0",
                        new Vector3(60f, 0.55f, 42f),
                        houndProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1002,
                        enemyVisorMaterial);
                    CreateApocalypseHunterEnemy(
                        chunkRoot,
                        "ApocalypseHunter_1_0_East",
                        new Vector3(76f, 1f, 54f),
                        hunterProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1001,
                        visualScale: 1.0f,
                        enemyBodyMaterial,
                        enemyVisorMaterial);
                });

            // 区块 (2, 0)：青岩镇西入口街区废墟 + 钢牙猎犬（1002）+ 五金店工具箱（3003）。
            DecorateChunkScene(
                chunkCatalog,
                new WorldChunkCoordinate(2, 0),
                chunkRoot =>
                {
                    WastelandSliceDresser.DressChunkIfApplicable(new WorldChunkCoordinate(2, 0), chunkRoot);
                    CreateScavengeLootNode(
                        chunkRoot,
                        "ScavengeNode_2_0_HardwareToolbox",
                        new Vector3(30f, 0f, 62f),
                        scavengeBinaryTableAsset,
                        lootTableId: 3003,
                        shelterMaterial);
                    CreateSteelFangHoundEnemy(
                        chunkRoot,
                        "SteelFangHound_2_0",
                        new Vector3(40f, 0.55f, 58f),
                        houndProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1002,
                        enemyVisorMaterial);
                    CreateApocalypseHunterEnemy(
                        chunkRoot,
                        "ApocalypseHunter_2_0",
                        new Vector3(52f, 1f, 48f),
                        hunterProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 1001,
                        visualScale: 1.0f,
                        enemyBodyMaterial,
                        enemyVisorMaterial);
                });

            // 周边巡逻区块 (0, 1) 与 (-1, 0)。
            WorldChunkCoordinate[] extraPatrolCoordinates =
            {
                new WorldChunkCoordinate(0, 1),
                new WorldChunkCoordinate(-1, 0)
            };

            for (int index = 0; index < extraPatrolCoordinates.Length; index++)
            {
                WorldChunkCoordinate coordinate = extraPatrolCoordinates[index];
                DecorateChunkScene(
                    chunkCatalog,
                    coordinate,
                    chunkRoot =>
                    {
                        CreateApocalypseHunterEnemy(
                            chunkRoot,
                            $"ApocalypseHunter_{coordinate.ChunkX}_{coordinate.ChunkZ}",
                            new Vector3(50f, 1f, 38f),
                            hunterProfile,
                            enemyBinaryTableAsset,
                            enemyTableId: 1001,
                            visualScale: 1.0f,
                            enemyBodyMaterial,
                            enemyVisorMaterial);
                    });
            }

            // 区块 (2, 1)：白河断桥前哨 Boss 挑战区（白河断桥重型巡逻机，表 ID=2001）+ 战前补给箱（3004）。
            DecorateChunkScene(
                chunkCatalog,
                new WorldChunkCoordinate(2, 1),
                chunkRoot =>
                {
                    WastelandSliceDresser.DressChunkIfApplicable(new WorldChunkCoordinate(2, 1), chunkRoot);
                    CreateScavengeLootNode(
                        chunkRoot,
                        "ScavengeNode_2_1_OutpostSupply",
                        new Vector3(42f, 0f, 42f),
                        scavengeBinaryTableAsset,
                        lootTableId: 3004,
                        shelterMaterial);

                    GameObject bossZoneObject = new GameObject("BaiHeBridge_BossEncounterZone");
                    bossZoneObject.transform.SetParent(chunkRoot, false);
                    bossZoneObject.transform.localPosition = new Vector3(50f, 0f, 50f);

                    EnemyCombatOrchestrator bossEnemy = CreateApocalypseHunterEnemy(
                        bossZoneObject.transform,
                        "BaiHeHeavyPatrolBoss_2_1",
                        new Vector3(0f, 1.5f, 4f),
                        hunterProfile,
                        enemyBinaryTableAsset,
                        enemyTableId: 2001,
                        visualScale: 1.45f,
                        enemyBodyMaterial,
                        enemyVisorMaterial);

                    BossEncounterZone bossZone = bossZoneObject.AddComponent<BossEncounterZone>();
                    BindSerializedReference(bossZone, "bossEnemy", bossEnemy);
                });
        }

        private static void DecorateChunkScene(
            WorldChunkCatalog chunkCatalog,
            WorldChunkCoordinate coordinate,
            Action<Transform> populateAction)
        {
            if (!chunkCatalog.TryGetEntry(coordinate, out WorldChunkEntry chunkEntry))
            {
                return;
            }

            Scene openedScene = EditorSceneManager.OpenScene(chunkEntry.SceneAssetPath, OpenSceneMode.Single);
            GameObject[] rootObjects = openedScene.GetRootGameObjects();
            Transform chunkRoot = rootObjects.Length > 0 ? rootObjects[0].transform : null;

            if (chunkRoot == null)
            {
                GameObject createdRoot = new GameObject($"ChunkRoot_{coordinate.ChunkX}_{coordinate.ChunkZ}");
                chunkRoot = createdRoot.transform;
            }

            populateAction(chunkRoot);
            EditorSceneManager.SaveScene(openedScene);
        }

        private static void CreateShelterCheckpointObject(
            Transform parentTransform,
            Vector3 localPosition,
            Material shelterMaterial)
        {
            GameObject shelterRoot = new GameObject("Shelter_03_Checkpoint");
            shelterRoot.transform.SetParent(parentTransform, false);
            shelterRoot.transform.localPosition = localPosition;
            shelterRoot.AddComponent<ShelterCheckpoint>();

            GameObject beaconPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beaconPillar.name = "WarmBeaconPillar";
            beaconPillar.transform.SetParent(shelterRoot.transform, false);
            beaconPillar.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            beaconPillar.transform.localScale = new Vector3(0.9f, 1.5f, 0.9f);
            beaconPillar.GetComponent<Renderer>().sharedMaterial = shelterMaterial;

            GameObject warmLightObject = new GameObject("ShelterWarmLight");
            warmLightObject.transform.SetParent(shelterRoot.transform, false);
            warmLightObject.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            Light warmLight = warmLightObject.AddComponent<Light>();
            warmLight.type = LightType.Point;
            warmLight.color = new Color(1.0f, 0.80f, 0.38f, 1f);
            warmLight.range = 14f;
            warmLight.intensity = 3.5f;

            GameObject labelObject = new GameObject("ShelterLabel");
            labelObject.transform.SetParent(shelterRoot.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            TextMesh labelMesh = labelObject.AddComponent<TextMesh>();
            labelMesh.text = "03 号掩体安全点";
            labelMesh.anchor = TextAnchor.MiddleCenter;
            labelMesh.alignment = TextAlignment.Center;
            labelMesh.characterSize = 0.28f;
            labelMesh.fontSize = 40;
            labelMesh.color = new Color(1.0f, 0.88f, 0.52f, 1f);
        }

        private static EnemyCombatOrchestrator CreateApocalypseHunterEnemy(
            Transform parentTransform,
            string enemyObjectName,
            Vector3 localPosition,
            EnemyCombatProfile hunterProfile,
            TextAsset enemyBinaryTableAsset,
            int enemyTableId,
            float visualScale,
            Material bodyMaterial,
            Material visorMaterial)
        {
            GameObject enemyObject = new GameObject(enemyObjectName);
            enemyObject.transform.SetParent(parentTransform, false);
            enemyObject.transform.localPosition = localPosition;
            enemyObject.transform.localScale = Vector3.one * visualScale;
            enemyObject.tag = Consts.Tags.CanHit;

            CapsuleCollider hurtbox = enemyObject.AddComponent<CapsuleCollider>();
            hurtbox.height = 2.0f;
            hurtbox.radius = 0.55f;
            hurtbox.center = Vector3.zero;

            GameObject bodyVisual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyVisual.name = "HunterChassis";
            bodyVisual.transform.SetParent(enemyObject.transform, false);
            bodyVisual.transform.localPosition = Vector3.zero;
            UnityEngine.Object.DestroyImmediate(bodyVisual.GetComponent<Collider>());
            Renderer bodyRenderer = bodyVisual.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = bodyMaterial;

            GameObject visorVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visorVisual.name = "HunterVisorAndBlade";
            visorVisual.transform.SetParent(enemyObject.transform, false);
            visorVisual.transform.localPosition = new Vector3(0f, 0.45f, 0.45f);
            visorVisual.transform.localScale = new Vector3(0.65f, 0.25f, 0.35f);
            UnityEngine.Object.DestroyImmediate(visorVisual.GetComponent<Collider>());
            Renderer visorRenderer = visorVisual.GetComponent<Renderer>();
            visorRenderer.sharedMaterial = visorMaterial;

            Renderer syntyEnemyRenderer = WastelandSliceDresser.TryAttachSyntyEnemyVisual(
                enemyObject,
                isBossUnit: enemyTableId == 2001);

            EnemyVisualTelegraphFeedback visualFeedback = enemyObject.AddComponent<EnemyVisualTelegraphFeedback>();
            BindSerializedReference(visualFeedback, "bodyRenderer", syntyEnemyRenderer != null ? syntyEnemyRenderer : bodyRenderer);
            BindSerializedReference(visualFeedback, "visorOrWeaponRenderer", visorRenderer);

            EnemyCombatOrchestrator enemyOrchestrator = enemyObject.AddComponent<EnemyCombatOrchestrator>();
            BindSerializedReference(enemyOrchestrator, "enemyCombatBinaryTableAsset", enemyBinaryTableAsset);
            BindSerializedInt(enemyOrchestrator, "enemyTableId", enemyTableId);
            BindSerializedReference(enemyOrchestrator, "combatProfile", hunterProfile);
            BindSerializedReference(enemyOrchestrator, "visualFeedback", visualFeedback);
            BindSerializedReference(enemyOrchestrator, "hurtboxCollider", hurtbox);
            return enemyOrchestrator;
        }

        private static EnemyCombatOrchestrator CreateSteelFangHoundEnemy(
            Transform parentTransform,
            string enemyObjectName,
            Vector3 localPosition,
            EnemyCombatProfile houndProfile,
            TextAsset enemyBinaryTableAsset,
            int enemyTableId,
            Material visorMaterial)
        {
            GameObject enemyObject = new GameObject(enemyObjectName);
            enemyObject.transform.SetParent(parentTransform, false);
            enemyObject.transform.localPosition = localPosition;
            enemyObject.tag = Consts.Tags.CanHit;

            CapsuleCollider hurtbox = enemyObject.AddComponent<CapsuleCollider>();
            hurtbox.direction = 2; // 沿 Z 轴横向贴合四足躯干
            hurtbox.height = 1.45f;
            hurtbox.radius = 0.45f;
            hurtbox.center = new Vector3(0f, 0.05f, 0.05f);

            WastelandSliceDresser.CreateSteelFangHoundVisual(
                enemyObject,
                visorMaterial,
                out Renderer bodyRenderer,
                out Renderer visorRenderer);

            EnemyVisualTelegraphFeedback visualFeedback = enemyObject.AddComponent<EnemyVisualTelegraphFeedback>();
            BindSerializedReference(visualFeedback, "bodyRenderer", bodyRenderer);
            BindSerializedReference(visualFeedback, "visorOrWeaponRenderer", visorRenderer);

            EnemyCombatOrchestrator enemyOrchestrator = enemyObject.AddComponent<EnemyCombatOrchestrator>();
            BindSerializedReference(enemyOrchestrator, "enemyCombatBinaryTableAsset", enemyBinaryTableAsset);
            BindSerializedInt(enemyOrchestrator, "enemyTableId", enemyTableId);
            BindSerializedReference(enemyOrchestrator, "combatProfile", houndProfile);
            BindSerializedReference(enemyOrchestrator, "visualFeedback", visualFeedback);
            BindSerializedReference(enemyOrchestrator, "hurtboxCollider", hurtbox);
            return enemyOrchestrator;
        }

        private static void CreateScavengeLootNode(
            Transform parentTransform,
            string nodeName,
            Vector3 localPosition,
            TextAsset scavengeBinaryTableAsset,
            int lootTableId,
            Material beaconMaterial)
        {
            GameObject nodeObject = new GameObject(nodeName);
            nodeObject.transform.SetParent(parentTransform, false);
            nodeObject.transform.localPosition = localPosition;

            WastelandSliceDresser.TryAttachScavengeCrateVisual(nodeObject.transform, lootTableId);

            // 未搜刮时箱体上方悬浮暖金色微光菱形信标，搜刮后自动熄灭。
            GameObject beaconObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beaconObject.name = "ScavengeAvailableBeacon";
            UnityEngine.Object.DestroyImmediate(beaconObject.GetComponent<Collider>());
            beaconObject.transform.SetParent(nodeObject.transform, false);
            beaconObject.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            beaconObject.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            beaconObject.transform.localScale = Vector3.one * 0.24f;
            beaconObject.GetComponent<Renderer>().sharedMaterial = beaconMaterial;

            WastelandScavengeNode scavengeNode = nodeObject.AddComponent<WastelandScavengeNode>();
            BindSerializedReference(scavengeNode, "scavengeBinaryTableAsset", scavengeBinaryTableAsset);
            BindSerializedInt(scavengeNode, "lootTableId", lootTableId);
            BindSerializedReference(scavengeNode, "availableBeaconVisual", beaconObject);
        }

        private static void BuildPersistentWorldScene(
            WorldStreamingSettings streamingSettings,
            WorldChunkCatalog chunkCatalog)
        {
            Scene persistentScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. 调整太阳光、柔和背光补光与雾效为《废土中的正义》灰白天光 + 陶瓷灰褐尘雾基调。
            Light directionalLight = UnityEngine.Object.FindObjectOfType<Light>();
            if (directionalLight != null)
            {
                directionalLight.color = new Color(0.95f, 0.94f, 0.91f, 1f);
                directionalLight.intensity = 1.35f;
                directionalLight.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
            }

            // 增加一盏无阴影反向柔光，防止 URP/FastLit 建筑背光面与暗色装甲陷入纯黑。
            GameObject fillLightObject = new GameObject("WastelandSkyFillLight");
            Light fillLight = fillLightObject.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.76f, 0.80f, 0.85f, 1f);
            fillLight.intensity = 0.55f;
            fillLight.shadows = LightShadows.None;
            fillLightObject.transform.rotation = Quaternion.Euler(35f, 145f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.60f, 0.62f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.74f, 0.75f, 1f);
            RenderSettings.fogDensity = 0.0065f;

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
            PlayerRespawnOrchestrator respawnOrchestrator =
                orchestratorRoot.AddComponent<PlayerRespawnOrchestrator>();
            DeathDecisionOrchestrator deathDecisionOrchestrator =
                orchestratorRoot.AddComponent<DeathDecisionOrchestrator>();
            DeathDecisionOverlayUi deathDecisionOverlayUi =
                orchestratorRoot.AddComponent<DeathDecisionOverlayUi>();
            WastelandExplorationHudOverlay explorationHudOverlay =
                orchestratorRoot.AddComponent<WastelandExplorationHudOverlay>();
            WastelandCombatAudioOrchestrator combatAudioOrchestrator =
                orchestratorRoot.AddComponent<WastelandCombatAudioOrchestrator>();
            CombatHitFeedbackOrchestrator combatHitFeedbackOrchestrator =
                orchestratorRoot.AddComponent<CombatHitFeedbackOrchestrator>();

            // 3. 实例化 BoxSouls Player1 预制体并挂接原点漂移、受击保护与高熵合金/机甲状态组件。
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
            PlayerCombatResilienceController combatResilience =
                playerInstance.AddComponent<PlayerCombatResilienceController>();
            PlayerEconomyAndMechState economyAndMechState =
                playerInstance.AddComponent<PlayerEconomyAndMechState>();
            WastelandSliceDresser.TryAttachSyntyPlayerVisual(playerControl);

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
            CinemachineCameraMicroShakeExtension cameraMicroShakeExtension =
                virtualCameraObject.AddComponent<CinemachineCameraMicroShakeExtension>();

            // 5. 装配 Apocalypse HUD UGUI 换肤主界面（兼容 BoxSouls PlayerUIControl，无本地商业素材时自动安全回退）。
            ApocalypseHudSkinBuilder.BuildAndWireApocalypseHudCanvas(
                playerControl,
                combatResilience,
                economyAndMechState,
                deathDecisionOrchestrator,
                worldStreamingOrchestrator);

            // 5.5 如本机已安装 SimpleMCPBridge，自动挂载 MCPBridge 预制体便于 PlayMode 一键连桥试玩。
            GameObject mcpBridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(McpBridgePrefabPath);
            if (mcpBridgePrefab != null)
            {
                GameObject bridgeInstance = (GameObject)PrefabUtility.InstantiatePrefab(mcpBridgePrefab);
                bridgeInstance.name = "SimpleMCPBridge";
            }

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

            BindSerializedReference(combatResilience, "playerControl", playerControl);
            BindSerializedReference(respawnOrchestrator, "worldStreamingOrchestrator", worldStreamingOrchestrator);
            BindSerializedReference(respawnOrchestrator, "floatingOriginOrchestrator", floatingOriginOrchestrator);
            BindSerializedReference(respawnOrchestrator, "playerControl", playerControl);
            BindSerializedReference(respawnOrchestrator, "playerCombatResilience", combatResilience);

            BindSerializedReference(deathDecisionOrchestrator, "playerCombatResilience", combatResilience);
            BindSerializedReference(deathDecisionOrchestrator, "playerEconomyAndMechState", economyAndMechState);
            BindSerializedReference(deathDecisionOrchestrator, "playerRespawnOrchestrator", respawnOrchestrator);
            BindSerializedReference(deathDecisionOverlayUi, "deathDecisionOrchestrator", deathDecisionOrchestrator);
            BindSerializedReference(deathDecisionOverlayUi, "playerEconomyAndMechState", economyAndMechState);
            BindSerializedReference(explorationHudOverlay, "worldStreamingOrchestrator", worldStreamingOrchestrator);

            BindSerializedReference(combatAudioOrchestrator, "playerControl", playerControl);
            BindSerializedReference(combatAudioOrchestrator, "playerCombatResilience", combatResilience);
            BindSerializedReference(combatAudioOrchestrator, "playerRespawnOrchestrator", respawnOrchestrator);

            Material powerVfxSparkMaterial = GetOrCreatePowerVfxHitSparkMaterial();
            BindSerializedReference(combatHitFeedbackOrchestrator, "playerControl", playerControl);
            BindSerializedReference(combatHitFeedbackOrchestrator, "playerCombatResilience", combatResilience);
            BindSerializedReference(combatHitFeedbackOrchestrator, "cameraMicroShakeExtension", cameraMicroShakeExtension);
            BindSerializedReference(combatHitFeedbackOrchestrator, "hitSparkMaterial", powerVfxSparkMaterial);

            EditorSceneManager.SaveScene(persistentScene, PersistentScenePath);
            SetSceneAsPrimaryInBuildSettings(PersistentScenePath);
        }

        private static void UpgradeGreyboxGroundMaterialsToFastLitWastelandPalette()
        {
            Shader fastLitShader = Shader.Find("URP/FastLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (fastLitShader == null)
            {
                return;
            }

            ApplyWastelandSoilStyle(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/GreyboxGroundLight.mat",
                fastLitShader,
                new Color(0.56f, 0.54f, 0.50f, 1f));
            ApplyWastelandSoilStyle(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/GreyboxGroundDark.mat",
                fastLitShader,
                new Color(0.48f, 0.46f, 0.43f, 1f));
        }

        private static void ApplyWastelandSoilStyle(string materialPath, Shader targetShader, Color soilColor)
        {
            Material groundMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (groundMaterial == null)
            {
                return;
            }

            groundMaterial.shader = targetShader;
            if (groundMaterial.HasProperty("_Color"))
            {
                groundMaterial.SetColor("_Color", soilColor);
            }
            if (groundMaterial.HasProperty("_BaseColor"))
            {
                groundMaterial.SetColor("_BaseColor", soilColor);
            }
            if (groundMaterial.HasProperty("_Metallic"))
            {
                groundMaterial.SetFloat("_Metallic", 0.04f);
            }
            if (groundMaterial.HasProperty("_Smoothness"))
            {
                groundMaterial.SetFloat("_Smoothness", 0.14f);
            }

            EditorUtility.SetDirty(groundMaterial);
        }

        private static Material GetOrCreateUrpMaterial(string materialAssetPath, Color baseColor)
        {
            Material existingMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialAssetPath);
            if (existingMaterial != null)
            {
                return existingMaterial;
            }

            Shader targetShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material createdMaterial = new Material(targetShader);
            if (createdMaterial.HasProperty("_BaseColor"))
            {
                createdMaterial.SetColor("_BaseColor", baseColor);
            }
            else if (createdMaterial.HasProperty("_Color"))
            {
                createdMaterial.SetColor("_Color", baseColor);
            }

            AssetDatabase.CreateAsset(createdMaterial, materialAssetPath);
            return createdMaterial;
        }

        private static Material GetOrCreatePowerVfxHitSparkMaterial()
        {
            const string vfxFolder = "Assets/FeiTuGameWorld/Data/VfxMaterials";
            if (!AssetDatabase.IsValidFolder(vfxFolder))
            {
                AssetDatabase.CreateFolder("Assets/FeiTuGameWorld/Data", "VfxMaterials");
            }

            Shader targetShader = Shader.Find("FX/PowerVFX") ??
                                  Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                                  Shader.Find("Particles/Standard Unlit");

            Material sparkMaterial = AssetDatabase.LoadAssetAtPath<Material>(PowerVfxHitSparkMaterialPath);
            if (sparkMaterial == null)
            {
                sparkMaterial = new Material(targetShader);
                AssetDatabase.CreateAsset(sparkMaterial, PowerVfxHitSparkMaterialPath);
            }
            else if (targetShader != null && sparkMaterial.shader != targetShader)
            {
                sparkMaterial.shader = targetShader;
            }

            if (sparkMaterial.HasProperty("_Color"))
            {
                sparkMaterial.SetColor("_Color", new Color(2.0f, 1.35f, 0.48f, 1f));
            }

            if (sparkMaterial.HasProperty("_ColorScale"))
            {
                sparkMaterial.SetFloat("_ColorScale", 2.0f);
            }

            if (sparkMaterial.HasProperty("_PremultiVertexColor"))
            {
                sparkMaterial.SetInt("_PremultiVertexColor", 1);
            }

            if (sparkMaterial.HasProperty("_SrcMode"))
            {
                sparkMaterial.SetInt("_SrcMode", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }

            if (sparkMaterial.HasProperty("_DstMode"))
            {
                sparkMaterial.SetInt("_DstMode", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }

            if (sparkMaterial.HasProperty("_StencilComp"))
            {
                sparkMaterial.SetFloat("_StencilComp", (float)UnityEngine.Rendering.CompareFunction.Always);
            }

            sparkMaterial.EnableKeyword("MIN_VERSION");

            if (sparkMaterial.HasProperty("_CullMode"))
            {
                sparkMaterial.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Off);
            }

            if (sparkMaterial.HasProperty("_ZWriteMode"))
            {
                sparkMaterial.SetInt("_ZWriteMode", 0);
            }

            EditorUtility.SetDirty(sparkMaterial);
            return sparkMaterial;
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

        private static void BindSerializedInt(
            UnityEngine.Object targetObject,
            string fieldName,
            int intValue)
        {
            SerializedObject serializedObject = new SerializedObject(targetObject);
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.intValue = intValue;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetSerializedString(SerializedObject serializedObject, string fieldName, string value)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.stringValue = value;
            }
        }

        private static void SetSerializedInt(SerializedObject serializedObject, string fieldName, int value)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        private static void SetSerializedFloat(SerializedObject serializedObject, string fieldName, float value)
        {
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property != null)
            {
                property.floatValue = value;
            }
        }
    }
}
