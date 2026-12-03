using System;
using BoxSouls;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Enemies;
using FeiTuGameWorld.Combat.Exploration;
using FeiTuGameWorld.Combat.Player;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using FTGameWorld.Streaming;
using UnityEngine;
using UnityEngine.UI;

namespace FeiTuGameWorld.Combat.Ui
{
    /// <summary>
    /// 《废土中的正义》Apocalypse 风格 UGUI 统一视图编排器（Orchestrator）。
    /// 集中驱动玩家血条/精力条数值读数、受击边缘红闪、右上角高熵合金与机甲状态卡、
    /// 顶部探索区域横幅、底部 Boss 专属血条、搜刮提示条以及双模式死亡决策弹窗。
    /// 若本地未导入商业 Synty InterfaceApocalypseHUD 贴图，自动回退为高对比工业废土色块且零报错。
    /// </summary>
    public sealed class ApocalypseHudViewOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(ApocalypseHudViewOrchestrator);

        private static ApocalypseHudViewOrchestrator activeInstance;

        public static bool HasActiveInstance => activeInstance != null && activeInstance.isActiveAndEnabled;

        [Header("核心运行期数据源")]
        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private PlayerCombatResilienceController playerCombatResilience;

        [SerializeField]
        private PlayerEconomyAndMechState playerEconomyAndMechState;

        [SerializeField]
        private DeathDecisionOrchestrator deathDecisionOrchestrator;

        [SerializeField]
        private WorldStreamingOrchestrator worldStreamingOrchestrator;

        [Header("左上角：生命与精力")]
        [SerializeField]
        private Text healthValueLabel;

        [SerializeField]
        private Text energyValueLabel;

        [SerializeField]
        private Image hitVignetteOverlayImage;

        [Header("右上角：高熵合金与机甲状态")]
        [SerializeField]
        private Text alloyBalanceLabel;

        [SerializeField]
        private Text mechStatusLabel;

        [SerializeField]
        private Image alloyStatusAccentImage;

        [Header("顶部中央：轻魂区域横幅")]
        [SerializeField]
        private CanvasGroup regionBannerCanvasGroup;

        [SerializeField]
        private Text regionBannerTitleLabel;

        [Min(0.5f)]
        [SerializeField]
        private float regionBannerDurationSeconds = 3.2f;

        [Header("底部中央：Boss 血条与搜刮提示")]
        [SerializeField]
        private GameObject bossHealthPanelRoot;

        [SerializeField]
        private Text bossDisplayNameLabel;

        [SerializeField]
        private Image bossHealthFillImage;

        [SerializeField]
        private GameObject scavengePromptPanelRoot;

        [SerializeField]
        private Text scavengePromptLabel;

        [Header("屏幕中央：双模式死亡决策弹窗")]
        [SerializeField]
        private GameObject deathDecisionModalRoot;

        [SerializeField]
        private Text deathDecisionTitleLabel;

        [SerializeField]
        private Button primaryDeathOptionButton;

        [SerializeField]
        private Text primaryDeathOptionButtonLabel;

        [SerializeField]
        private Text primaryDeathOptionDescriptionLabel;

        [SerializeField]
        private Button secondaryDeathOptionButton;

        [SerializeField]
        private Text secondaryDeathOptionButtonLabel;

        [SerializeField]
        private Text secondaryDeathOptionDescriptionLabel;

        [Header("可选视觉状态标记")]
        [SerializeField]
        private Image[] skinTrackedFrameImages = Array.Empty<Image>();

        private float regionBannerRemainingSeconds;
        private float hitVignetteAlpha;
        private float alloyGainHighlightRemainingSeconds;
        private BossEncounterZone cachedActiveBossZone;
        private float bossZonePollCooldownSeconds;
        private DeathResolutionOption primaryBoundOption;
        private DeathResolutionOption secondaryBoundOption;
        private bool hasPrimaryBoundOption;
        private bool hasSecondaryBoundOption;
        private Font runtimeChineseFont;

