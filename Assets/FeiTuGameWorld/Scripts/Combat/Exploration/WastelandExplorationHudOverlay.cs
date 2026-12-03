using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Ui;
using FTGameWorld.Coordinates;
using FTGameWorld.Streaming;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Exploration
{
    /// <summary>
    /// 轻魂类探索区域大标题横幅与 Boss 战底部专属血条 HUD。
    /// 跨区块时平滑淡入展示《废土中的正义》地名；进入 Boss 挑战区时在屏幕下方呈现 Boss 名称与血量。
    /// </summary>
    public sealed class WastelandExplorationHudOverlay : MonoBehaviour
    {
        [SerializeField]
        private WorldStreamingOrchestrator worldStreamingOrchestrator;

        [Min(0.5f)]
        [SerializeField]
        private float regionBannerDurationSeconds = 3.2f;

        private string currentRegionBannerTitle = string.Empty;
        private float regionBannerRemainingSeconds;
        private BossEncounterZone cachedActiveBossZone;
        private float bossZonePollCooldownSeconds;

        private GUIStyle bannerTitleStyle;
        private GUIStyle bossNameStyle;
        private Texture2D solidPixelTexture;

        public string CurrentRegionTitle => currentRegionBannerTitle;

        private void Awake()
        {
            if (worldStreamingOrchestrator == null)
            {
                worldStreamingOrchestrator = GetComponent<WorldStreamingOrchestrator>();
            }
        }

        private void OnEnable()
        {
            if (worldStreamingOrchestrator != null)
            {
                worldStreamingOrchestrator.TrackedChunkChanged += HandleTrackedChunkChanged;
                ShowRegionBannerForCoordinate(worldStreamingOrchestrator.CurrentTrackedChunkCoordinate);
            }
        }

        private void OnDisable()
        {
            if (worldStreamingOrchestrator != null)
            {
                worldStreamingOrchestrator.TrackedChunkChanged -= HandleTrackedChunkChanged;
            }
        }

        private void OnDestroy()
        {
            if (solidPixelTexture != null)
            {
                Destroy(solidPixelTexture);
            }
        }

        private void Update()
        {
            if (regionBannerRemainingSeconds > 0f)
            {
                regionBannerRemainingSeconds = Mathf.Max(0f, regionBannerRemainingSeconds - Time.unscaledDeltaTime);
            }

            bossZonePollCooldownSeconds -= Time.unscaledDeltaTime;
            if (bossZonePollCooldownSeconds <= 0f)
            {
                bossZonePollCooldownSeconds = 0.25f;
                cachedActiveBossZone = FindActiveBossEncounterZone();
            }
        }

        private void OnGUI()
        {
            // Apocalypse UGUI 已接管区域横幅与 Boss 血条渲染时跳过旧 IMGUI 绘制，仍保留 CurrentRegionTitle 状态同步。
            if (ApocalypseHudViewOrchestrator.HasActiveInstance)
            {
                return;
            }

            EnsureStylesAndPixel();

            if (regionBannerRemainingSeconds > 0f && !string.IsNullOrEmpty(currentRegionBannerTitle))
            {
                DrawRegionBanner();
            }

            if (cachedActiveBossZone != null &&
                cachedActiveBossZone.IsEncounterActive &&
                cachedActiveBossZone.BossEnemy != null &&
                !cachedActiveBossZone.BossEnemy.IsDead)
            {
                DrawBossHealthBar(cachedActiveBossZone.BossEncounterDisplayName, cachedActiveBossZone.BossEnemy);
            }
        }

        private void HandleTrackedChunkChanged(WorldChunkCoordinate previousChunk, WorldChunkCoordinate nextChunk)
        {
            ShowRegionBannerForCoordinate(nextChunk);
        }

        private void ShowRegionBannerForCoordinate(WorldChunkCoordinate coordinate)
        {
            currentRegionBannerTitle = WastelandRegionNameResolver.ResolveRegionTitle(coordinate);
            regionBannerRemainingSeconds = regionBannerDurationSeconds;
        }

        private void DrawRegionBanner()
        {
            float alpha = Mathf.Clamp01(regionBannerRemainingSeconds / 0.8f);
            Color previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            const float bannerWidth = 480f;
            const float bannerHeight = 52f;
            Rect bannerRect = new Rect((Screen.width - bannerWidth) * 0.5f, 34f, bannerWidth, bannerHeight);
            GUI.Box(bannerRect, string.Empty);
            GUI.Label(bannerRect, currentRegionBannerTitle, bannerTitleStyle);

            GUI.color = previousColor;
        }

        private void DrawBossHealthBar(string bossDisplayName, EnemyCombatOrchestrator bossEnemy)
        {
            int maxHealth = Mathf.Max(1, bossEnemy.characterStats.maxHp);
            int currentHealth = Mathf.Clamp(bossEnemy.characterStats.hp, 0, maxHealth);
            float healthRate = (float)currentHealth / maxHealth;

            const float barWidth = 560f;
            const float barHeight = 20f;
            float leftX = (Screen.width - barWidth) * 0.5f;
            float barTopY = Screen.height - 62f;

            GUI.Label(new Rect(leftX, barTopY - 26f, barWidth, 24f), $"{bossDisplayName}   {currentHealth} / {maxHealth}", bossNameStyle);

            Color previousColor = GUI.color;
            GUI.color = new Color(0.12f, 0.12f, 0.14f, 0.90f);
            GUI.DrawTexture(new Rect(leftX - 2f, barTopY - 2f, barWidth + 4f, barHeight + 4f), solidPixelTexture);

            GUI.color = new Color(0.82f, 0.16f, 0.14f, 0.96f);
            GUI.DrawTexture(new Rect(leftX, barTopY, barWidth * healthRate, barHeight), solidPixelTexture);
            GUI.color = previousColor;
        }

        private static BossEncounterZone FindActiveBossEncounterZone()
        {
            BossEncounterZone[] zones = FindObjectsOfType<BossEncounterZone>();
            for (int index = 0; index < zones.Length; index++)
            {
                if (zones[index] != null && zones[index].IsEncounterActive)
                {
                    return zones[index];
                }
            }

            return null;
        }

        private void EnsureStylesAndPixel()
        {
            if (bannerTitleStyle == null)
            {
                bannerTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                bannerTitleStyle.normal.textColor = new Color(0.96f, 0.92f, 0.80f, 1f);
            }

            if (bossNameStyle == null)
            {
                bossNameStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                bossNameStyle.normal.textColor = new Color(1.0f, 0.86f, 0.55f, 1f);
            }

            if (solidPixelTexture == null)
            {
                solidPixelTexture = new Texture2D(1, 1);
                solidPixelTexture.SetPixel(0, 0, Color.white);
                solidPixelTexture.Apply();
            }
        }
    }
}
