using System.Collections;
using BoxSouls;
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
    /// 阶段 2 轻魂类战斗与大世界跨原点漂移重生端到端验收测试。
    /// 验证：区块加载生成敌人与 03 号掩体 → 玩家击杀敌人（硬直+死亡）→ 玩家跨块触发原点漂移后阵亡 → 精准重生回 03 号掩体并满状态。
    /// </summary>
    public sealed class CombatLoopPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator CombatLoop_PlayerKillsEnemyAndRespawnsAtShelterAfterFloatingOriginShift()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOperation);
            yield return loadOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            FloatingOriginOrchestrator floatingOriginOrchestrator = Object.FindObjectOfType<FloatingOriginOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            PlayerRespawnOrchestrator respawnOrchestrator = Object.FindObjectOfType<PlayerRespawnOrchestrator>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();
            PlayerCombatResilienceController playerResilience = playerControl.GetComponent<PlayerCombatResilienceController>();

            Assert.IsNotNull(respawnOrchestrator);
            Assert.IsNotNull(playerResilience);
            respawnOrchestrator.SetRespawnDelaySeconds(0.1f);

            // 1. 等待初始区块 (0, 0) 加载并自动激活 03 号掩体与出生区敌人。
            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk &&
                      Object.FindObjectOfType<ShelterCheckpoint>() != null &&
                      Object.FindObjectOfType<EnemyCombatOrchestrator>() != null,
                "初始区块 (0, 0) 的掩体或天启初级抹杀者未在超时内生成。");

            yield return null;
            Assert.IsTrue(respawnOrchestrator.HasActiveCheckpoint, "03 号掩体应自动登记为当前重生检查点。");

            // 2. 验证玩家攻击敌人：触发受击硬直，最终击杀并关闭受击盒。
            EnemyCombatOrchestrator targetEnemy = Object.FindObjectOfType<EnemyCombatOrchestrator>();
            Assert.AreEqual(Consts.Tags.CanHit, targetEnemy.tag, "敌人必须具备 CanHit 标签以兼容 BoxSouls 武器判定。");

            CharacterStats highAttackStats = new CharacterStats { attack = 35, impale = 10 };
            int initialEnemyHealth = targetEnemy.characterStats.hp;

            targetEnemy.OnDamage(highAttackStats);
            Assert.Less(targetEnemy.characterStats.hp, initialEnemyHealth, "敌人受击后生命值应下降。");
            Assert.AreEqual(EnemyCombatState.Staggered, targetEnemy.CurrentState, "敌人受击未死应进入受击硬直。");

            // 再补刀至生命归零。
            while (!targetEnemy.IsDead)
            {
                targetEnemy.OnDamage(highAttackStats);
            }

            Assert.IsTrue(targetEnemy.IsDead, "敌人生命归零后必须进入 Dead 状态。");
            Assert.IsFalse(targetEnemy.GetComponent<Collider>().enabled, "死亡后应关闭受击碰撞体避免鞭尸。");

            // 3. 驱动玩家跨过 150m 触发至少 1 次原点漂移，再模拟受致命伤阵亡。
            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            for (int stepIndex = 0; stepIndex < 15; stepIndex++)
            {
                Vector3 nextPosition = playerRigidbody.position + new Vector3(10f, 0f, 0f);
                nextPosition.y = 0.5f;
                playerRigidbody.position = nextPosition;
                playerControl.transform.position = nextPosition;
                yield return new WaitForFixedUpdate();
            }

            Assert.GreaterOrEqual(floatingOriginOrchestrator.TotalShiftCount, 1, "应已触发至少 1 次原点漂移。");

            CharacterStats lethalEnemyStats = new CharacterStats { attack = 500, impale = 10 };
            bool appliedDamage = playerResilience.TryApplyEnemyDamage(lethalEnemyStats);
            Assert.IsTrue(appliedDamage, "非无敌帧状态下敌人致命伤害应生效。");
            Assert.AreEqual(0, playerControl.characterStats.hp);

            // 4. 等待自动重生回 03 号掩体并验证满血与双精度逻辑坐标归位。
            yield return WaitUntilOrFail(
                () => respawnOrchestrator.TotalRespawnCount >= 1 && playerResilience.IsAlive,
                "玩家死亡后未在超时内重生回 03 号掩体。");

            LogicalWorldPosition respawnedLogicalPosition = streamingOrchestrator.GetCurrentLogicalPosition();
            LogicalWorldPosition shelterLogicalPosition = respawnOrchestrator.ActiveCheckpointLogicalPosition;

            Assert.AreEqual(playerControl.characterStats.maxHp, playerControl.characterStats.hp, "重生后生命值应回满。");
            Assert.AreEqual(shelterLogicalPosition.LogicalX, respawnedLogicalPosition.LogicalX, 2.0, "跨原点漂移重生后 X 逻辑坐标应回到掩体。");
            Assert.AreEqual(shelterLogicalPosition.LogicalZ, respawnedLogicalPosition.LogicalZ, 2.0, "跨原点漂移重生后 Z 逻辑坐标应回到掩体。");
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