        public bool HasAppliedApocalypseSkin { get; private set; }
        public bool IsDeathModalVisible => deathDecisionModalRoot != null && deathDecisionModalRoot.activeSelf;
        public bool IsBossBarVisible => bossHealthPanelRoot != null && bossHealthPanelRoot.activeSelf;
        public bool IsScavengePromptVisible => scavengePromptPanelRoot != null && scavengePromptPanelRoot.activeSelf;
        public string CurrentRegionBannerText => regionBannerTitleLabel != null ? regionBannerTitleLabel.text : string.Empty;
        public string CurrentAlloyDisplayText => alloyBalanceLabel != null ? alloyBalanceLabel.text : string.Empty;
        public float CurrentHitVignetteAlpha => hitVignetteAlpha;

        private void Awake()
        {
            ResolveMissingRuntimeReferences();
            ApplyRuntimeChineseFontIfAvailable();
            EvaluateAndNormalizeFallbackSprites();
            WireModalButtons();

            if (deathDecisionModalRoot != null)
            {
                deathDecisionModalRoot.SetActive(false);
            }

            if (bossHealthPanelRoot != null)
            {
                bossHealthPanelRoot.SetActive(false);
            }

            if (scavengePromptPanelRoot != null)
            {
                scavengePromptPanelRoot.SetActive(false);
            }

            SetHitVignetteAlpha(0f);
        }

        private void OnDestroy()
        {
            if (runtimeChineseFont != null)
            {
                Destroy(runtimeChineseFont);
                runtimeChineseFont = null;
            }
        }

        private void OnEnable()
        {
            activeInstance = this;
            ResolveMissingRuntimeReferences();
            SubscribeEvents();
            RefreshEconomyAndMechDisplay();
            RefreshPlayerVitalsDisplay();

            if (worldStreamingOrchestrator != null)
            {
                ShowRegionBanner(worldStreamingOrchestrator.CurrentTrackedChunkCoordinate);
            }

            if (deathDecisionOrchestrator != null && deathDecisionOrchestrator.IsAwaitingPlayerDecision)
            {
                RefreshDeathDecisionModal(
                    deathDecisionOrchestrator.CurrentContext,
                    deathDecisionOrchestrator.CurrentOptions);
            }
        }

        private void OnDisable()
        {
            if (activeInstance == this)
            {
                activeInstance = null;
            }

            UnsubscribeEvents();
        }

        private void Update()
        {
            RefreshPlayerVitalsDisplay();
            UpdateRegionBannerFade(Time.unscaledDeltaTime);
            UpdateHitVignetteFade(Time.unscaledDeltaTime);
            UpdateAlloyPulseFeedback(Time.unscaledDeltaTime);
            UpdateBossHealthPanel(Time.unscaledDeltaTime);
            UpdateScavengePromptPanel();
        }

        /// <summary>
        /// 触发一次受击屏幕红边闪光（玩家受击时自动调用，也可供自动化测试触发）。
        /// </summary>
        public void TriggerDamageVignetteFlash(float intensity = 0.55f)
        {
            hitVignetteAlpha = Mathf.Clamp(Mathf.Max(hitVignetteAlpha, intensity), 0f, 0.85f);
            SetHitVignetteAlpha(hitVignetteAlpha);
        }

        private void SubscribeEvents()
        {
            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged += HandlePlayerDamaged;
                playerCombatResilience.PlayerRestored += HandlePlayerRestored;
            }

            if (playerEconomyAndMechState != null)
            {
                playerEconomyAndMechState.AlloyBalanceChanged += HandleAlloyBalanceChanged;
                playerEconomyAndMechState.MechPilotStateChanged += HandleMechPilotStateChanged;
            }

