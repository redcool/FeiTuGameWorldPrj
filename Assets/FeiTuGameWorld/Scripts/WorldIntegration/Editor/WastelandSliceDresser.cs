using System;
using BoxSouls;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using UnityEditor;
using UnityEngine;

namespace FeiTuGameWorld.WorldIntegration.Editor
{
    /// <summary>
    /// 《废土中的正义》阶段 3B 实景切片精装器（Synty Polygon Low-Poly + PowerXXX 高性能 Shader）。
    /// 当本地 ExternalArt 目录存在 Synty 资源时，自动精装前四章 4 区块路线与主角/敌人角色外观；
    /// 若在未导入商业资源的远端环境构建，则安全回退为灰盒占位且零报错。
    /// </summary>
    public static class WastelandSliceDresser
    {
        private const string ModuleName = nameof(WastelandSliceDresser);
        private const string ExternalArtRoot = "Assets/FeiTuGameWorld/ExternalArt";

        // 角色、武器与控制器路径
        private const string PlayerVisualPrefabPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Characters/SM_Chr_Hunter_Male_01.prefab";
        private const string EnemyVisualPrefabPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Characters/SM_Chr_RiotCop_Male_01.prefab";
        private const string MacheteWeaponPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Weapons/Melee/SM_Wep_Melee_Machete_01.prefab";
        private const string PipeWrenchWeaponPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Weapons/Melee/SM_Wep_PipeWrench_01.prefab";
        private const string BoxManControllerPath = "Assets/BoxSouls/AnimControl/BoxMan.controller";
        private const string DummyEnemyControllerPath = "Assets/BoxSouls/AnimControl/DummyEnemy.controller";

        // 搜刮物资箱与弹坑点缀资产
        private const string AmmoCratePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Item/SM_Item_Ammo_Crate_01.prefab";
        private const string MilitaryAmmoBoxPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Props/Military/SM_Prop_AmmoBox_01.prefab";
        private const string ToolBoxPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Props/SM_Prop_ToolBox_01.prefab";
        private const string CraterEnvPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Environment/SM_Env_Crater_01.prefab";

        // 区块 (0, 0)：03 号掩体 & 后勤宿舍外围
        private const string BunkerEntrancePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_Bunker_Entrance_01.prefab";
        private const string BarracksIntactPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Buildings/SM_Bld_Barracks_01.prefab";
        private const string BarracksDestroyedPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Buildings/SM_Bld_Barracks_Destroyed_01.prefab";
        private const string CamoTentPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Buildings/SM_Bld_CamoNet_Tent_01.prefab";
        private const string ConcreteBarricadePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Props/SM_Prop_Barricade_Concrete_01.prefab";
        private const string ArmyTruckPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Army_Truck_01.prefab";

        // 区块 (1, 0)：废墟公路 & 废车阵
        private const string RoadStraightPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_Road_01.prefab";
        private const string RoadVariantPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_Road_02.prefab";
        private const string WreckCarPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Car_Medium_01.prefab";
        private const string PrisonBusPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Prison_Bus_01.prefab";
        private const string BigRigPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_BigRig_01.prefab";
        private const string AmbulancePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Ambulance_01.prefab";
        private const string MetalBarricadePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Props/SM_Prop_Barricade_Metal_01.prefab";
        private const string RubblePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_Rubble_Pebbles_01.prefab";

        // 区块 (2, 0)：青岩镇西入口街区废墟
        private const string AutoRepairPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Buildings/SM_Bld_AutoRepair_01.prefab";
        private const string ShopLargePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Buildings/SM_Bld_Shop_Large_01.prefab";
        private const string ShopMediumPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Buildings/SM_Bld_Shop_Medium_01.prefab";
        private const string ApartmentPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Buildings/SM_Bld_Apartment_01.prefab";
        private const string DestroyedBuildingPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Buildings/SM_Bld_Destroyed_01.prefab";
        private const string UteVehiclePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Ute_01.prefab";
        private const string MuscleVehiclePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Vehicles/SM_Veh_Muscle_01.prefab";

