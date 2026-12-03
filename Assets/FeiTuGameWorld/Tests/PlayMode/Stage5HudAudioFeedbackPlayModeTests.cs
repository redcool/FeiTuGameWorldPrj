using System.Collections;
using System.IO;
using BoxSouls;
using FeiTuGameWorld.Combat.Audio;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Feedback;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Ui;
using FeiTuGameWorld.WorldIntegration;
using FTGameWorld.Coordinates;
using FTGameWorld.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FeiTuGameWorld.PlayModeTests
{
    /// <summary>
    /// 阶段 5（v0.0.6.0）端到端验收测试：
    /// 1) Apocalypse HUD UGUI 换肤（及本地商业贴图就绪检测）、高熵合金实时刷新、受击红闪与死亡决策弹窗显隐；
    /// 2) 程序化战斗与搜刮音效（9 条合成 AudioClip 与事件触发验证）；
    /// 3) PowerVFX 受击火花粒子池（FX/PowerVFX 零粉红 Shader）与 Cinemachine 镜头微震。
    /// 4) 在 GPU 环境下输出 2 张带 Apocalypse HUD 与受击火花的 1280x720 截图供视觉复核。
    /// </summary>
    public sealed class Stage5HudAudioFeedbackPlayModeTests
    {
        private const string PersistentSceneName = "PersistentWorld";
        private const float TimeoutSeconds = 15f;

        [UnityTest]
        public IEnumerator Stage5_ApocalypseHudProceduralAudioPowerVfxAndCameraShakeWorkEndToEnd()
        {
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(PersistentSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(loadOperation);
            yield return loadOperation;

            WorldStreamingOrchestrator streamingOrchestrator = Object.FindObjectOfType<WorldStreamingOrchestrator>();
            PlayerWorldIntegrationOrchestrator integrationOrchestrator = Object.FindObjectOfType<PlayerWorldIntegrationOrchestrator>();
            ApocalypseHudViewOrchestrator hudOrchestrator = Object.FindObjectOfType<ApocalypseHudViewOrchestrator>();
            WastelandCombatAudioOrchestrator audioOrchestrator = Object.FindObjectOfType<WastelandCombatAudioOrchestrator>();
            CombatHitFeedbackOrchestrator hitFeedbackOrchestrator = Object.FindObjectOfType<CombatHitFeedbackOrchestrator>();
            CinemachineCameraMicroShakeExtension cameraMicroShake = Object.FindObjectOfType<CinemachineCameraMicroShakeExtension>();
            DeathDecisionOrchestrator deathDecisionOrchestrator = Object.FindObjectOfType<DeathDecisionOrchestrator>();
            PlayerControl playerControl = Object.FindObjectOfType<PlayerControl>();
            PlayerCombatResilienceController playerResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            PlayerEconomyAndMechState economyAndMechState = playerControl.GetComponent<PlayerEconomyAndMechState>();

            Assert.IsNotNull(hudOrchestrator, "PersistentWorld 缺少 ApocalypseHudViewOrchestrator。");
            Assert.IsNotNull(audioOrchestrator, "PersistentWorld 缺少 WastelandCombatAudioOrchestrator。");
            Assert.IsNotNull(hitFeedbackOrchestrator, "PersistentWorld 缺少 CombatHitFeedbackOrchestrator。");
            Assert.IsNotNull(cameraMicroShake, "PlayerVirtualCamera 缺少 CinemachineCameraMicroShakeExtension。");

            yield return WaitUntilOrFail(
                () => streamingOrchestrator.IsChunkLoaded(WorldChunkCoordinate.Zero) &&
                      !integrationOrchestrator.IsWaitingForSpawnChunk &&
                      Object.FindObjectOfType<EnemyCombatOrchestrator>() != null,
                "初始区块 (0, 0) 或敌人未在超时内就绪。");

            yield return null;

            // 1. 验证 HUD 与程序化音频/PowerVFX 基础设施初始化状态。
            Assert.IsTrue(ApocalypseHudViewOrchestrator.HasActiveInstance);
            Assert.GreaterOrEqual(audioOrchestrator.SynthesizedClipCount, 9, "应预合成全部 9 条废土程序化音效。");
            Assert.IsFalse(string.IsNullOrEmpty(hitFeedbackOrchestrator.ActiveSparkMaterialShaderName));
            Assert.AreNotEqual("Hidden/InternalErrorShader", hitFeedbackOrchestrator.ActiveSparkMaterialShaderName);

            bool hasLocalApocalypseHudSprites = Directory.Exists(
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "FeiTuGameWorld", "ExternalArt", "Synty", "InterfaceApocalypseHUD"));
            if (hasLocalApocalypseHudSprites)
            {
                Assert.IsTrue(hudOrchestrator.HasAppliedApocalypseSkin, "本机存在 InterfaceApocalypseHUD 素材，应成功启用换肤。");
            }

            // 2. 验证敌人受击触发：程序化金属命中音 + PowerVFX 受击火花 + 镜头微震。
            EnemyCombatOrchestrator targetEnemy = Object.FindObjectOfType<EnemyCombatOrchestrator>();
            int audioCountBeforeHit = audioOrchestrator.TotalPlayedSoundCount;
            int vfxCountBeforeHit = hitFeedbackOrchestrator.TotalVfxBurstCount;
            int shakeCountBeforeHit = cameraMicroShake.TotalShakeTriggerCount;

            targetEnemy.OnDamage(new CharacterStats { attack = 25, impale = 5 });

            Assert.Greater(audioOrchestrator.TotalPlayedSoundCount, audioCountBeforeHit, "敌人受击应播放程序化金属命中音。");
            Assert.AreEqual(ProceduralAudioCueType.EnemyHitMetal, audioOrchestrator.LastPlayedCue);
            Assert.AreEqual(vfxCountBeforeHit + 1, hitFeedbackOrchestrator.TotalVfxBurstCount, "敌人受击应触发 PowerVFX 火花爆发。");
            Assert.Greater(cameraMicroShake.TotalShakeTriggerCount, shakeCountBeforeHit, "敌人受击应触发镜头微震。");
            Assert.Greater(cameraMicroShake.CurrentTrauma, 0f);

            // 3. 验证搜刮开箱触发：程序化开箱音 + 金色火花 + UGUI 高熵合金实时刷新。
            WastelandScavengeNode shelterCacheNode = FindScavengeNodeById(3001);
            Assert.IsNotNull(shelterCacheNode);
            int expectedAlloyAfterScavenge = economyAndMechState.HighEntropyAlloyBalance + shelterCacheNode.HighEntropyAlloyReward;
            Assert.IsTrue(shelterCacheNode.TryScavenge());

            Assert.AreEqual(ProceduralAudioCueType.ScavengeLoot, audioOrchestrator.LastPlayedCue);
            StringAssert.Contains(expectedAlloyAfterScavenge.ToString(), hudOrchestrator.CurrentAlloyDisplayText);

            // 4. 在 GPU 模式下拍摄带 Apocalypse HUD 与刚触发火花的组合界面截图。
            yield return null;
            AssertZeroBrokenPinkShadersInActiveScene();
            string shotsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "tmp", "playtest_shots");
            Directory.CreateDirectory(shotsDirectory);

            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                // 再次在主角身前激发一次 PowerVFX 火花并推进 0.08s，确保镜头内可见清晰绽放的金属受击粒子。
                Vector3 showcaseSparkPosition = playerControl.transform.position + new Vector3(0.4f, 1.35f, 1.8f);
                hitFeedbackOrchestrator.TriggerImpactBurst(
                    showcaseSparkPosition,
                    new Color(1.0f, 0.52f, 0.08f, 1f),
                    new Color(0.16f, 0.78f, 1.0f, 1f),
                    particleCount: 40,
                    particleSpeedMetersPerSecond: 6.0f,
                    cameraShakeTrauma: 0.25f);
                yield return new WaitForSeconds(0.08f);
                Assert.Greater(hitFeedbackOrchestrator.ActiveAliveParticleCount, 0, "PowerVFX 受击火花粒子应处于活跃扩散状态。");

                CaptureWorldWithHudSnapshot(
                    hudOrchestrator.GetComponent<Canvas>(),
                    playerControl.transform.position + new Vector3(-4.2f, 2.8f, -5.8f),
                    playerControl.transform.position + new Vector3(0.4f, 1.3f, 2.2f),
                    Path.Combine(shotsDirectory, "shot_05_stage5_hud_vfx.png"));
            }

            // 5. 验证玩家受击红闪 + 致命伤害弹出 Apocalypse UGUI 死亡决策弹窗并拍摄弹窗截图。
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(new CharacterStats { attack = 25, impale = 5 }));
            Assert.Greater(hudOrchestrator.CurrentHitVignetteAlpha, 0.1f, "玩家受击应触发屏幕边缘红闪。");
            Assert.AreEqual(ProceduralAudioCueType.PlayerDamaged, audioOrchestrator.LastPlayedCue);

            yield return new WaitForSeconds(0.65f);
            Assert.IsTrue(playerResilience.TryApplyEnemyDamage(new CharacterStats { attack = 500, impale = 10 }));
            Assert.IsTrue(deathDecisionOrchestrator.IsAwaitingPlayerDecision);
            Assert.IsTrue(hudOrchestrator.IsDeathModalVisible, "玩家死亡后 Apocalypse 死亡决策 UGUI 弹窗必须弹出。");
            Assert.AreEqual(ProceduralAudioCueType.PlayerDeath, audioOrchestrator.LastPlayedCue);

            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                yield return null;
                CaptureWorldWithHudSnapshot(
                    hudOrchestrator.GetComponent<Canvas>(),
                    playerControl.transform.position + new Vector3(-4.2f, 2.8f, -5.8f),
                    playerControl.transform.position + new Vector3(0.4f, 1.3f, 2.2f),
                    Path.Combine(shotsDirectory, "shot_06_stage5_death_modal.png"));
            }

            // 6. 选择回基地复活：弹窗关闭并播放复活程序化音效。
            Assert.IsTrue(deathDecisionOrchestrator.TrySelectOption(DeathResolutionOption.ReturnToBaseRescue));
            Assert.IsFalse(hudOrchestrator.IsDeathModalVisible, "死亡决策处理完成后 UGUI 弹窗必须关闭。");
            Assert.AreEqual(ProceduralAudioCueType.PlayerRevive, audioOrchestrator.LastPlayedCue);
        }

        private static void CaptureWorldWithHudSnapshot(
            Canvas hudCanvas,
            Vector3 cameraWorldPosition,
            Vector3 lookAtWorldPosition,
            string outputPngPath)
        {
            const int width = 1280;
            const int height = 720;

            GameObject snapshotCameraObject = new GameObject("Stage5HudSnapshotCamera");
            Camera snapshotCamera = snapshotCameraObject.AddComponent<Camera>();
            snapshotCamera.transform.position = cameraWorldPosition;
            snapshotCamera.transform.LookAt(lookAtWorldPosition);
            snapshotCamera.fieldOfView = 55f;
            snapshotCamera.nearClipPlane = 0.2f;
            snapshotCamera.farClipPlane = 350f;
            snapshotCamera.clearFlags = CameraClearFlags.SolidColor;
            snapshotCamera.backgroundColor = new Color(0.72f, 0.74f, 0.75f, 1f);

            RenderMode originalRenderMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera originalWorldCamera = hudCanvas != null ? hudCanvas.worldCamera : null;
            float originalPlaneDistance = hudCanvas != null ? hudCanvas.planeDistance : 100f;

            RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D captureTexture = new Texture2D(width, height, TextureFormat.RGB24, mipChain: false);

            try
            {
                if (hudCanvas != null)
                {
                    // 离屏 RenderTexture 截图时临时将 Canvas 切至 ScreenSpaceCamera，使 UGUI 换肤结果与 3D 场景同帧成像。
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = snapshotCamera;
                    hudCanvas.planeDistance = 1.0f;
                    Canvas.ForceUpdateCanvases();
                }

                snapshotCamera.targetTexture = renderTexture;
                snapshotCamera.Render();

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderTexture;
                captureTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                captureTexture.Apply();
                RenderTexture.active = previousActive;

                File.WriteAllBytes(outputPngPath, captureTexture.EncodeToPNG());
                Assert.IsTrue(File.Exists(outputPngPath), $"阶段 5 组合截图未成功保存：{outputPngPath}");
            }
            finally
            {
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = originalRenderMode;
                    hudCanvas.worldCamera = originalWorldCamera;
                    hudCanvas.planeDistance = originalPlaneDistance;
                    Canvas.ForceUpdateCanvases();
                }

                snapshotCamera.targetTexture = null;
                Object.DestroyImmediate(renderTexture);
                Object.DestroyImmediate(captureTexture);
                Object.DestroyImmediate(snapshotCameraObject);
            }
        }

        private static void AssertZeroBrokenPinkShadersInActiveScene()
        {
            Renderer[] allRenderers = Object.FindObjectsOfType<Renderer>();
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

                    Assert.AreNotEqual(
                        "Hidden/InternalErrorShader",
                        material.shader.name,
                        $"检测到粉红报错材质：{currentRenderer.name} -> {material.name}");
                    Assert.IsTrue(
                        material.shader.isSupported,
                        $"检测到不支持的 Shader：{currentRenderer.name} -> {material.shader.name}");
                }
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
