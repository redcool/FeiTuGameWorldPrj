using System;
using System.Collections.Generic;
using BoxSouls;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Player;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Feedback
{
    /// <summary>
    /// 《废土中的正义》PowerVFX 受击火花与镜头微震集中编排器（Orchestrator）。
    /// 复用 PowerXXX/PowerVFX 的 FX/PowerVFX 高性能粒子 Shader，预热轻量粒子池响应敌人受击/击杀、
    /// 玩家受击与搜刮开箱事件，并联动 CinemachineCameraMicroShakeExtension 输出差异化镜头震感。
    /// </summary>
    public sealed class CombatHitFeedbackOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(CombatHitFeedbackOrchestrator);
        private const int ParticlePoolCapacity = 6;

        [Header("核心依赖引用")]
        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private PlayerCombatResilienceController playerCombatResilience;

        [SerializeField]
        private CinemachineCameraMicroShakeExtension cameraMicroShakeExtension;

        [Header("PowerVFX 粒子材质")]
        [SerializeField]
        private Material hitSparkMaterial;

        private ParticleSystem[] pooledSparkSystems = Array.Empty<ParticleSystem>();
        private int nextPoolCursor;
        private Material runtimeSparkMaterial;
        private Texture2D runtimeRadialSparkTexture;

        public int TotalVfxBurstCount { get; private set; }
        public Vector3 LastBurstWorldPosition { get; private set; }
        public int ActiveAliveParticleCount
        {
            get
            {
                int total = 0;
                for (int index = 0; index < pooledSparkSystems.Length; index++)
                {
                    if (pooledSparkSystems[index] != null)
                    {
                        total += pooledSparkSystems[index].particleCount;
                    }
                }

                return total;
            }
        }
        public string ActiveSparkMaterialShaderName =>
            ActiveParticleMaterial != null && ActiveParticleMaterial.shader != null
                ? ActiveParticleMaterial.shader.name
                : string.Empty;

        private Material ActiveParticleMaterial => runtimeSparkMaterial != null ? runtimeSparkMaterial : hitSparkMaterial;

        private void Awake()
        {
            ResolveMissingReferences();
            EnsureParticleMaterialAndTexture();
            PrewarmSparkParticlePool();
        }

        private void OnEnable()
        {
            ResolveMissingReferences();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            if (runtimeSparkMaterial != null)
            {
                Destroy(runtimeSparkMaterial);
                runtimeSparkMaterial = null;
            }

            if (runtimeRadialSparkTexture != null)
            {
                Destroy(runtimeRadialSparkTexture);
                runtimeRadialSparkTexture = null;
            }
        }

        public void TriggerImpactBurst(
            Vector3 worldPosition,
            Color primarySparkColor,
            Color secondarySparkColor,
            int particleCount,
            float particleSpeedMetersPerSecond,
            float cameraShakeTrauma)
        {
            if (pooledSparkSystems.Length == 0)
            {
                PrewarmSparkParticlePool();
            }

            ParticleSystem sparkSystem = pooledSparkSystems[nextPoolCursor];
            nextPoolCursor = (nextPoolCursor + 1) % pooledSparkSystems.Length;

            if (sparkSystem != null)
            {
                sparkSystem.transform.position = worldPosition;
                ParticleSystem.MainModule mainModule = sparkSystem.main;
                mainModule.startColor = new ParticleSystem.MinMaxGradient(primarySparkColor, secondarySparkColor);
                mainModule.startSpeed = new ParticleSystem.MinMaxCurve(
                    particleSpeedMetersPerSecond * 0.55f,
                    particleSpeedMetersPerSecond);

                sparkSystem.Clear();
                sparkSystem.Emit(Mathf.Clamp(particleCount, 6, 48));
                // 必须显式调用 Play，使通过 Emit 发射的池化火花粒子立即开始推进物理扩散与淡出。
                sparkSystem.Play(withChildren: false);
            }

            LastBurstWorldPosition = worldPosition;
            TotalVfxBurstCount++;

            if (cameraShakeTrauma > 0f && cameraMicroShakeExtension != null)
            {
                cameraMicroShakeExtension.AddTrauma(cameraShakeTrauma);
            }
        }

        private void SubscribeEvents()
        {
            EnemyCombatOrchestrator.AnyEnemyDamaged += HandleAnyEnemyDamaged;
            EnemyCombatOrchestrator.AnyEnemyDied += HandleAnyEnemyDied;
            WastelandScavengeNode.AnyNodeScavenged += HandleAnyNodeScavenged;

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged += HandlePlayerDamaged;
            }
        }

        private void UnsubscribeEvents()
        {
            EnemyCombatOrchestrator.AnyEnemyDamaged -= HandleAnyEnemyDamaged;
            EnemyCombatOrchestrator.AnyEnemyDied -= HandleAnyEnemyDied;
            WastelandScavengeNode.AnyNodeScavenged -= HandleAnyNodeScavenged;

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged -= HandlePlayerDamaged;
            }
        }

        private void HandleAnyEnemyDamaged(EnemyCombatOrchestrator enemy, int damageAmount)
        {
            if (enemy == null)
            {
                return;
            }

            Vector3 impactPosition = enemy.transform.position + new Vector3(0f, 1.15f, 0f);
            float trauma = enemy.IsBossUnit ? 0.36f : 0.26f;
            TriggerImpactBurst(
                impactPosition,
                primarySparkColor: new Color(1.0f, 0.78f, 0.24f, 1f),
                secondarySparkColor: new Color(0.32f, 0.85f, 1.0f, 1f),
                particleCount: enemy.IsBossUnit ? 26 : 18,
                particleSpeedMetersPerSecond: 6.2f,
                cameraShakeTrauma: trauma);
        }

        private void HandleAnyEnemyDied(EnemyCombatOrchestrator enemy)
        {
            if (enemy == null)
            {
                return;
            }

            Vector3 burstPosition = enemy.transform.position + new Vector3(0f, 1.0f, 0f);
            float trauma = enemy.IsBossUnit ? 0.68f : 0.45f;
            TriggerImpactBurst(
                burstPosition,
                primarySparkColor: new Color(1.0f, 0.44f, 0.12f, 1f),
                secondarySparkColor: new Color(1.0f, 0.90f, 0.42f, 1f),
                particleCount: enemy.IsBossUnit ? 42 : 28,
                particleSpeedMetersPerSecond: 8.0f,
                cameraShakeTrauma: trauma);
        }

        private void HandlePlayerDamaged(int damageAmount, int remainingHealth)
        {
            if (playerControl == null)
            {
                return;
            }

            Vector3 playerHitPosition = playerControl.transform.position + new Vector3(0f, 1.2f, 0f);
            float trauma = Mathf.Clamp(0.38f + (damageAmount / 120f), 0.38f, 0.68f);
            TriggerImpactBurst(
                playerHitPosition,
                primarySparkColor: new Color(1.0f, 0.22f, 0.16f, 1f),
                secondarySparkColor: new Color(1.0f, 0.64f, 0.22f, 1f),
                particleCount: 20,
                particleSpeedMetersPerSecond: 5.5f,
                cameraShakeTrauma: trauma);
        }

        private void HandleAnyNodeScavenged(WastelandScavengeNode scavengeNode, int alloyReward)
        {
            if (scavengeNode == null)
            {
                return;
            }

            Vector3 cratePosition = scavengeNode.transform.position + new Vector3(0f, 0.95f, 0f);
            TriggerImpactBurst(
                cratePosition,
                primarySparkColor: new Color(1.0f, 0.86f, 0.32f, 1f),
                secondarySparkColor: new Color(0.95f, 0.98f, 0.72f, 1f),
                particleCount: 22,
                particleSpeedMetersPerSecond: 4.2f,
                cameraShakeTrauma: 0.14f);
        }

        private void EnsureParticleMaterialAndTexture()
        {
            runtimeRadialSparkTexture = CreateRadialGlowTexture(64);

            // 必须克隆运行期材质实例，严禁原地修改共享 .mat 资产，避免跨场景卸载销毁动态贴图后导致后续场景采样全透明。
            if (hitSparkMaterial != null &&
                hitSparkMaterial.shader != null &&
                hitSparkMaterial.shader.isSupported &&
                hitSparkMaterial.shader.name != "Hidden/InternalErrorShader")
            {
                runtimeSparkMaterial = new Material(hitSparkMaterial)
                {
                    name = hitSparkMaterial.name + "_RuntimeInstance"
                };
            }
            else
            {
                Shader targetShader = Shader.Find("FX/PowerVFX") ??
                                      Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                                      Shader.Find("Particles/Standard Unlit");

                runtimeSparkMaterial = new Material(targetShader)
                {
                    name = "RuntimePowerVfxHitSparkMaterial"
                };
            }

            if (runtimeSparkMaterial.HasProperty("_MainTex"))
            {
                runtimeSparkMaterial.SetTexture("_MainTex", runtimeRadialSparkTexture);
            }

            if (runtimeSparkMaterial.HasProperty("_Color"))
            {
                runtimeSparkMaterial.SetColor("_Color", new Color(2.4f, 1.55f, 0.55f, 1f));
            }

            if (runtimeSparkMaterial.HasProperty("_ColorScale"))
            {
                runtimeSparkMaterial.SetFloat("_ColorScale", 2.0f);
            }

            if (runtimeSparkMaterial.HasProperty("_AlphaScale"))
            {
                runtimeSparkMaterial.SetFloat("_AlphaScale", 2.4f);
            }

            if (runtimeSparkMaterial.HasProperty("_PremultiVertexColor"))
            {
                runtimeSparkMaterial.SetInt("_PremultiVertexColor", 1);
            }

            if (runtimeSparkMaterial.HasProperty("_SrcMode"))
            {
                runtimeSparkMaterial.SetInt("_SrcMode", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }

            if (runtimeSparkMaterial.HasProperty("_DstMode"))
            {
                runtimeSparkMaterial.SetInt("_DstMode", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }

            if (runtimeSparkMaterial.HasProperty("_StencilComp"))
            {
                runtimeSparkMaterial.SetFloat("_StencilComp", (float)UnityEngine.Rendering.CompareFunction.Always);
            }

            if (runtimeSparkMaterial.HasProperty("_CullMode"))
            {
                runtimeSparkMaterial.SetFloat("_CullMode", (float)UnityEngine.Rendering.CullMode.Off);
            }

            if (runtimeSparkMaterial.HasProperty("_ZWriteMode"))
            {
                runtimeSparkMaterial.SetInt("_ZWriteMode", 0);
            }

            runtimeSparkMaterial.EnableKeyword("MIN_VERSION");
        }

        private void PrewarmSparkParticlePool()
        {
            pooledSparkSystems = new ParticleSystem[ParticlePoolCapacity];
            Material sparkMaterial = ActiveParticleMaterial;

            for (int index = 0; index < ParticlePoolCapacity; index++)
            {
                GameObject sparkObject = new GameObject($"PowerVfxHitSparkPool_{index}");
                sparkObject.transform.SetParent(transform, false);

                ParticleSystem particleSystem = sparkObject.AddComponent<ParticleSystem>();
                particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                ParticleSystem.MainModule mainModule = particleSystem.main;
                mainModule.playOnAwake = false;
                mainModule.loop = false;
                mainModule.duration = 0.6f;
                mainModule.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
                mainModule.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.46f);
                mainModule.startSpeed = new ParticleSystem.MinMaxCurve(4.2f, 7.8f);
                mainModule.gravityModifier = 0.75f;
                mainModule.simulationSpace = ParticleSystemSimulationSpace.World;
                mainModule.maxParticles = 64;

                ParticleSystem.EmissionModule emissionModule = particleSystem.emission;
                emissionModule.enabled = false;

                ParticleSystem.ShapeModule shapeModule = particleSystem.shape;
                shapeModule.enabled = true;
                shapeModule.shapeType = ParticleSystemShapeType.Sphere;
                shapeModule.radius = 0.25f;

                ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particleSystem.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

                ParticleSystemRenderer renderer = sparkObject.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.normalDirection = 1f;
                // FX/PowerVFX 顶点着色器需要法线、切线顶点流，缺省零向量会导致归一化 NaN 丢弃像素。
                renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
                {
                    ParticleSystemVertexStream.Position,
                    ParticleSystemVertexStream.Normal,
                    ParticleSystemVertexStream.Color,
                    ParticleSystemVertexStream.UV,
                    ParticleSystemVertexStream.Tangent
                });
                renderer.sharedMaterial = sparkMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                pooledSparkSystems[index] = particleSystem;
            }

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"PowerVFX 受击粒子池已预热（池容量={ParticlePoolCapacity}，Shader={ActiveSparkMaterialShaderName}）。");
        }

        private static Texture2D CreateRadialGlowTexture(int resolution)
        {
            Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, mipChain: false)
            {
                name = "ProceduralRadialSparkTexture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float halfSize = (resolution - 1) * 0.5f;
            for (int pixelY = 0; pixelY < resolution; pixelY++)
            {
                for (int pixelX = 0; pixelX < resolution; pixelX++)
                {
                    float normalizedX = (pixelX - halfSize) / halfSize;
                    float normalizedY = (pixelY - halfSize) / halfSize;
                    float radialDistance = Mathf.Sqrt((normalizedX * normalizedX) + (normalizedY * normalizedY));
                    float falloff = Mathf.Clamp01(1f - radialDistance);
                    float glowIntensity = falloff * falloff;
                    texture.SetPixel(pixelX, pixelY, new Color(1f, 1f, 1f, glowIntensity));
                }
            }

            texture.Apply();
            return texture;
        }

        private void ResolveMissingReferences()
        {
            if (playerControl == null)
            {
                playerControl = FindObjectOfType<PlayerControl>();
            }

            if (playerCombatResilience == null && playerControl != null)
            {
                playerCombatResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            }

            if (cameraMicroShakeExtension == null)
            {
                cameraMicroShakeExtension = FindObjectOfType<CinemachineCameraMicroShakeExtension>();
            }
        }
    }
}
