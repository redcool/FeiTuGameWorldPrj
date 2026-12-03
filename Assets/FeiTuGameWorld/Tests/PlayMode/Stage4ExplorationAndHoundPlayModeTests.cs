using System.Collections;
using BoxSouls;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.WorldIntegration;
using FTGameWorld.Coordinates;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FeiTuGameWorld.PlayModeTests
{
    /// <summary>
    /// 阶段 4 探索玩法、废土武器手骨绑定、搜刮物资箱与钢牙猎犬端到端验收测试。
    /// 验证：
    /// 1) 主角旧测试双剑网格被关闭，且 Synty 废土武器成功绑定至手骨；
    /// 2) 03 号掩体应急补给箱（ID=3001）搜刮发放 +25 高熵合金且不可重复刷取；
    /// 3) 跨入区块 (1, 0) 时探索 HUD 区域横幅切换为“废墟公路 · 废车阵”；
    /// 4) 钢牙猎犬（ID=1002，HP=45，掉落 10 高熵合金）从二进制表正确加载并在击杀后发放合金。
    /// </summary>
    public sealed class Stage4ExplorationAndHoundPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator Stage4_WeaponBindingScavengeRegionHudAndSteelFangHoundAllWorkEndToEnd()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOperation);
            yield return loadOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            FloatingOriginOrchestrator floatingOriginOrchestrator = Object.FindObjectOfType<FloatingOriginOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            WastelandExplorationHudOverlay explorationHudOverlay = Object.FindObjectOfType<WastelandExplorationHudOverlay>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();
            PlayerEconomyAndMechState economyAndMechState = playerControl.GetComponent<PlayerEconomyAndMechState>();

            Assert.IsNotNull(explorationHudOverlay, "PersistentWorld 缺少 WastelandExplorationHudOverlay。");

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk,
                "初始区块 (0, 0) 未就绪。");

            yield return null;

            // 1. 验收废土武器手骨绑定与旧测试剑网格隐藏（本地存在 Synty 视觉时触发）。
            SyntyWeaponVisualBinder weaponBinder = playerControl.GetComponent<SyntyWeaponVisualBinder>();
            if (weaponBinder != null)
            {
                Assert.IsTrue(weaponBinder.AreWeaponsAttachedToHands, "Synty 废土近战武器应已绑定到角色手骨。");
                AssertAllRenderersDisabled(playerControl.playerWeaponControl.leftHandWeaponInfo?.weaponInst, "左手旧测试剑");
                AssertAllRenderersDisabled(playerControl.playerWeaponControl.rightHandWeaponInfo?.weaponInst, "右手旧测试剑");
            }

            // 2. 验收区块 (0, 0) 区域横幅与 3001 应急补给箱搜刮闭环。
            Assert.AreEqual("03 号掩体 · 后勤宿舍外围", explorationHudOverlay.CurrentRegionTitle);

            WastelandScavengeNode shelterCacheNode = FindScavengeNodeById(3001);
            Assert.IsNotNull(shelterCacheNode, "区块 (0, 0) 缺少 ID=3001 应急补给箱。");
            Assert.AreEqual(25, shelterCacheNode.HighEntropyAlloyReward, "3001 补给箱应从 ScavengeLootTable.bytes 读取 25 合金。");

            int alloyBeforeScavenge = economyAndMechState.HighEntropyAlloyBalance;
            Assert.IsTrue(shelterCacheNode.TryScavenge(), "首次搜刮应成功。");
            Assert.AreEqual(alloyBeforeScavenge + 25, economyAndMechState.HighEntropyAlloyBalance);
            Assert.IsFalse(shelterCacheNode.TryScavenge(), "重复搜刮同一物资箱必须被拒绝。");
            Assert.AreEqual(alloyBeforeScavenge + 25, economyAndMechState.HighEntropyAlloyBalance);

            // 3. 前往区块 (1, 0) 废墟公路，验证区域横幅切换与钢牙猎犬（ID=1002）战斗掉落。
            Vector3 highwayUnityPosition = WorldCoordinateConverter.LogicalToUnityPosition(
                new LogicalWorldPosition(150d, 0.5d, 50d),
                floatingOriginOrchestrator.OriginChunkCoordinate,
                streamingOrchestrator.StreamingSettings.ChunkSizeMeters);

            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            playerRigidbody.velocity = Vector3.zero;
            playerRigidbody.position = highwayUnityPosition;
            playerControl.transform.position = highwayUnityPosition;
            Physics.SyncTransforms();

            floatingOriginOrchestrator.EvaluateAndExecuteShiftIfNeeded();
            streamingOrchestrator.ForceEvaluateStreamingNow();

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(new WorldChunkCoordinate(1, 0)) &&
                      FindEnemyByTableId(1002) != null,
                "区块 (1, 0) 或钢牙猎犬（ID=1002）未在超时内加载。");

            yield return null;
            Assert.AreEqual("废墟公路 · 废车阵", explorationHudOverlay.CurrentRegionTitle);

            EnemyCombatOrchestrator steelFangHound = FindEnemyByTableId(1002);
            Assert.IsNotNull(steelFangHound);
            Assert.AreEqual(45, steelFangHound.characterStats.maxHp, "钢牙猎犬生命值应从 EnemyCombatTable.bytes 读取为 45。");
            Assert.AreEqual(10, steelFangHound.DropHighEntropyAlloy, "钢牙猎犬掉落高熵合金应为 10。");

            int alloyBeforeHoundKill = economyAndMechState.HighEntropyAlloyBalance;
            steelFangHound.OnDamage(new CharacterStats { attack = 120, impale = 10 });
            Assert.IsTrue(steelFangHound.IsDead, "钢牙猎犬承受致命伤害后应进入死亡状态。");
            Assert.AreEqual(
                alloyBeforeHoundKill + 10,
                economyAndMechState.HighEntropyAlloyBalance,
                "击杀钢牙猎犬应发放 +10 高熵合金。");
        }

        private static void AssertAllRenderersDisabled(Transform weaponInstanceTransform, string debugLabel)
        {
            if (weaponInstanceTransform == null)
            {
                return;
            }

            Renderer[] renderers = weaponInstanceTransform.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int index = 0; index < renderers.Length; index++)
            {
                Assert.IsFalse(renderers[index].enabled, $"{debugLabel} 渲染器 {renderers[index].name} 应保持关闭。");
            }
        }

        private static WastelandScavengeNode FindScavengeNodeById(int targetLootId)
        {
            WastelandScavengeNode[] nodes = Object.FindObjectsOfType<WastelandScavengeNode>();
            for (int index = 0; index < nodes.Length; index++)
            {
                if (nodes[index].LootTableId == targetLootId)
                {
                    return nodes[index];
                }
            }

            return null;
        }

        private static EnemyCombatOrchestrator FindEnemyByTableId(int targetEnemyTableId)
        {
            EnemyCombatOrchestrator[] enemies = Object.FindObjectsOfType<EnemyCombatOrchestrator>();
            for (int index = 0; index < enemies.Length; index++)
            {
                if (enemies[index].EnemyTableId == targetEnemyTableId)
                {
                    return enemies[index];
                }
            }

            return null;
        }

        private static IEnumerator WaitUntilOrFail(System.Func<bool> condition, string timeoutMessage)
        {
            float elapsedSeconds = 0f;
            while (!condition())
            {
                elapsedSeconds += Time.unscaledDeltaTime;
                if (elapsedSeconds >= TimeoutSeconds)
                {
                    Assert.Fail($"{timeoutMessage}（超时 {TimeoutSeconds}s）");
                }

                yield return null;
            }
        }
    }
}
