using System.Collections;
using BoxSouls;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Shelter;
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
    /// 阶段 3A 适中难度双模式死亡选项全分支端到端验收测试。
    /// 验证：
    /// 1) 野外驾驶机甲 + 高熵合金充足 → 原地复活扣费并保持原地满血；
    /// 2) 白河断桥 Boss 战（二进制表 ID=2001，HP=180）死亡 → 选择“重来”重置 Boss 与落位；
    /// 3) Boss 战再次死亡 → 选择“蛰伏”退出 Boss 战并回到 03 号掩体安全点。
    /// </summary>
    public sealed class DeathDecisionAndEconomyPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator DualModeDeathChoices_FieldMechReviveAndBossRetryAndRetreatAllWorkEndToEnd()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOperation);
            yield return loadOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            FloatingOriginOrchestrator floatingOriginOrchestrator = Object.FindObjectOfType<FloatingOriginOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            PlayerRespawnOrchestrator respawnOrchestrator = Object.FindObjectOfType<PlayerRespawnOrchestrator>();
            DeathDecisionOrchestrator deathDecisionOrchestrator = Object.FindObjectOfType<DeathDecisionOrchestrator>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();
            PlayerCombatResilienceController playerResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            PlayerEconomyAndMechState economyAndMechState = playerControl.GetComponent<PlayerEconomyAndMechState>();

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk &&
                      respawnOrchestrator.HasActiveCheckpoint,
                "初始区块与 03 号掩体未就绪。");

            // 1. 测试野外驾驶机甲花费高熵合金原地复活。
            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            Vector3 fieldFightPosition = new Vector3(72f, 0.5f, 45f);
            playerRigidbody.position = fieldFightPosition;
            playerControl.transform.position = fieldFightPosition;
            yield return new WaitForFixedUpdate();

            LogicalWorldPosition fieldLogicalBeforeDeath = streamingOrchestrator.GetCurrentLogicalPosition();
            economyAndMechState.SetHighEntropyAlloyBalanceForTesting(100);
            economyAndMechState.SetPilotingMech(true);

            CharacterStats lethalDamage = new CharacterStats { attack = 500, impale = 10 };
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(lethalDamage));
            Assert.IsTrue(deathDecisionOrchestrator.IsAwaitingPlayerDecision);
            Assert.AreEqual(DeathEncounterMode.FieldExploration, deathDecisionOrchestrator.CurrentContext.EncounterMode);

            Assert.IsTrue(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.ReviveOnSpotWithAlloy));
            Assert.AreEqual(50, economyAndMechState.HighEntropyAlloyBalance, "野外机甲原地复活应扣除 50 高熵合金。");
            Assert.AreEqual(playerControl.characterStats.maxHp, playerControl.characterStats.hp);

            LogicalWorldPosition fieldLogicalAfterRevive = streamingOrchestrator.GetCurrentLogicalPosition();
            Assert.AreEqual(fieldLogicalBeforeDeath.LogicalX, fieldLogicalAfterRevive.LogicalX, 1.5, "原地复活坐标应保持原地不变。");
            Assert.AreEqual(fieldLogicalBeforeDeath.LogicalZ, fieldLogicalAfterRevive.LogicalZ, 1.5);

            // 2. 前往区块 (2, 1) 白河断桥前哨 Boss 挑战区并验证二进制表 ID=2001 数值（maxHp=180, IsBoss=true）。
            Vector3 bossAreaUnityPosition = WorldCoordinateConverter.LogicalToUnityPosition(
                new LogicalWorldPosition(250d, 0.5d, 150d),
                floatingOriginOrchestrator.OriginChunkCoordinate,
                streamingOrchestrator.StreamingSettings.ChunkSizeMeters);

            playerRigidbody.position = bossAreaUnityPosition;
            playerControl.transform.position = bossAreaUnityPosition;
            yield return new WaitForFixedUpdate();
            streamingOrchestrator.ForceEvaluateStreamingNow();

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(new WorldChunkCoordinate(2, 1)) &&
                      Object.FindObjectOfType<BossEncounterZone>() != null,
                "白河断桥 Boss 区块 (2, 1) 未加载。");

            BossEncounterZone bossZone = Object.FindObjectOfType<BossEncounterZone>();
            EnemyCombatOrchestrator bossEnemy = bossZone.BossEnemy;
            Assert.IsNotNull(bossEnemy);
            Assert.AreEqual(180, bossEnemy.characterStats.maxHp, "Boss 生命值应从 EnemyCombatTable.bytes（ID=2001）读取为 180。");
            Assert.IsTrue(bossEnemy.IsBossUnit);

            // 先对 Boss 造成伤害，验证“重来”时会把 Boss 满血重置。
            bossZone.ForceEnterEncounterForTesting();
            bossEnemy.OnDamage(new CharacterStats { attack = 40, impale = 10 });
            Assert.Less(bossEnemy.characterStats.hp, 180);

            // 等待无敌帧结束（使用 RestoreFullHealthAndEnergy 后等待 0.6s）再触发 Boss 战死亡。
            yield return new WaitForSeconds(0.65f);
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(lethalDamage));
            Assert.AreEqual(DeathEncounterMode.BossChallenge, deathDecisionOrchestrator.CurrentContext.EncounterMode);

            // 2a. 选择“重来”：Boss 重置为 180 满血，玩家回到 Boss 挑战区入口。
            Assert.IsTrue(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.RetryBossChallenge));
            Assert.AreEqual(180, bossEnemy.characterStats.hp, "选择重来后 Boss 必须恢复满血。");
            Assert.IsTrue(bossZone.IsEncounterActive);

            // 2b. 再次死亡并选择“蛰伏”：退出 Boss 战并回到 03 号掩体安全点继续养成。
            yield return new WaitForSeconds(0.65f);
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(lethalDamage));
            Assert.AreEqual(DeathEncounterMode.BossChallenge, deathDecisionOrchestrator.CurrentContext.EncounterMode);

            Assert.IsTrue(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.RetreatAndLayLow));
            Assert.IsFalse(bossZone.IsEncounterActive, "选择蛰伏后必须平和退出 Boss 战。");

            LogicalWorldPosition afterRetreatLogicalPosition = streamingOrchestrator.GetCurrentLogicalPosition();
            LogicalWorldPosition shelterPosition = respawnOrchestrator.ActiveCheckpointLogicalPosition;
            Assert.AreEqual(shelterPosition.LogicalX, afterRetreatLogicalPosition.LogicalX, 2.0);
            Assert.AreEqual(shelterPosition.LogicalZ, afterRetreatLogicalPosition.LogicalZ, 2.0);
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