            if (deathDecisionOrchestrator != null)
            {
                deathDecisionOrchestrator.DeathDecisionOpened += HandleDeathDecisionOpened;
                deathDecisionOrchestrator.DeathDecisionResolved += HandleDeathDecisionResolved;
            }

            if (worldStreamingOrchestrator != null)
            {
                worldStreamingOrchestrator.TrackedChunkChanged += HandleTrackedChunkChanged;
            }
        }

        private void UnsubscribeEvents()
        {
            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDamaged -= HandlePlayerDamaged;
                playerCombatResilience.PlayerRestored -= HandlePlayerRestored;
            }

            if (playerEconomyAndMechState != null)
            {
                playerEconomyAndMechState.AlloyBalanceChanged -= HandleAlloyBalanceChanged;
                playerEconomyAndMechState.MechPilotStateChanged -= HandleMechPilotStateChanged;
            }

            if (deathDecisionOrchestrator != null)
            {
                deathDecisionOrchestrator.DeathDecisionOpened -= HandleDeathDecisionOpened;
                deathDecisionOrchestrator.DeathDecisionResolved -= HandleDeathDecisionResolved;
            }

            if (worldStreamingOrchestrator != null)
            {
                worldStreamingOrchestrator.TrackedChunkChanged -= HandleTrackedChunkChanged;
            }
        }

        private void WireModalButtons()
        {
            if (primaryDeathOptionButton != null)
            {
                primaryDeathOptionButton.onClick.RemoveAllListeners();
                primaryDeathOptionButton.onClick.AddListener(HandlePrimaryDeathOptionClicked);
            }

            if (secondaryDeathOptionButton != null)
            {
                secondaryDeathOptionButton.onClick.RemoveAllListeners();
                secondaryDeathOptionButton.onClick.AddListener(HandleSecondaryDeathOptionClicked);
            }
        }

        private void HandlePrimaryDeathOptionClicked()
        {
            if (hasPrimaryBoundOption && deathDecisionOrchestrator != null)
            {
                deathDecisionOrchestrator.TrySelectOption(primaryBoundOption);
            }
        }

        private void HandleSecondaryDeathOptionClicked()
        {
            if (hasSecondaryBoundOption && deathDecisionOrchestrator != null)
            {
                deathDecisionOrchestrator.TrySelectOption(secondaryBoundOption);
            }
        }

        private void HandlePlayerDamaged(int damageAmount, int remainingHealth)
        {
            float normalizedIntensity = Mathf.Clamp(0.32f + (damageAmount / 80f), 0.35f, 0.72f);
            TriggerDamageVignetteFlash(normalizedIntensity);
            RefreshPlayerVitalsDisplay();
        }

        private void HandlePlayerRestored()
        {
            SetHitVignetteAlpha(0f);
            RefreshPlayerVitalsDisplay();
        }

        private void HandleAlloyBalanceChanged(int updatedBalance)
        {
            alloyGainHighlightRemainingSeconds = 0.65f;
            RefreshEconomyAndMechDisplay();
        }

        private void HandleMechPilotStateChanged(bool pilotingMech)
        {
            RefreshEconomyAndMechDisplay();
        }

        private void HandleTrackedChunkChanged(WorldChunkCoordinate previousChunk, WorldChunkCoordinate nextChunk)
        {
            ShowRegionBanner(nextChunk);
        }

        private void HandleDeathDecisionOpened(
            DeathDecisionContext decisionContext,
            DeathOptionAvailability[] availableOptions)
        {
            RefreshDeathDecisionModal(decisionContext, availableOptions);
        }

        private void HandleDeathDecisionResolved(DeathResolutionOption selectedOption)
        {
            if (deathDecisionModalRoot != null)
            {
                deathDecisionModalRoot.SetActive(false);
            }

            hasPrimaryBoundOption = false;
            hasSecondaryBoundOption = false;
        }

        private void RefreshPlayerVitalsDisplay()
        {
            if (playerControl == null || playerControl.characterStats == null)
            {
                return;
            }

            CharacterStats stats = playerControl.characterStats;
            if (healthValueLabel != null)
            {
                healthValueLabel.text = $"生命  {Mathf.Max(0, stats.hp)} / {Mathf.Max(1, stats.maxHp)}";
            }

            if (energyValueLabel != null)
            {
                energyValueLabel.text = $"精力  {Mathf.RoundToInt(Mathf.Max(0f, stats.energy))} / {Mathf.RoundToInt(Mathf.Max(1f, stats.maxEnergy))}";
            }
        }

        private void RefreshEconomyAndMechDisplay()
        {
            if (playerEconomyAndMechState == null)
            {
                return;
            }

            if (alloyBalanceLabel != null)
            {
                alloyBalanceLabel.text = $"高熵合金  {playerEconomyAndMechState.HighEntropyAlloyBalance}";
            }

            if (mechStatusLabel != null)
            {
                bool isPilotingMech = playerEconomyAndMechState.IsPilotingMech;
                mechStatusLabel.text = isPilotingMech
                    ? "机甲：驾驶中（可野外合金复活）"
                    : "机甲：徒步（按 M 切换机甲）";
                mechStatusLabel.color = isPilotingMech
                    ? new Color(0.38f, 0.92f, 0.78f, 1f)
                    : new Color(0.84f, 0.80f, 0.72f, 1f);
            }
        }

        private void ShowRegionBanner(WorldChunkCoordinate chunkCoordinate)
        {
            string resolvedTitle = WastelandRegionNameResolver.ResolveRegionTitle(chunkCoordinate);
            if (regionBannerTitleLabel != null)
            {
                regionBannerTitleLabel.text = resolvedTitle;
            }

            regionBannerRemainingSeconds = regionBannerDurationSeconds;
            if (regionBannerCanvasGroup != null)
            {
                regionBannerCanvasGroup.alpha = 1f;
            }
        }

        private void UpdateRegionBannerFade(float deltaTime)
        {
            if (regionBannerCanvasGroup == null)
            {
                return;
            }

            if (regionBannerRemainingSeconds > 0f)
            {
                regionBannerRemainingSeconds = Mathf.Max(0f, regionBannerRemainingSeconds - deltaTime);
                regionBannerCanvasGroup.alpha = Mathf.Clamp01(regionBannerRemainingSeconds / 0.8f);
            }
            else
            {
                regionBannerCanvasGroup.alpha = 0f;
            }
        }

        private void UpdateHitVignetteFade(float deltaTime)
        {
            if (hitVignetteAlpha <= 0f)
            {
                return;
            }

            hitVignetteAlpha = Mathf.Max(0f, hitVignetteAlpha - (deltaTime * 1.9f));
            SetHitVignetteAlpha(hitVignetteAlpha);
        }

        private void UpdateAlloyPulseFeedback(float deltaTime)
        {
            if (alloyStatusAccentImage == null)
            {
                return;
            }

            if (alloyGainHighlightRemainingSeconds > 0f)
            {
                alloyGainHighlightRemainingSeconds = Mathf.Max(0f, alloyGainHighlightRemainingSeconds - deltaTime);
                float pulseFactor = Mathf.Clamp01(alloyGainHighlightRemainingSeconds / 0.65f);
                alloyStatusAccentImage.color = Color.Lerp(
                    new Color(0.86f, 0.64f, 0.24f, 0.92f),
                    new Color(1.0f, 0.95f, 0.62f, 1.0f),
                    pulseFactor);
            }
        }

        private void UpdateBossHealthPanel(float deltaTime)
        {
            if (bossHealthPanelRoot == null)
            {
                return;
            }

            bossZonePollCooldownSeconds -= deltaTime;
            if (bossZonePollCooldownSeconds <= 0f)
            {
                bossZonePollCooldownSeconds = 0.2f;
                cachedActiveBossZone = FindActiveBossEncounterZone();
            }

            bool shouldShowBossBar =
                cachedActiveBossZone != null &&
                cachedActiveBossZone.IsEncounterActive &&
                cachedActiveBossZone.BossEnemy != null &&
                !cachedActiveBossZone.BossEnemy.IsDead;

            if (bossHealthPanelRoot.activeSelf != shouldShowBossBar)
            {
                bossHealthPanelRoot.SetActive(shouldShowBossBar);
            }

            if (!shouldShowBossBar)
            {
                return;
            }

            EnemyCombatOrchestrator bossEnemy = cachedActiveBossZone.BossEnemy;
            int maxHealth = Mathf.Max(1, bossEnemy.characterStats.maxHp);
            int currentHealth = Mathf.Clamp(bossEnemy.characterStats.hp, 0, maxHealth);

            if (bossDisplayNameLabel != null)
            {
                bossDisplayNameLabel.text = $"{cachedActiveBossZone.BossEncounterDisplayName}   {currentHealth} / {maxHealth}";
            }

            if (bossHealthFillImage != null)
            {
                bossHealthFillImage.fillAmount = (float)currentHealth / maxHealth;
            }
        }

        private void UpdateScavengePromptPanel()
        {
            if (scavengePromptPanelRoot == null)
            {
                return;
            }

            WastelandScavengeNode activeNode = WastelandScavengeNode.ActivePromptNode;
            bool shouldShowPrompt = activeNode != null && !activeNode.IsLooted && !IsDeathModalVisible;

            if (scavengePromptPanelRoot.activeSelf != shouldShowPrompt)
            {
                scavengePromptPanelRoot.SetActive(shouldShowPrompt);
            }

            if (shouldShowPrompt && scavengePromptLabel != null)
            {
                scavengePromptLabel.text = $"[E] 搜刮 {activeNode.LootDisplayName}（+{activeNode.HighEntropyAlloyReward} 高熵合金）";
            }
        }

        private void RefreshDeathDecisionModal(
            DeathDecisionContext decisionContext,
            DeathOptionAvailability[] availableOptions)
        {
            if (deathDecisionModalRoot == null)
            {
                return;
            }

            deathDecisionModalRoot.SetActive(true);

            if (deathDecisionTitleLabel != null)
            {
                deathDecisionTitleLabel.text = decisionContext.EncounterMode == DeathEncounterMode.BossChallenge
                    ? $"Boss 挑战受挫：{deathDecisionOrchestrator.ActiveBossDisplayName}"
                    : "你在废土野外陷入昏迷";
            }

            BindDeathOptionSlot(
                availableOptions,
                optionIndex: 0,
                primaryDeathOptionButton,
                primaryDeathOptionButtonLabel,
                primaryDeathOptionDescriptionLabel,
                out primaryBoundOption,
                out hasPrimaryBoundOption);

            BindDeathOptionSlot(
                availableOptions,
                optionIndex: 1,
                secondaryDeathOptionButton,
                secondaryDeathOptionButtonLabel,
                secondaryDeathOptionDescriptionLabel,
                out secondaryBoundOption,
                out hasSecondaryBoundOption);
        }

        private static void BindDeathOptionSlot(
            DeathOptionAvailability[] options,
            int optionIndex,
            Button targetButton,
            Text buttonLabel,
            Text descriptionLabel,
            out DeathResolutionOption boundOption,
            out bool hasBoundOption)
        {
            if (options == null || optionIndex >= options.Length)
            {
                boundOption = default;
                hasBoundOption = false;
                if (targetButton != null)
                {
                    targetButton.gameObject.SetActive(false);
                }

                if (descriptionLabel != null)
                {
                    descriptionLabel.gameObject.SetActive(false);
                }

                return;
            }

            DeathOptionAvailability option = options[optionIndex];
            boundOption = option.Option;
            hasBoundOption = true;

            if (targetButton != null)
            {
                targetButton.gameObject.SetActive(true);
                targetButton.interactable = option.IsAvailable;
            }

            if (buttonLabel != null)
            {
                buttonLabel.text = $"[{optionIndex + 1}] {option.DisplayTitle}";
            }

            if (descriptionLabel != null)
            {
                descriptionLabel.gameObject.SetActive(true);
                descriptionLabel.text = option.IsAvailable
                    ? option.Description
                    : $"不可用：{option.UnavailableReason}";
                descriptionLabel.color = option.IsAvailable
                    ? new Color(0.88f, 0.86f, 0.80f, 1f)
                    : new Color(1.0f, 0.44f, 0.40f, 1f);
            }
        }

        private void ApplyRuntimeChineseFontIfAvailable()
        {
            // 在 Windows 桌面运行期动态匹配系统雅黑/黑体字体，确保所有中文地名与数值清晰渲染且不把 OS 字体写入场景资产。
            try
            {
                string[] preferredOsFonts = { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" };
                runtimeChineseFont = Font.CreateDynamicFontFromOSFont(preferredOsFonts, 22);
                if (runtimeChineseFont == null)
                {
                    return;
                }

                Text[] allHudLabels = GetComponentsInChildren<Text>(includeInactive: true);
                for (int index = 0; index < allHudLabels.Length; index++)
                {
                    if (allHudLabels[index] != null)
                    {
                        allHudLabels[index].font = runtimeChineseFont;
                    }
                }
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogWarning(ModuleName, $"加载运行期中文字体失败，沿用默认字体：{exception.Message}");
            }
        }

        private void EvaluateAndNormalizeFallbackSprites()
        {
            int skinnedCount = 0;
            if (skinTrackedFrameImages != null)
            {
                for (int index = 0; index < skinTrackedFrameImages.Length; index++)
                {
                    Image frameImage = skinTrackedFrameImages[index];
                    if (frameImage == null)
                    {
                        continue;
                    }

                    if (frameImage.sprite != null)
                    {
                        skinnedCount++;
                    }
                    else
                    {
                        // 当远端仓库未导入本地商业 Synty HUD 贴图时，降级为纯色矩形渲染，避免 Sliced 模式渲染异常。
                        frameImage.type = Image.Type.Simple;
                    }
                }
            }

            HasAppliedApocalypseSkin = skinnedCount > 0;
            WorldStreamingLogger.LogInfo(
                ModuleName,
                HasAppliedApocalypseSkin
                    ? $"Apocalypse HUD UGUI 换肤已就绪（命中 {skinnedCount} 处商业贴图槽位）。"
                    : "未检测到本地 Apocalypse HUD 商业贴图，已自动启用工业废土纯色安全回退外观。");
        }

        private void SetHitVignetteAlpha(float alpha)
        {
            if (hitVignetteOverlayImage == null)
            {
                return;
            }

            Color color = hitVignetteOverlayImage.color;
            color.a = alpha;
            hitVignetteOverlayImage.color = color;
        }

        private void ResolveMissingRuntimeReferences()
        {
            if (playerControl == null)
            {
                playerControl = FindObjectOfType<PlayerControl>();
            }

            if (playerCombatResilience == null && playerControl != null)
            {
                playerCombatResilience = playerControl.GetComponent<PlayerCombatResilienceController>();
            }

            if (playerEconomyAndMechState == null && playerControl != null)
            {
                playerEconomyAndMechState = playerControl.GetComponent<PlayerEconomyAndMechState>();
            }

            if (deathDecisionOrchestrator == null)
            {
                deathDecisionOrchestrator = FindObjectOfType<DeathDecisionOrchestrator>();
            }

            if (worldStreamingOrchestrator == null)
            {
                worldStreamingOrchestrator = FindObjectOfType<WorldStreamingOrchestrator>();
            }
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
    }
}