        // 区块 (2, 1)：白河断桥前哨 Boss 场
        private const string BridgeMainPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_Bridge_01.prefab";
        private const string CanalBridgePath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_StormCanal_Bridge_01.prefab";
        private const string BridgePillarPath = ExternalArtRoot + "/PolygonApocalypse/Prefabs/Environment/SM_Env_StormCanal_Bridge_Pillar_01.prefab";
        private const string ControlTowerDestroyedPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Buildings/SM_Bld_ControlTower_Destroyed_01.prefab";
        private const string MilitaryApcPath = ExternalArtRoot + "/PolygonMilitary/Prefabs/Vehicles/SM_Veh_APC_01.prefab";

        public static bool HasLocalSyntyAssets =>
            AssetDatabase.IsValidFolder(ExternalArtRoot + "/PolygonApocalypse");

        public static void DressChunkIfApplicable(WorldChunkCoordinate coordinate, Transform chunkRoot)
        {
            if (!HasLocalSyntyAssets || chunkRoot == null)
            {
                return;
            }

            if (coordinate == new WorldChunkCoordinate(0, 0))
            {
                DressShelterZeroThreeChunk(chunkRoot);
            }
            else if (coordinate == new WorldChunkCoordinate(1, 0))
            {
                DressWastelandHighwayChunk(chunkRoot);
            }
            else if (coordinate == new WorldChunkCoordinate(2, 0))
            {
                DressQingYanTownWestChunk(chunkRoot);
            }
            else if (coordinate == new WorldChunkCoordinate(2, 1))
            {
                DressBaiHeBrokenBridgeChunk(chunkRoot);
            }
        }

        /// <summary>
        /// 用 Synty Polygon 废土求生者（+ 红披风标识）替换 boxMan 盒体视觉，零侵入保留 BoxSouls 骨架与控制。
        /// </summary>
        public static bool TryAttachSyntyPlayerVisual(PlayerControl playerControl)
        {
            if (!HasLocalSyntyAssets || playerControl == null)
            {
                return false;
            }

            GameObject visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerVisualPrefabPath);
            if (visualPrefab == null)
            {
                return false;
            }

            Animator sourceAnimator = playerControl.GetComponentInChildren<Animator>();
            Renderer[] originalRenderers = playerControl.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int index = 0; index < originalRenderers.Length; index++)
            {
                // 隐藏旧 boxMan 全部原始网格（保留其碰撞体与脚本，避免出现穿模或浮空测试剑）。
                originalRenderers[index].enabled = false;
            }

