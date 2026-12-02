using System.Collections;
using BoxSouls;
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
    /// 阶段 1 端到端 PlayMode 验收测试。
    /// 在真实 PersistentWorld 场景中验证：Addressables 九宫格加载、开局防掉落、连续跨越 100m 区块触发原点漂移与远端区块卸载。
    /// </summary>
    public sealed class WorldStreamingPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator PersistentWorld_StreamsChunksAndShiftsFloatingOriginAcrossBoundaries()
        {
            AsyncOperation loadSceneOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadSceneOperation, "PersistentWorld 场景必须已在 BuildSettings 中注册。");
            yield return loadSceneOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            FloatingOriginOrchestrator floatingOriginOrchestrator = Object.FindObjectOfType<FloatingOriginOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();

            Assert.IsNotNull(streamingOrchestrator, "缺少 WorldStreamingOrchestrator。");
            Assert.IsNotNull(floatingOriginOrchestrator, "缺少 FloatingOriginOrchestrator。");
            Assert.IsNotNull(integrationOrchestrator, "缺少 PlayerWorldIntegrationOrchestrator。");
            Assert.IsNotNull(playerControl, "缺少 BoxSouls PlayerControl 实例。");

            // 1. 等待初始 3x3（9 块）全部通过 Addressables 异步加载完成。
            yield return WaitUntilOrFail(
                () => streamingOrchestrator.LoadedChunkCount == 9 &&
                      streamingOrchestrator.LoadingChunkCount == 0 &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk,
                "初始 3x3 区块未在超时内加载完成，或开局重力保护未解除。");

            Assert.IsTrue(streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero));
            Assert.GreaterOrEqual(playerControl.transform.position.y, -0.5f, "初始加载期间玩家不应掉入地面以下。");

            // 2. 驱动玩家连续向东前进 210m（跨越两个 100m 区块并越过 125m 滞回平移阈值两次）。
            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            Assert.IsNotNull(playerRigidbody);

            for (int stepIndex = 0; stepIndex < 21; stepIndex++)
            {
                Vector3 nextPosition = playerRigidbody.position + new Vector3(10f, 0f, 0f);
                nextPosition.y = 0.5f;
                playerRigidbody.position = nextPosition;
                playerControl.transform.position = nextPosition;
                yield return new WaitForFixedUpdate();
                yield return null;
            }

            // 3. 等待新区块加载与超出卸载半径的远端区块卸载完成。
            yield return WaitUntilOrFail(
                () => streamingOrchestrator.LoadingChunkCount == 0 &&
                      streamingOrchestrator.UnloadingChunkCount == 0 &&
                      streamingOrchestrator.IsChunkLoaded(new WorldChunkCoordinate(2, 0)) &&
                      !streamingOrchestrator.IsChunkLoaded(new WorldChunkCoordinate(-1, 0)),
                "向东跨块后，新区块 (2, 0) 未加载或远端区块 (-1, 0) 未按滞回规则卸载。");

            LogicalWorldPosition finalLogicalPosition = streamingOrchestrator.GetCurrentLogicalPosition();

            Assert.GreaterOrEqual(floatingOriginOrchestrator.TotalShiftCount, 2, "连续行进 210m 应至少触发 2 次整格原点漂移。");
            Assert.GreaterOrEqual(floatingOriginOrchestrator.OriginChunkCoordinate.ChunkX, 2);
            Assert.Greater(finalLogicalPosition.LogicalX, 240.0, "双精度逻辑坐标应保持连续推进。");
            Assert.Less(Mathf.Abs(playerControl.transform.position.x), 125f, "Unity 物理坐标应始终被拉回原点安全区内。");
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
