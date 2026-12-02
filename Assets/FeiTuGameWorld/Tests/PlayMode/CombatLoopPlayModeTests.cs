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
    /// 轻魂类战斗、二进制表掉落高熵合金与跨原点漂移回基地复活端到端验收测试。
    /// </summary>
    public sealed class CombatLoopPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator CombatLoop_PlayerKillsEnemyEarnsAlloyAndReturnsToShelterAfterOriginShift()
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

            Assert.IsNotNull(respawnOrchestrator);
            Assert.IsNotNull(deathDecisionOrchestrator);
            Assert.IsNotNull(playerResilience);
            Assert.IsNotNull(economyAndMechState);

            // 1. 等待初始区块 (0, 0) 加载并自动激活 03 号掩体与敌人。
            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk &&
                      Object.FindObjectOfType<ShelterCheckpoint>() != null &&
                      Object.FindObjectOfType<EnemyCombatOrchestrator>() != null,
                "初始区块 (0, 0) 的掩体或天启初级抹杀者未在超时内生成。");

            yield return null;
            Assert.IsTrue(respawnOrchestrator.HasActiveCheckpoint, "03 号掩体应自动登记为当前重生检查点。");

            // 2. 验证敌人正确从 EnemyCombatTable.bytes 读取属性，击杀后获得对应高熵合金。
            EnemyCombatOrchestrator targetEnemy = Object.FindObjectOfType<EnemyCombatOrchestrator>();
            Assert.AreEqual(Consts.Tags.CanHit, targetEnemy.tag);
            Assert.AreEqual(60, targetEnemy.characterStats.maxHp);
            Assert.AreEqual(15, targetEnemy.DropHighEntropyAlloy);

            int alloyBeforeKill = economyAndMechState.HighEntropyAlloyBalance;
            CharacterStats highAttackStats = new CharacterStats { attack = 35, impale = 10 };

            targetEnemy.OnDamage(highAttackStats);
            Assert.Less(targetEnemy.characterStats.hp, 60);
            Assert.AreEqual(EnemyCombatState.Staggered, targetEnemy.CurrentState);

            while (!targetEnemy.IsDead)
            {
                targetEnemy.OnDamage(highAttackStats);
            }

            Assert.IsTrue(targetEnemy.IsDead);
            Assert.IsFalse(targetEnemy.GetComponent<Collider>().enabled);
            Assert.AreEqual(alloyBeforeKill + 15, economyAndMechState.HighEntropyAlloyBalance, "击杀敌人应按二进制表掉落高熵合金。");

            // 3. 驱动玩家跨过 150m 触发至少 1 次原点漂移，模拟野外徒步受致命伤。
            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            for (int stepIndex = 0; stepIndex < 15; stepIndex++)
            {
                Vector3 nextPosition = playerRigidbody.position + new Vector3(10f, 0f, 0f);
                nextPosition.y = 0.5f;
                playerRigidbody.position = nextPosition;
                playerControl.transform.position = nextPosition;
                yield return new WaitForFixedUpdate();
            }

            Assert.GreaterOrEqual(floatingOriginOrchestrator.TotalShiftCount, 1);

            economyAndMechState.SetPilotingMech(false);
            CharacterStats lethalEnemyStats = new CharacterStats { attack = 500, impale = 10 };
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(lethalEnemyStats));
            Assert.IsTrue(deathDecisionOrchestrator.IsAwaitingPlayerDecision);

            // 徒步状态禁止选择机甲高熵合金原地复活，选择回基地复活应成功回到 03 号掩体。
            Assert.IsFalse(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.ReviveOnSpotWithAlloy));
            Assert.IsTrue(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.ReturnToBaseRescue));
            Assert.IsFalse(deathDecisionOrchestrator.IsAwaitingPlayerDecision);

            LogicalWorldPosition respawnedLogicalPosition = streamingOrchestrator.GetCurrentLogicalPosition();
            LogicalWorldPosition shelterLogicalPosition = respawnOrchestrator.ActiveCheckpointLogicalPosition;

            Assert.AreEqual(playerControl.characterStats.maxHp, playerControl.characterStats.hp);
            Assert.AreEqual(shelterLogicalPosition.LogicalX, respawnedLogicalPosition.LogicalX, 2.0);
            Assert.AreEqual(shelterLogicalPosition.LogicalZ, respawnedLogicalPosition.LogicalZ, 2.0);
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