            GameObject visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, playerControl.transform);
            visualInstance.name = "SyntyLinChuanVisual";
            visualInstance.transform.localPosition = Vector3.zero;
            visualInstance.transform.localRotation = Quaternion.identity;
            visualInstance.transform.localScale = Vector3.one;

            Animator visualAnimator = visualInstance.GetComponent<Animator>();
            RuntimeAnimatorController boxManController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BoxManControllerPath);
            if (visualAnimator != null && boxManController != null)
            {
                visualAnimator.runtimeAnimatorController = boxManController;
                visualAnimator.applyRootMotion = false;
            }

            AnimatorStateMirror stateMirror = playerControl.gameObject.AddComponent<AnimatorStateMirror>();
            stateMirror.Configure(sourceAnimator, visualAnimator);

            Transform rightMacheteTransform = InstantiateVisualWeapon(
                MacheteWeaponPath,
                "WastelandRightMacheteVisual",
                visualInstance.transform);
            Transform leftWrenchTransform = InstantiateVisualWeapon(
                PipeWrenchWeaponPath,
                "WastelandLeftWrenchVisual",
                visualInstance.transform);

            SyntyWeaponVisualBinder weaponBinder = playerControl.gameObject.AddComponent<SyntyWeaponVisualBinder>();
            weaponBinder.Configure(playerControl, visualAnimator, rightMacheteTransform, leftWrenchTransform);

            AttachCrimsonCloakAccent(visualInstance.transform);

            WorldStreamingLogger.LogInfo(ModuleName, "已为 Player1 装配 Synty 求生者外观（含红披风与废土近战武器手骨绑定）。");
            return true;
        }

        /// <summary>
        /// 搭建低多边形“钢牙猎犬”机械四足原型视觉，清晰区分人形天启抹杀者并支持受击/前摇变色。
        /// </summary>
        public static void CreateSteelFangHoundVisual(
            GameObject enemyRoot,
            Material visorMaterial,
            out Renderer bodyRenderer,
            out Renderer visorRenderer)
        {
            GameObject houndVisualRoot = new GameObject("SteelFangHoundVisual");
            houndVisualRoot.transform.SetParent(enemyRoot.transform, false);
            houndVisualRoot.transform.localPosition = Vector3.zero;

            Material chassisMaterial = GetOrCreatePbr1Material(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/SteelFangHoundChassis.mat",
                new Color(0.18f, 0.20f, 0.23f, 1f),
                metallic: 0.65f,
                smoothness: 0.35f);
            Material jointMaterial = GetOrCreatePbr1Material(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/SteelFangHoundJoint.mat",
                new Color(0.36f, 0.34f, 0.31f, 1f),
                metallic: 0.50f,
                smoothness: 0.25f);

            // 低矮装甲躯干与背脊能量舱
            GameObject torso = CreateVisualPrimitive(
                PrimitiveType.Cube,
                "HoundArmoredTorso",
                houndVisualRoot.transform,
                new Vector3(0f, 0.02f, 0f),
                Vector3.zero,
                new Vector3(0.44f, 0.34f, 1.04f),
                chassisMaterial);
            bodyRenderer = torso.GetComponent<Renderer>();

            CreateVisualPrimitive(
                PrimitiveType.Cube,
                "HoundSpinePlate",
                houndVisualRoot.transform,
                new Vector3(0f, 0.22f, -0.06f),
                new Vector3(-6f, 0f, 0f),
                new Vector3(0.30f, 0.12f, 0.72f),
                jointMaterial);

            // 前倾机械犬首与发光扫描目镜（攻击前摇时发红光）
            CreateVisualPrimitive(
                PrimitiveType.Cube,
                "HoundMechanicalHead",
                houndVisualRoot.transform,
                new Vector3(0f, 0.16f, 0.60f),
                new Vector3(12f, 0f, 0f),
                new Vector3(0.34f, 0.26f, 0.42f),
                chassisMaterial);

            GameObject visorObject = CreateVisualPrimitive(
                PrimitiveType.Cube,
                "HoundVisorAndFangs",
                houndVisualRoot.transform,
                new Vector3(0f, 0.18f, 0.80f),
                Vector3.zero,
                new Vector3(0.32f, 0.10f, 0.10f),
                visorMaterial);
            visorRenderer = visorObject.GetComponent<Renderer>();

            // 四条带倾角的机械支撑腿（落底至 localY = -0.55，贴合地面）
            Vector3[] legPositions =
            {
                new Vector3(-0.24f, -0.26f, 0.36f),
                new Vector3(0.24f, -0.26f, 0.36f),
                new Vector3(-0.24f, -0.26f, -0.36f),
                new Vector3(0.24f, -0.26f, -0.36f)
            };
            float[] legPitchAngles = { -14f, -14f, 16f, 16f };

            for (int legIndex = 0; legIndex < legPositions.Length; legIndex++)
            {
                CreateVisualPrimitive(
                    PrimitiveType.Cube,
                    $"HoundMechanicalLeg_{legIndex}",
                    houndVisualRoot.transform,
                    legPositions[legIndex],
                    new Vector3(legPitchAngles[legIndex], 0f, 0f),
                    new Vector3(0.11f, 0.56f, 0.13f),
                    jointMaterial);
            }

            // 尾端雷达天线
            CreateVisualPrimitive(
                PrimitiveType.Cube,
                "HoundTailSensor",
                houndVisualRoot.transform,
                new Vector3(0f, 0.22f, -0.60f),
                new Vector3(-35f, 0f, 0f),
                new Vector3(0.08f, 0.08f, 0.42f),
                jointMaterial);
        }

        /// <summary>
        /// 为废土搜刮物资节点挂载对应 Synty 弹药箱/工具箱外观；无本地商业资源时回退为干净灰盒补给箱。
        /// </summary>
        public static void TryAttachScavengeCrateVisual(Transform scavengeRoot, int lootTableId)
        {
            if (scavengeRoot == null)
            {
                return;
            }

            if (HasLocalSyntyAssets)
            {
                string crateAssetPath = lootTableId switch
                {
                    3002 => MilitaryAmmoBoxPath,
                    3003 => ToolBoxPath,
                    _ => AmmoCratePath
                };

                GameObject cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(crateAssetPath);
                if (cratePrefab != null)
                {
                    GameObject crateInstance = (GameObject)PrefabUtility.InstantiatePrefab(cratePrefab, scavengeRoot);
                    crateInstance.name = "SyntyScavengeCrateVisual";
                    crateInstance.transform.localPosition = Vector3.zero;
                    crateInstance.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                    crateInstance.transform.localScale = Vector3.one * 1.45f;
                    return;
                }
            }

            Material fallbackCrateMaterial = GetOrCreatePbr1Material(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/ScavengeCrateFallback.mat",
                new Color(0.76f, 0.54f, 0.20f, 1f),
                metallic: 0.2f,
                smoothness: 0.25f);
            CreateVisualPrimitive(
                PrimitiveType.Cube,
                "FallbackScavengeCrate",
                scavengeRoot,
                new Vector3(0f, 0.35f, 0f),
                Vector3.zero,
                new Vector3(0.9f, 0.7f, 0.65f),
                fallbackCrateMaterial);
        }

        /// <summary>
        /// 用 Synty 黑色战术机械感角色替换敌人基础胶囊外观，同时保留清晰的天启红蓝前摇视觉提示。
        /// </summary>
        public static Renderer TryAttachSyntyEnemyVisual(GameObject enemyRoot, bool isBossUnit)
        {
            if (!HasLocalSyntyAssets || enemyRoot == null)
            {
                return null;
            }

            GameObject enemyVisualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyVisualPrefabPath);
            if (enemyVisualPrefab == null)
            {
                return null;
            }

            Transform chassisPlaceholder = enemyRoot.transform.Find("HunterChassis");
            if (chassisPlaceholder != null)
            {
                Renderer placeholderRenderer = chassisPlaceholder.GetComponent<Renderer>();
                if (placeholderRenderer != null)
                {
                    placeholderRenderer.enabled = false;
                }
            }

            GameObject visualInstance = (GameObject)PrefabUtility.InstantiatePrefab(enemyVisualPrefab, enemyRoot.transform);
            visualInstance.name = isBossUnit ? "SyntyBossPatrolVisual" : "SyntyApocalypseHunterVisual";
            visualInstance.transform.localPosition = new Vector3(0f, -1.0f, 0f);
            visualInstance.transform.localRotation = Quaternion.identity;
            visualInstance.transform.localScale = Vector3.one;

            Animator enemyAnimator = visualInstance.GetComponent<Animator>();
            RuntimeAnimatorController dummyController =
                AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DummyEnemyControllerPath);
            if (enemyAnimator != null && dummyController != null)
            {
                enemyAnimator.runtimeAnimatorController = dummyController;
                enemyAnimator.applyRootMotion = false;
            }

            // 将发光前摇指示条抬高到头盔护目镜高度，保持读招红光清晰可见。
            Transform visorTransform = enemyRoot.transform.Find("HunterVisorAndBlade");
            if (visorTransform != null)
            {
                visorTransform.localPosition = new Vector3(0f, 0.72f, 0.22f);
                visorTransform.localScale = new Vector3(0.36f, 0.12f, 0.18f);
            }

            return visualInstance.GetComponentInChildren<Renderer>();
        }

        private static void DressShelterZeroThreeChunk(Transform chunkRoot)
        {
            Transform propsRoot = CreateSectionRoot(chunkRoot, "Slice_03ShelterAndBarracks");
            HideGreyboxCenterLandmark(chunkRoot);

            // 03 号掩体入口紧靠安全点北侧，形成醒目归宿地标。
            SpawnAsset(BunkerEntrancePath, propsRoot, new Vector3(50f, 0f, 64f), 180f, 1.15f);
            SpawnAsset(BarracksIntactPath, propsRoot, new Vector3(26f, 0f, 62f), 90f, 1.0f);
            SpawnAsset(BarracksDestroyedPath, propsRoot, new Vector3(74f, 0f, 68f), -90f, 1.0f);
            SpawnAsset(CamoTentPath, propsRoot, new Vector3(36f, 0f, 44f), 25f, 1.0f);
            SpawnAsset(ArmyTruckPath, propsRoot, new Vector3(34f, 0f, 54f), 110f, 1.0f);

            // 掩体防线混凝土路障与通往东侧废墟公路的缺口。
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(44f, 0f, 46f), 0f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(56f, 0f, 46f), 10f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(78f, 0f, 44f), 85f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(78f, 0f, 56f), 95f, 1.0f);
            SpawnAsset(RubblePath, propsRoot, new Vector3(60f, 0f, 42f), 40f, 1.2f);
        }

        private static void DressWastelandHighwayChunk(Transform chunkRoot)
        {
            Transform propsRoot = CreateSectionRoot(chunkRoot, "Slice_WastelandHighway");
            HideGreyboxCenterLandmark(chunkRoot);

            // 东西贯通的废墟主公路（步长 5m 紧密拼接，消除灰缝）。
            for (int tileIndex = 0; tileIndex < 20; tileIndex++)
            {
                string roadAsset = (tileIndex % 2 == 0) ? RoadStraightPath : RoadVariantPath;
                SpawnAsset(roadAsset, propsRoot, new Vector3(2.5f + (tileIndex * 5f), 0.03f, 50f), 90f, 1.0f);
            }

            // 废车阵与伏击掩体，制造清晰的魂类巡逻与拉扯地形。
            SpawnAsset(WreckCarPath, propsRoot, new Vector3(24f, 0f, 46f), 32f, 1.0f);
            SpawnAsset(PrisonBusPath, propsRoot, new Vector3(46f, 0f, 56f), 105f, 1.0f);
            SpawnAsset(BigRigPath, propsRoot, new Vector3(72f, 0f, 43f), -70f, 1.0f);
            SpawnAsset(AmbulancePath, propsRoot, new Vector3(84f, 0f, 58f), 145f, 1.0f);

            SpawnAsset(MetalBarricadePath, propsRoot, new Vector3(36f, 0f, 48f), 80f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(60f, 0f, 52f), 90f, 1.0f);
            SpawnAsset(RubblePath, propsRoot, new Vector3(30f, 0f, 58f), 15f, 1.3f);
            SpawnAsset(RubblePath, propsRoot, new Vector3(66f, 0f, 60f), 120f, 1.4f);
            SpawnAsset(CraterEnvPath, propsRoot, new Vector3(54f, 0.02f, 38f), 30f, 0.9f);
        }

        private static void DressQingYanTownWestChunk(Transform chunkRoot)
        {
            Transform propsRoot = CreateSectionRoot(chunkRoot, "Slice_QingYanTownRuins");
            HideGreyboxCenterLandmark(chunkRoot);

            // 街道骨架 + 五金/汽修铺 + 商铺 + 公寓废墟，还原小说第 3-4 章青岩镇街区氛围。
            for (int tileIndex = 0; tileIndex < 18; tileIndex++)
            {
                SpawnAsset(RoadStraightPath, propsRoot, new Vector3(2.5f + (tileIndex * 5f), 0.03f, 50f), 90f, 1.0f);
            }

            SpawnAsset(AutoRepairPath, propsRoot, new Vector3(28f, 0f, 70f), 180f, 1.0f);
            SpawnAsset(ShopLargePath, propsRoot, new Vector3(58f, 0f, 72f), 180f, 1.0f);
            SpawnAsset(ShopMediumPath, propsRoot, new Vector3(34f, 0f, 28f), 0f, 1.0f);
            SpawnAsset(ApartmentPath, propsRoot, new Vector3(72f, 0f, 26f), 0f, 1.0f);
            SpawnAsset(DestroyedBuildingPath, propsRoot, new Vector3(84f, 0f, 68f), -135f, 1.0f);

            SpawnAsset(UteVehiclePath, propsRoot, new Vector3(44f, 0f, 45f), 20f, 1.0f);
            SpawnAsset(MuscleVehiclePath, propsRoot, new Vector3(66f, 0f, 54f), -155f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(52f, 0f, 60f), 0f, 1.0f);
            SpawnAsset(MetalBarricadePath, propsRoot, new Vector3(22f, 0f, 52f), 90f, 1.0f);
            SpawnAsset(RubblePath, propsRoot, new Vector3(48f, 0f, 36f), 75f, 1.4f);
            SpawnAsset(CraterEnvPath, propsRoot, new Vector3(62f, 0.02f, 40f), -45f, 0.85f);
        }

        private static void DressBaiHeBrokenBridgeChunk(Transform chunkRoot)
        {
            Transform propsRoot = CreateSectionRoot(chunkRoot, "Slice_BaiHeBrokenBridgeBossArena");
            HideGreyboxCenterLandmark(chunkRoot);

            // 白河断桥主体、旧桥墩与损毁控制塔，围合出开阔清晰的 Boss 试炼场。
            SpawnAsset(BridgeMainPath, propsRoot, new Vector3(50f, 0f, 76f), 0f, 1.1f);
            SpawnAsset(CanalBridgePath, propsRoot, new Vector3(50f, 0f, 24f), 180f, 1.0f);
            SpawnAsset(BridgePillarPath, propsRoot, new Vector3(32f, 0f, 76f), 0f, 1.2f);
            SpawnAsset(BridgePillarPath, propsRoot, new Vector3(68f, 0f, 76f), 0f, 1.2f);
            SpawnAsset(ControlTowerDestroyedPath, propsRoot, new Vector3(24f, 0f, 56f), 65f, 1.0f);
            SpawnAsset(MilitaryApcPath, propsRoot, new Vector3(74f, 0f, 52f), -120f, 1.0f);

            // 环绕 Boss 战场的军事防御工事，提供清晰场地边界。
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(36f, 0f, 38f), 40f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(64f, 0f, 38f), -40f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(36f, 0f, 64f), -40f, 1.0f);
            SpawnAsset(ConcreteBarricadePath, propsRoot, new Vector3(64f, 0f, 64f), 40f, 1.0f);
        }

        private static void AttachCrimsonCloakAccent(Transform playerVisualRoot)
        {
            // 《废土中的正义》情感图腾：红披风（在肩背位置挂接醒目暗红披风剪影，第三人称背面辨识度极高）。
            GameObject cloakObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cloakObject.name = "RedCloakEmblem";
            UnityEngine.Object.DestroyImmediate(cloakObject.GetComponent<Collider>());
            cloakObject.transform.SetParent(playerVisualRoot, false);
            cloakObject.transform.localPosition = new Vector3(0f, 1.05f, -0.22f);
            cloakObject.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            cloakObject.transform.localScale = new Vector3(0.46f, 0.85f, 0.05f);

            Material cloakMaterial = GetOrCreateCrimsonCloakMaterial();
            cloakObject.GetComponent<Renderer>().sharedMaterial = cloakMaterial;
        }

        private static Material GetOrCreateCrimsonCloakMaterial()
        {
            return GetOrCreatePbr1Material(
                "Assets/FeiTuGameWorld/Data/GreyboxMaterials/RedCloakEmblem.mat",
                new Color(0.68f, 0.11f, 0.10f, 1f),
                metallic: 0.02f,
                smoothness: 0.15f);
        }

        private static Material GetOrCreatePbr1Material(
            string materialAssetPath,
            Color baseColor,
            float metallic,
            float smoothness)
        {
            Material existingMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialAssetPath);
            if (existingMaterial != null)
            {
                return existingMaterial;
            }

            Shader targetShader = Shader.Find("URP/pbr1") ?? Shader.Find("URP/FastLit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material createdMaterial = new Material(targetShader);
            if (createdMaterial.HasProperty("_Color"))
            {
                createdMaterial.SetColor("_Color", baseColor);
            }
            if (createdMaterial.HasProperty("_BaseColor"))
            {
                createdMaterial.SetColor("_BaseColor", baseColor);
            }
            if (createdMaterial.HasProperty("_Metallic"))
            {
                createdMaterial.SetFloat("_Metallic", metallic);
            }
            if (createdMaterial.HasProperty("_Smoothness"))
            {
                createdMaterial.SetFloat("_Smoothness", smoothness);
            }

            AssetDatabase.CreateAsset(createdMaterial, materialAssetPath);
            return createdMaterial;
        }

        private static Transform InstantiateVisualWeapon(
            string weaponPrefabPath,
            string instanceName,
            Transform parentTransform)
        {
            GameObject weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(weaponPrefabPath);
            if (weaponPrefab == null)
            {
                WorldStreamingLogger.LogWarning(ModuleName, $"未找到废土武器预制体，已跳过：{weaponPrefabPath}");
                return null;
            }

            GameObject weaponInstance = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, parentTransform);
            weaponInstance.name = instanceName;
            weaponInstance.transform.localPosition = Vector3.zero;
            weaponInstance.transform.localRotation = Quaternion.identity;
            weaponInstance.transform.localScale = Vector3.one;

            // 视觉武器仅承担外观呈现，禁用/移除碰撞体避免干扰 BoxSouls 原生 WeaponDamageCollider 判定。
            Collider[] colliders = weaponInstance.GetComponentsInChildren<Collider>(includeInactive: true);
            for (int index = 0; index < colliders.Length; index++)
            {
                colliders[index].enabled = false;
            }

            return weaponInstance.transform;
        }

        private static GameObject CreateVisualPrimitive(
            PrimitiveType primitiveType,
            string objectName,
            Transform parentTransform,
            Vector3 localPosition,
            Vector3 localEulerAngles,
            Vector3 localScale,
            Material material)
        {
            GameObject primitiveObject = GameObject.CreatePrimitive(primitiveType);
            primitiveObject.name = objectName;
            UnityEngine.Object.DestroyImmediate(primitiveObject.GetComponent<Collider>());
            primitiveObject.transform.SetParent(parentTransform, false);
            primitiveObject.transform.localPosition = localPosition;
            primitiveObject.transform.localRotation = Quaternion.Euler(localEulerAngles);
            primitiveObject.transform.localScale = localScale;
            if (material != null)
            {
                primitiveObject.GetComponent<Renderer>().sharedMaterial = material;
            }

            return primitiveObject;
        }

        private static void HideGreyboxCenterLandmark(Transform chunkRoot)
        {
            string[] debugVisualNames =
            {
                "CenterLandmark",
                "ChunkCoordinateLabel",
                "BoundaryPillar_0",
                "BoundaryPillar_1",
                "BoundaryPillar_2",
                "BoundaryPillar_3"
            };

            for (int index = 0; index < debugVisualNames.Length; index++)
            {
                Transform targetTransform = chunkRoot.Find(debugVisualNames[index]);
                if (targetTransform != null)
                {
                    targetTransform.gameObject.SetActive(false);
                }
            }
        }

        private static Transform CreateSectionRoot(Transform chunkRoot, string sectionName)
        {
            GameObject sectionObject = new GameObject(sectionName);
            sectionObject.transform.SetParent(chunkRoot, false);
            sectionObject.transform.localPosition = Vector3.zero;
            return sectionObject.transform;
        }

        private static void SpawnAsset(
            string assetPath,
            Transform parentTransform,
            Vector3 localPosition,
            float yawDegrees,
            float uniformScale)
        {
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefabAsset == null)
            {
                WorldStreamingLogger.LogWarning(ModuleName, $"未找到精装资产，已跳过：{assetPath}");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, parentTransform);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            instance.transform.localScale = Vector3.one * uniformScale;
        }
    }
}
