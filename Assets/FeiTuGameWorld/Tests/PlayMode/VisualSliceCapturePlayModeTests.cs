using System.Collections;
using System.IO;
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
    /// 阶段 3B 实景视觉与零粉红材质验收测试。
    /// 在 GPU 渲染模式下自动遍历前四章 4 个精装区块（03 号掩体、废墟公路、青岩镇、白河断桥 Boss 场），
    /// 断言所有可见材质无 Hidden/InternalErrorShader 粉红错误，并输出 1280x720 实景截图至 tmp/playtest_shots/。
    /// </summary>
    public sealed class VisualSliceCapturePlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator FourChunkWastelandSlice_HasZeroPinkShadersAndCapturesScreenshots()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOperation);
            yield return loadOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            FloatingOriginOrchestrator floatingOriginOrchestrator = Object.FindObjectOfType<FloatingOriginOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk,
                "初始区块 (0, 0) 未就绪。");

            string shotsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "tmp", "playtest_shots");
            Directory.CreateDirectory(shotsDirectory);

            // 1. 拍摄区块 (0, 0)：03 号掩体安全点 & 林川（红披风）出生视角（避开掩体遮挡，从西南偏高机位平视掩体入口）。
            yield return CaptureCheckpointShot(
                streamingOrchestrator,
                floatingOriginOrchestrator,
                playerControl,
                targetChunk: new WorldChunkCoordinate(0, 0),
                logicalPlayerPosition: new LogicalWorldPosition(50d, 0.5d, 50d),
                cameraOffsetFromPlayer: new Vector3(-7.5f, 5.2f, -10.5f),
                lookAtOffsetFromPlayer: new Vector3(1.5f, 2.0f, 10.0f),
                outputPath: Path.Combine(shotsDirectory, "shot_01_shelter03_linchuan.png"));

            // 2. 拍摄区块 (1, 0)：废墟公路 & 废车阵 + 天启初级抹杀者。
            yield return CaptureCheckpointShot(
                streamingOrchestrator,
                floatingOriginOrchestrator,
                playerControl,
                targetChunk: new WorldChunkCoordinate(1, 0),
                logicalPlayerPosition: new LogicalWorldPosition(132d, 0.5d, 50d),
                cameraOffsetFromPlayer: new Vector3(-8f, 5.5f, -9f),
                lookAtOffsetFromPlayer: new Vector3(16f, 1.5f, 2f),
                outputPath: Path.Combine(shotsDirectory, "shot_02_wasteland_highway.png"));

            // 3. 拍摄区块 (2, 0)：青岩镇西入口街区废墟。
            yield return CaptureCheckpointShot(
                streamingOrchestrator,
                floatingOriginOrchestrator,
                playerControl,
                targetChunk: new WorldChunkCoordinate(2, 0),
                logicalPlayerPosition: new LogicalWorldPosition(236d, 0.5d, 50d),
                cameraOffsetFromPlayer: new Vector3(-10f, 6.5f, -10f),
                lookAtOffsetFromPlayer: new Vector3(16f, 3.0f, 8f),
                outputPath: Path.Combine(shotsDirectory, "shot_03_qingyan_town.png"));

            // 4. 拍摄区块 (2, 1)：白河断桥前哨 Boss 试炼场。
            yield return CaptureCheckpointShot(
                streamingOrchestrator,
                floatingOriginOrchestrator,
                playerControl,
                targetChunk: new WorldChunkCoordinate(2, 1),
                logicalPlayerPosition: new LogicalWorldPosition(250d, 0.5d, 136d),
                cameraOffsetFromPlayer: new Vector3(-6f, 5.5f, -9f),
                lookAtOffsetFromPlayer: new Vector3(0f, 2.5f, 18f),
                outputPath: Path.Combine(shotsDirectory, "shot_04_baihe_bridge_boss.png"));
        }

        private static IEnumerator CaptureCheckpointShot(
            WorldStreamingOrchestrator streamingOrchestrator,
            FloatingOriginOrchestrator floatingOriginOrchestrator,
            PlayerControl playerControl,
            WorldChunkCoordinate targetChunk,
            LogicalWorldPosition logicalPlayerPosition,
            Vector3 cameraOffsetFromPlayer,
            Vector3 lookAtOffsetFromPlayer,
            string outputPath)
        {
            Vector3 unityPosition = WorldCoordinateConverter.LogicalToUnityPosition(
                logicalPlayerPosition,
                floatingOriginOrchestrator.OriginChunkCoordinate,
                streamingOrchestrator.StreamingSettings.ChunkSizeMeters);

            Rigidbody playerRigidbody = playerControl.GetComponent<Rigidbody>();
            if (playerRigidbody != null)
            {
                playerRigidbody.velocity = Vector3.zero;
                playerRigidbody.position = unityPosition;
            }

            playerControl.transform.position = unityPosition;
            Physics.SyncTransforms();

            floatingOriginOrchestrator.EvaluateAndExecuteShiftIfNeeded();
            streamingOrchestrator.ForceEvaluateStreamingNow();

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(targetChunk) &&
                      streamingOrchestrator.LoadingChunkCount == 0,
                $"区块 {targetChunk} 未在超时内加载完成。");

            // 批处理模式下 WaitForEndOfFrame 不会触发，改为等待一帧后直接离屏 RenderTexture 渲染。
            yield return null;
            AssertZeroBrokenPinkShadersInActiveScene();

            // 仅在有 GPU 渲染设备时导出 PNG 截图；无头 -nographics 环境下依然会执行完整的零粉红材质校验。
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                RenderTemporaryCameraSnapshot(
                    playerControl.transform.position + cameraOffsetFromPlayer,
                    playerControl.transform.position + lookAtOffsetFromPlayer,
                    outputPath);
                Assert.IsTrue(File.Exists(outputPath), $"截图未写入磁盘：{outputPath}");
            }
        }

        private static void AssertZeroBrokenPinkShadersInActiveScene()
        {
            Renderer[] allRenderers = Object.FindObjectsOfType<Renderer>();
            int brokenMaterialCount = 0;
            string firstBrokenDetail = string.Empty;

            for (int rendererIndex = 0; rendererIndex < allRenderers.Length; rendererIndex++)
            {
                Renderer currentRenderer = allRenderers[rendererIndex];
                if (!currentRenderer.enabled || !currentRenderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Material[] materials = currentRenderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    Material material = materials[materialIndex];
                    if (material == null || material.shader == null)
                    {
                        continue;
                    }

                    string shaderName = material.shader.name;
                    bool isBrokenShader =
                        shaderName == "Hidden/InternalErrorShader" ||
                        !material.shader.isSupported;

                    if (isBrokenShader)
                    {
                        brokenMaterialCount++;
                        if (string.IsNullOrEmpty(firstBrokenDetail))
                        {
                            firstBrokenDetail = $"{currentRenderer.name} -> {material.name} ({shaderName})";
                        }
                    }
                }
            }

            Assert.AreEqual(0, brokenMaterialCount, $"检测到粉红或不支持的材质：{firstBrokenDetail}");
        }

        private static void RenderTemporaryCameraSnapshot(
            Vector3 cameraWorldPosition,
            Vector3 lookAtWorldPosition,
            string outputPngPath)
        {
            const int width = 1280;
            const int height = 720;

            GameObject snapshotCameraObject = new GameObject("PlaytestSnapshotCamera");
            Camera snapshotCamera = snapshotCameraObject.AddComponent<Camera>();
            snapshotCamera.transform.position = cameraWorldPosition;
            snapshotCamera.transform.LookAt(lookAtWorldPosition);
            snapshotCamera.fieldOfView = 55f;
            snapshotCamera.nearClipPlane = 0.2f;
            snapshotCamera.farClipPlane = 350f;
            snapshotCamera.clearFlags = CameraClearFlags.SolidColor;
            snapshotCamera.backgroundColor = new Color(0.72f, 0.74f, 0.75f, 1f);

            RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D captureTexture = new Texture2D(width, height, TextureFormat.RGB24, mipChain: false);

            try
            {
                snapshotCamera.targetTexture = renderTexture;
                snapshotCamera.Render();

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderTexture;
                captureTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                captureTexture.Apply();
                RenderTexture.active = previousActive;

                byte[] pngBytes = captureTexture.EncodeToPNG();
                File.WriteAllBytes(outputPngPath, pngBytes);
            }
            finally
            {
                snapshotCamera.targetTexture = null;
                Object.DestroyImmediate(renderTexture);
                Object.DestroyImmediate(captureTexture);
                Object.DestroyImmediate(snapshotCameraObject);
            }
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
