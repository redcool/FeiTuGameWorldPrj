using System.Collections.Generic;
using BoxSouls;
using FeiTuGameWorld.Combat.Death;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Ui;
using FTGameWorld.Diagnostics;
using FTGameWorld.Streaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace FeiTuGameWorld.WorldIntegration.Editor
{
    /// <summary>
    /// 《废土中的正义》Apocalypse HUD UGUI 场景装配构建器。
    /// 在构建 PersistentWorld.unity 时自动搭建全套 UGUI 面板（血条/精力条、高熵合金与机甲卡、武器栏、
    /// 区域横幅、Boss 专属血条、搜刮提示条与死亡决策弹窗），本地存在商业 Synty InterfaceApocalypseHUD
    /// 贴图时自动绑定 9 宫格贴图与废土图标，无本地商业素材时安全回退为工业废土配色方案。
    /// </summary>
    public static class ApocalypseHudSkinBuilder
    {
        private const string ModuleName = nameof(ApocalypseHudSkinBuilder);
        private const string HudSpritesRoot = "Assets/FeiTuGameWorld/ExternalArt/Synty/InterfaceApocalypseHUD/Sprites";

        private const string RustyBarFramePath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Bar_MetalRusty01.png";
        private const string SteelBarFramePath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Bar_Metal01.png";
        private const string RustyBoxPrimaryPath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Box_Rusty01.png";
        private const string RustyBoxSecondaryPath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Box_Rusty02.png";
        private const string MetalBoxPath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Box_Metal01.png";
        private const string SolidBackingBoxPath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Box_Solid01.png";
        private const string RustyBoltsButtonPath = HudSpritesRoot + "/Apocalypse/SPR_Apocalypse_Box_RustyBolts01.png";
        private const string GrungeFrameBorderPath = HudSpritesRoot + "/HUD/SPR_HUD_Frame_Border_Grunge_Med.png";
        private const string HorizontalBarFillPath = HudSpritesRoot + "/HUD/SPR_Background_Bar_Horiz.png";
        private const string HazardStripesPath = HudSpritesRoot + "/HUD/SPR_Background_HazardStripes.png";
        private const string HealthIconPath = HudSpritesRoot + "/Icons_Status/ICON_Status_Health01.png";
        private const string EnergyIconPath = HudSpritesRoot + "/Icons_Status/ICON_Status_Armor.png";
        private const string AlloyIconPath = HudSpritesRoot + "/Icons_Inventory/ICON_Inventory_Minerals.png";
        private const string RightMeleeIconPath = HudSpritesRoot + "/Icons_Weapons/ICON_SM_Wep_FireAxe_01_Clean.png";
        private const string LeftMeleeIconPath = HudSpritesRoot + "/Icons_Weapons/ICON_SM_Wep_Hammer_01_Clean.png";

        public static ApocalypseHudViewOrchestrator BuildAndWireApocalypseHudCanvas(
            PlayerControl playerControl,
            PlayerCombatResilienceController playerCombatResilience,
            PlayerEconomyAndMechState playerEconomyAndMechState,
            DeathDecisionOrchestrator deathDecisionOrchestrator,
            WorldStreamingOrchestrator worldStreamingOrchestrator)
        {
            EnsureEventSystemPresent();

            Font fallbackFont = LoadDefaultUiFont();
            Sprite rustyBarSprite = LoadSpriteIfPresent(RustyBarFramePath);
            Sprite steelBarSprite = LoadSpriteIfPresent(SteelBarFramePath);
            Sprite rustyBoxPrimarySprite = LoadSpriteIfPresent(RustyBoxPrimaryPath);
            Sprite rustyBoxSecondarySprite = LoadSpriteIfPresent(RustyBoxSecondaryPath);
            Sprite metalBoxSprite = LoadSpriteIfPresent(MetalBoxPath);
            Sprite solidBackingBoxSprite = LoadSpriteIfPresent(SolidBackingBoxPath);
            Sprite buttonBoltsSprite = LoadSpriteIfPresent(RustyBoltsButtonPath);
            Sprite grungeBorderSprite = LoadSpriteIfPresent(GrungeFrameBorderPath);
            Sprite barFillSprite = LoadSpriteIfPresent(HorizontalBarFillPath);
            Sprite hazardStripesSprite = LoadSpriteIfPresent(HazardStripesPath);
            Sprite healthIconSprite = LoadSpriteIfPresent(HealthIconPath);
            Sprite energyIconSprite = LoadSpriteIfPresent(EnergyIconPath);
            Sprite alloyIconSprite = LoadSpriteIfPresent(AlloyIconPath);
            Sprite rightMeleeSprite = LoadSpriteIfPresent(RightMeleeIconPath);
            Sprite leftMeleeSprite = LoadSpriteIfPresent(LeftMeleeIconPath);

            List<Image> skinTrackedFrames = new List<Image>();

            // 1. 创建主 HUD Canvas（1920x1080 参考分辨率等比缩放）。
            GameObject canvasObject = new GameObject("PlayerHUDCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            ApocalypseHudViewOrchestrator hudOrchestrator = canvasObject.AddComponent<ApocalypseHudViewOrchestrator>();

            // 2. 全屏受击红闪遮罩（默认透明，不拦截射线）。
            Image hitVignetteImage = CreateStretchImage(
                "DamageHitVignetteOverlay",
                canvasObject.transform,
                sprite: null,
                color: new Color(0.75f, 0.08f, 0.06f, 0f),
                raycastTarget: false);

            // 3. 左上角：生命条与精力条面板（沿用 BoxSouls PlayerUIControl.hpBarSlider / energyBarSlider 绑定）。
            GameObject vitalsPanel = CreateAnchoredPanel(
                "ApocalypseVitalsPanel",
                canvasObject.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPosition: new Vector2(28f, -26f),
                sizeDelta: new Vector2(460f, 134f),
                sprite: rustyBoxPrimarySprite,
                backingSprite: solidBackingBoxSprite,
                color: rustyBoxPrimarySprite != null
                    ? new Color(0.56f, 0.53f, 0.48f, 0.98f)
                    : new Color(0.11f, 0.12f, 0.13f, 0.88f),
                backingColor: new Color(0.08f, 0.09f, 0.10f, 0.90f),
                skinTrackedFrames);

            Slider healthSlider = CreateApocalypseResourceSlider(
                "HPSlider",
                vitalsPanel.transform,
                anchoredPosition: new Vector2(72f, -22f),
                sizeDelta: new Vector2(362f, 36f),
                frameSprite: rustyBarSprite,
                fillSprite: barFillSprite,
                trackColor: new Color(0.12f, 0.08f, 0.08f, 0.95f),
                fillColor: new Color(0.82f, 0.19f, 0.16f, 0.98f),
                fallbackFont,
                out Text healthValueLabel,
                skinTrackedFrames);

            CreateIconBadge(
                "HealthIconBadge",
                vitalsPanel.transform,
                anchoredPosition: new Vector2(20f, -20f),
                sizeDelta: new Vector2(40f, 40f),
                iconSprite: healthIconSprite,
                iconColor: new Color(0.96f, 0.34f, 0.28f, 1f));

            Slider energySlider = CreateApocalypseResourceSlider(
                "EnergySlider",
                vitalsPanel.transform,
                anchoredPosition: new Vector2(72f, -76f),
                sizeDelta: new Vector2(332f, 32f),
                frameSprite: steelBarSprite ?? rustyBarSprite,
                fillSprite: barFillSprite,
                trackColor: new Color(0.11f, 0.11f, 0.09f, 0.95f),
                fillColor: new Color(0.86f, 0.65f, 0.20f, 0.98f),
                fallbackFont,
                out Text energyValueLabel,
                skinTrackedFrames);

            CreateIconBadge(
                "EnergyIconBadge",
                vitalsPanel.transform,
                anchoredPosition: new Vector2(20f, -74f),
                sizeDelta: new Vector2(38f, 38f),
                iconSprite: energyIconSprite,
                iconColor: new Color(0.95f, 0.78f, 0.32f, 1f));

            if (playerControl != null && playerControl.playerUIControl != null)
            {
                playerControl.playerUIControl.hpBarSlider = healthSlider;
                playerControl.playerUIControl.energyBarSlider = energySlider;
            }

            // 4. 右上角：高熵合金与机甲状态卡。
            GameObject economyPanel = CreateAnchoredPanel(
                "ApocalypseEconomyPanel",
                canvasObject.transform,
                anchorMin: new Vector2(1f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(1f, 1f),
                anchoredPosition: new Vector2(-28f, -26f),
                sizeDelta: new Vector2(390f, 114f),
                sprite: rustyBoxSecondarySprite ?? rustyBoxPrimarySprite,
                backingSprite: solidBackingBoxSprite,
                color: rustyBoxSecondarySprite != null
                    ? new Color(0.56f, 0.53f, 0.48f, 0.98f)
                    : new Color(0.11f, 0.12f, 0.13f, 0.88f),
                backingColor: new Color(0.08f, 0.09f, 0.10f, 0.90f),
                skinTrackedFrames);

            Image alloyAccentStripe = CreateAnchoredImage(
                "AlloyHazardAccent",
                economyPanel.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, 0f),
                sizeDelta: new Vector2(-12f, 10f),
                sprite: hazardStripesSprite,
                color: new Color(0.86f, 0.64f, 0.24f, 0.92f),
                useSliced: false);

            CreateIconBadge(
                "AlloyIconBadge",
                economyPanel.transform,
                anchoredPosition: new Vector2(20f, -26f),
                sizeDelta: new Vector2(40f, 40f),
                iconSprite: alloyIconSprite,
                iconColor: new Color(1.0f, 0.82f, 0.34f, 1f));

            Text alloyBalanceLabel = CreateLabel(
                "AlloyBalanceLabel",
                economyPanel.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPosition: new Vector2(72f, -24f),
                sizeDelta: new Vector2(-88f, 36f),
                initialText: "高熵合金  100",
                font: fallbackFont,
                fontSize: 22,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleLeft,
                color: new Color(1.0f, 0.88f, 0.46f, 1f));

            Text mechStatusLabel = CreateLabel(
                "MechStatusLabel",
                economyPanel.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPosition: new Vector2(22f, -68f),
                sizeDelta: new Vector2(-36f, 30f),
                initialText: "机甲：徒步（按 M 切换机甲）",
                font: fallbackFont,
                fontSize: 16,
                fontStyle: FontStyle.Normal,
                alignment: TextAnchor.MiddleLeft,
                color: new Color(0.84f, 0.80f, 0.72f, 1f));

            // 5. 左下角：废土近战武器槽位（保持与 BoxSouls PlayerUIControl.leftWeapon / rightWeapon 兼容）。
            GameObject weaponPanel = CreateAnchoredPanel(
                "ApocalypseWeaponPanel",
                canvasObject.transform,
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(0f, 0f),
                pivot: new Vector2(0f, 0f),
                anchoredPosition: new Vector2(28f, 26f),
                sizeDelta: new Vector2(268f, 114f),
                sprite: metalBoxSprite ?? rustyBoxPrimarySprite,
                backingSprite: solidBackingBoxSprite,
                color: metalBoxSprite != null
                    ? new Color(0.52f, 0.50f, 0.46f, 0.96f)
                    : new Color(0.11f, 0.12f, 0.13f, 0.86f),
                backingColor: new Color(0.08f, 0.09f, 0.10f, 0.90f),
                skinTrackedFrames);

            Image leftWeaponImage = CreateWeaponSlot(
                "Left",
                "左 · 管钳",
                weaponPanel.transform,
                anchoredPosition: new Vector2(16f, 14f),
                frameSprite: grungeBorderSprite,
                backingSprite: solidBackingBoxSprite,
                weaponSprite: leftMeleeSprite,
                fallbackFont,
                skinTrackedFrames);

            Image rightWeaponImage = CreateWeaponSlot(
                "Right",
                "右 · 砍刀",
                weaponPanel.transform,
                anchoredPosition: new Vector2(142f, 14f),
                frameSprite: grungeBorderSprite,
                backingSprite: solidBackingBoxSprite,
                weaponSprite: rightMeleeSprite,
                fallbackFont,
                skinTrackedFrames);

            if (playerControl != null && playerControl.playerUIControl != null)
            {
                playerControl.playerUIControl.leftWeapon = leftWeaponImage;
                playerControl.playerUIControl.rightWeapon = rightWeaponImage;
            }

            // 6. 顶部中央：轻魂类探索区域横幅。
            GameObject regionBannerPanel = CreateAnchoredPanel(
                "ApocalypseRegionBanner",
                canvasObject.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, -34f),
                sizeDelta: new Vector2(560f, 70f),
                sprite: metalBoxSprite ?? grungeBorderSprite,
                backingSprite: solidBackingBoxSprite,
                color: metalBoxSprite != null
                    ? new Color(0.52f, 0.50f, 0.46f, 0.96f)
                    : new Color(0.10f, 0.11f, 0.12f, 0.84f),
                backingColor: new Color(0.08f, 0.09f, 0.10f, 0.90f),
                skinTrackedFrames);

            CanvasGroup regionBannerCanvasGroup = regionBannerPanel.AddComponent<CanvasGroup>();
            regionBannerCanvasGroup.interactable = false;
            regionBannerCanvasGroup.blocksRaycasts = false;

            Text regionBannerTitleLabel = CreateLabel(
                "RegionBannerTitleLabel",
                regionBannerPanel.transform,
                anchorMin: Vector2.zero,
                anchorMax: Vector2.one,
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-28f, -12f),
                initialText: "03 号掩体 · 后勤宿舍外围",
                font: fallbackFont,
                fontSize: 28,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleCenter,
                color: new Color(0.97f, 0.92f, 0.78f, 1f));

            // 7. 底部中央：Boss 专属血条。
            GameObject bossPanel = CreateAnchoredPanel(
                "ApocalypseBossHealthPanel",
                canvasObject.transform,
                anchorMin: new Vector2(0.5f, 0f),
                anchorMax: new Vector2(0.5f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPosition: new Vector2(0f, 44f),
                sizeDelta: new Vector2(780f, 84f),
                sprite: rustyBoxSecondarySprite ?? metalBoxSprite,
                backingSprite: solidBackingBoxSprite,
                color: rustyBoxSecondarySprite != null
                    ? new Color(0.56f, 0.50f, 0.46f, 0.98f)
                    : new Color(0.12f, 0.10f, 0.10f, 0.90f),
                backingColor: new Color(0.08f, 0.08f, 0.09f, 0.92f),
                skinTrackedFrames);

            CreateAnchoredImage(
                "BossHazardStripe",
                bossPanel.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-16f, 8f),
                sprite: hazardStripesSprite,
                color: new Color(0.90f, 0.24f, 0.18f, 0.92f),
                useSliced: false);

            Text bossDisplayNameLabel = CreateLabel(
                "BossDisplayNameLabel",
                bossPanel.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, -12f),
                sizeDelta: new Vector2(-32f, 28f),
                initialText: "白河断桥重型巡逻机   180 / 180",
                font: fallbackFont,
                fontSize: 20,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleLeft,
                color: new Color(1.0f, 0.86f, 0.56f, 1f));

            GameObject bossBarTrack = CreateAnchoredPanel(
                "BossHealthBarTrack",
                bossPanel.transform,
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(1f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPosition: new Vector2(0f, 14f),
                sizeDelta: new Vector2(-36f, 26f),
                sprite: rustyBarSprite,
                backingSprite: solidBackingBoxSprite,
                color: new Color(0.45f, 0.36f, 0.34f, 0.96f),
                backingColor: new Color(0.10f, 0.07f, 0.07f, 0.96f),
                skinTrackedFrames);

            Image bossHealthFillImage = CreateStretchImage(
                "BossHealthFill",
                bossBarTrack.transform,
                sprite: barFillSprite,
                color: new Color(0.86f, 0.16f, 0.14f, 0.98f),
                raycastTarget: false);
            bossHealthFillImage.rectTransform.offsetMin = new Vector2(4f, 4f);
            bossHealthFillImage.rectTransform.offsetMax = new Vector2(-4f, -4f);
            bossHealthFillImage.type = Image.Type.Filled;
            bossHealthFillImage.fillMethod = Image.FillMethod.Horizontal;
            bossHealthFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossHealthFillImage.fillAmount = 1f;

            // 8. 底部中上：搜刮交互提示条。
            GameObject scavengePromptPanel = CreateAnchoredPanel(
                "ApocalypseScavengePromptPanel",
                canvasObject.transform,
                anchorMin: new Vector2(0.5f, 0f),
                anchorMax: new Vector2(0.5f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPosition: new Vector2(0f, 152f),
                sizeDelta: new Vector2(540f, 52f),
                sprite: metalBoxSprite ?? rustyBoxPrimarySprite,
                backingSprite: solidBackingBoxSprite,
                color: new Color(0.54f, 0.50f, 0.44f, 0.96f),
                backingColor: new Color(0.09f, 0.09f, 0.08f, 0.92f),
                skinTrackedFrames);

            Text scavengePromptLabel = CreateLabel(
                "ScavengePromptLabel",
                scavengePromptPanel.transform,
                anchorMin: Vector2.zero,
                anchorMax: Vector2.one,
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-24f, -8f),
                initialText: "[E] 搜刮废土物资箱",
                font: fallbackFont,
                fontSize: 20,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleCenter,
                color: new Color(1.0f, 0.88f, 0.44f, 1f));

            // 9. 屏幕中央：双模式死亡决策弹窗。
            GameObject deathModalScrim = CreateStretchImage(
                "ApocalypseDeathDecisionModal",
                canvasObject.transform,
                sprite: null,
                color: new Color(0.04f, 0.04f, 0.05f, 0.72f),
                raycastTarget: true).gameObject;

            GameObject deathModalCard = CreateAnchoredPanel(
                "DeathDecisionModalCard",
                deathModalScrim.transform,
                anchorMin: new Vector2(0.5f, 0.5f),
                anchorMax: new Vector2(0.5f, 0.5f),
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(720f, 390f),
                sprite: rustyBoxSecondarySprite ?? rustyBoxPrimarySprite,
                backingSprite: solidBackingBoxSprite,
                color: rustyBoxSecondarySprite != null
                    ? new Color(0.58f, 0.52f, 0.46f, 0.98f)
                    : new Color(0.12f, 0.11f, 0.11f, 0.95f),
                backingColor: new Color(0.08f, 0.08f, 0.09f, 0.95f),
                skinTrackedFrames);

            CreateAnchoredImage(
                "ModalHazardHeader",
                deathModalCard.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-20f, 14f),
                sprite: hazardStripesSprite,
                color: new Color(0.92f, 0.30f, 0.20f, 0.94f),
                useSliced: false);

            Text deathDecisionTitleLabel = CreateLabel(
                "DeathDecisionTitleLabel",
                deathModalCard.transform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, -26f),
                sizeDelta: new Vector2(-48f, 44f),
                initialText: "你在废土野外陷入昏迷",
                font: fallbackFont,
                fontSize: 28,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleCenter,
                color: new Color(1.0f, 0.85f, 0.44f, 1f));

            Button primaryOptionButton = CreateDeathOptionButton(
                "PrimaryDeathOptionButton",
                deathModalCard.transform,
                anchoredPosition: new Vector2(0f, -94f),
                buttonSprite: buttonBoltsSprite ?? metalBoxSprite,
                backingSprite: solidBackingBoxSprite,
                fallbackFont,
                out Text primaryOptionButtonLabel,
                out Text primaryOptionDescriptionLabel,
                skinTrackedFrames);

            Button secondaryOptionButton = CreateDeathOptionButton(
                "SecondaryDeathOptionButton",
                deathModalCard.transform,
                anchoredPosition: new Vector2(0f, -234f),
                buttonSprite: buttonBoltsSprite ?? metalBoxSprite,
                backingSprite: solidBackingBoxSprite,
                fallbackFont,
                out Text secondaryOptionButtonLabel,
                out Text secondaryOptionDescriptionLabel,
                skinTrackedFrames);

            // 10. 序列化绑定到 ApocalypseHudViewOrchestrator。
            SerializedObject serializedHud = new SerializedObject(hudOrchestrator);
            SetReference(serializedHud, "playerControl", playerControl);
            SetReference(serializedHud, "playerCombatResilience", playerCombatResilience);
            SetReference(serializedHud, "playerEconomyAndMechState", playerEconomyAndMechState);
            SetReference(serializedHud, "deathDecisionOrchestrator", deathDecisionOrchestrator);
            SetReference(serializedHud, "worldStreamingOrchestrator", worldStreamingOrchestrator);

            SetReference(serializedHud, "healthValueLabel", healthValueLabel);
            SetReference(serializedHud, "energyValueLabel", energyValueLabel);
            SetReference(serializedHud, "hitVignetteOverlayImage", hitVignetteImage);

            SetReference(serializedHud, "alloyBalanceLabel", alloyBalanceLabel);
            SetReference(serializedHud, "mechStatusLabel", mechStatusLabel);
            SetReference(serializedHud, "alloyStatusAccentImage", alloyAccentStripe);

            SetReference(serializedHud, "regionBannerCanvasGroup", regionBannerCanvasGroup);
            SetReference(serializedHud, "regionBannerTitleLabel", regionBannerTitleLabel);

            SetReference(serializedHud, "bossHealthPanelRoot", bossPanel);
            SetReference(serializedHud, "bossDisplayNameLabel", bossDisplayNameLabel);
            SetReference(serializedHud, "bossHealthFillImage", bossHealthFillImage);

            SetReference(serializedHud, "scavengePromptPanelRoot", scavengePromptPanel);
            SetReference(serializedHud, "scavengePromptLabel", scavengePromptLabel);

            SetReference(serializedHud, "deathDecisionModalRoot", deathModalScrim);
            SetReference(serializedHud, "deathDecisionTitleLabel", deathDecisionTitleLabel);
            SetReference(serializedHud, "primaryDeathOptionButton", primaryOptionButton);
            SetReference(serializedHud, "primaryDeathOptionButtonLabel", primaryOptionButtonLabel);
            SetReference(serializedHud, "primaryDeathOptionDescriptionLabel", primaryOptionDescriptionLabel);
            SetReference(serializedHud, "secondaryDeathOptionButton", secondaryOptionButton);
            SetReference(serializedHud, "secondaryDeathOptionButtonLabel", secondaryOptionButtonLabel);
            SetReference(serializedHud, "secondaryDeathOptionDescriptionLabel", secondaryOptionDescriptionLabel);

            SerializedProperty trackedFramesProperty = serializedHud.FindProperty("skinTrackedFrameImages");
            if (trackedFramesProperty != null)
            {
                trackedFramesProperty.arraySize = skinTrackedFrames.Count;
                for (int index = 0; index < skinTrackedFrames.Count; index++)
                {
                    trackedFramesProperty.GetArrayElementAtIndex(index).objectReferenceValue = skinTrackedFrames[index];
                }
            }

            serializedHud.ApplyModifiedPropertiesWithoutUndo();

            if (playerControl != null)
            {
                EditorUtility.SetDirty(playerControl);
            }

            WorldStreamingLogger.LogInfo(
                ModuleName,
                rustyBoxPrimarySprite != null
                    ? "已装配 Synty InterfaceApocalypseHUD UGUI 换肤界面（含血条/精力条、高熵合金卡、区域横幅、Boss 血条与死亡弹窗）。"
                    : "本地无商业 Apocalypse HUD 贴图，已装配工业废土配色安全回退 UGUI 界面。");

            return hudOrchestrator;
        }

        private static void EnsureEventSystemPresent()
        {
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
            eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
        }

        private static Slider CreateApocalypseResourceSlider(
            string sliderName,
            Transform parentTransform,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Sprite frameSprite,
            Sprite fillSprite,
            Color trackColor,
            Color fillColor,
            Font font,
            out Text numericLabel,
            List<Image> skinTrackedFrames)
        {
            GameObject sliderObject = new GameObject(sliderName, typeof(RectTransform));
            sliderObject.transform.SetParent(parentTransform, false);

            RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 1f);
            sliderRect.anchorMax = new Vector2(0f, 1f);
            sliderRect.pivot = new Vector2(0f, 1f);
            sliderRect.anchoredPosition = anchoredPosition;
            sliderRect.sizeDelta = sizeDelta;

            Image backgroundImage = sliderObject.AddComponent<Image>();
            backgroundImage.sprite = frameSprite;
            backgroundImage.type = frameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            backgroundImage.color = trackColor;
            backgroundImage.raycastTarget = false;
            skinTrackedFrames.Add(backgroundImage);

            GameObject fillAreaObject = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObject.transform.SetParent(sliderObject.transform, false);
            RectTransform fillAreaRect = fillAreaObject.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(5f, 5f);
            fillAreaRect.offsetMax = new Vector2(-5f, -5f);

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform));
            fillObject.transform.SetParent(fillAreaObject.transform, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fillImage = fillObject.AddComponent<Image>();
            fillImage.sprite = fillSprite;
            fillImage.type = Image.Type.Simple;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.fillRect = fillRect;
            slider.targetGraphic = fillImage;

            numericLabel = CreateLabel(
                sliderName + "Label",
                sliderObject.transform,
                anchorMin: Vector2.zero,
                anchorMax: Vector2.one,
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-16f, 0f),
                initialText: "100 / 100",
                font: font,
                fontSize: 17,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleLeft,
                color: new Color(0.98f, 0.96f, 0.90f, 1f));

            return slider;
        }

        private static Image CreateWeaponSlot(
            string imageName,
            string slotCaption,
            Transform parentTransform,
            Vector2 anchoredPosition,
            Sprite frameSprite,
            Sprite backingSprite,
            Sprite weaponSprite,
            Font font,
            List<Image> skinTrackedFrames)
        {
            GameObject slotContainer = CreateAnchoredPanel(
                imageName + "WeaponSlot",
                parentTransform,
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(0f, 0f),
                pivot: new Vector2(0f, 0f),
                anchoredPosition: anchoredPosition,
                sizeDelta: new Vector2(110f, 86f),
                sprite: frameSprite,
                backingSprite: backingSprite,
                color: frameSprite != null
                    ? new Color(0.55f, 0.52f, 0.48f, 0.96f)
                    : new Color(0.18f, 0.19f, 0.21f, 0.92f),
                backingColor: new Color(0.11f, 0.12f, 0.13f, 0.92f),
                skinTrackedFrames);

            Image weaponIconImage = CreateAnchoredImage(
                imageName,
                slotContainer.transform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, -8f),
                sizeDelta: new Vector2(52f, 52f),
                sprite: weaponSprite,
                color: Color.white,
                useSliced: false);
            weaponIconImage.preserveAspect = true;

            CreateLabel(
                imageName + "Caption",
                slotContainer.transform,
                anchorMin: new Vector2(0f, 0f),
                anchorMax: new Vector2(1f, 0f),
                pivot: new Vector2(0.5f, 0f),
                anchoredPosition: new Vector2(0f, 4f),
                sizeDelta: new Vector2(-8f, 22f),
                initialText: slotCaption,
                font: font,
                fontSize: 13,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleCenter,
                color: new Color(0.90f, 0.86f, 0.78f, 1f));

            return weaponIconImage;
        }

        private static Button CreateDeathOptionButton(
            string buttonName,
            Transform parentTransform,
            Vector2 anchoredPosition,
            Sprite buttonSprite,
            Sprite backingSprite,
            Font font,
            out Text buttonTitleLabel,
            out Text descriptionLabel,
            List<Image> skinTrackedFrames)
        {
            GameObject buttonObject = new GameObject(buttonName, typeof(RectTransform));
            buttonObject.transform.SetParent(parentTransform, false);

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 1f);
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = anchoredPosition;
            buttonRect.sizeDelta = new Vector2(620f, 64f);

            // 底层深钢实心按钮板，避免镂空铆钉边框透底影响文字对比度。
            Image buttonBackingImage = buttonObject.AddComponent<Image>();
            buttonBackingImage.sprite = backingSprite;
            buttonBackingImage.type = backingSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            buttonBackingImage.color = new Color(0.17f, 0.15f, 0.14f, 0.96f);

            if (buttonSprite != null)
            {
                Image borderOverlayImage = CreateStretchImage(
                    buttonName + "Frame",
                    buttonObject.transform,
                    sprite: buttonSprite,
                    color: new Color(0.62f, 0.56f, 0.48f, 0.98f),
                    raycastTarget: false);
                borderOverlayImage.type = Image.Type.Sliced;
                skinTrackedFrames.Add(borderOverlayImage);
            }

            Button button = buttonObject.AddComponent<Button>();
            ColorBlock colorBlock = button.colors;
            colorBlock.normalColor = Color.white;
            colorBlock.highlightedColor = new Color(1.20f, 1.08f, 0.88f, 1f);
            colorBlock.pressedColor = new Color(0.82f, 0.72f, 0.56f, 1f);
            colorBlock.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.65f);
            button.colors = colorBlock;

            buttonTitleLabel = CreateLabel(
                buttonName + "Title",
                buttonObject.transform,
                anchorMin: Vector2.zero,
                anchorMax: Vector2.one,
                pivot: new Vector2(0.5f, 0.5f),
                anchoredPosition: Vector2.zero,
                sizeDelta: new Vector2(-24f, -8f),
                initialText: "[1] 选项",
                font: font,
                fontSize: 22,
                fontStyle: FontStyle.Bold,
                alignment: TextAnchor.MiddleCenter,
                color: new Color(0.98f, 0.94f, 0.84f, 1f));

            descriptionLabel = CreateLabel(
                buttonName + "Description",
                parentTransform,
                anchorMin: new Vector2(0.5f, 1f),
                anchorMax: new Vector2(0.5f, 1f),
                pivot: new Vector2(0.5f, 1f),
                anchoredPosition: new Vector2(0f, anchoredPosition.y - 70f),
                sizeDelta: new Vector2(620f, 44f),
                initialText: string.Empty,
                font: font,
                fontSize: 16,
                fontStyle: FontStyle.Normal,
                alignment: TextAnchor.UpperCenter,
                color: new Color(0.88f, 0.86f, 0.80f, 1f));

            return button;
        }

        private static GameObject CreateAnchoredPanel(
            string panelName,
            Transform parentTransform,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Sprite sprite,
            Sprite backingSprite,
            Color color,
            Color backingColor,
            List<Image> skinTrackedFrames)
        {
            GameObject panelObject = new GameObject(panelName, typeof(RectTransform));
            panelObject.transform.SetParent(parentTransform, false);

            RectTransform rectTransform = panelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = sizeDelta;

            // Synty 废土边框贴图大多为中空镂空金属框，先铺一层实心深钢底板再叠加金属框，确保可读性。
            Image backingImage = panelObject.AddComponent<Image>();
            backingImage.sprite = backingSprite;
            backingImage.type = backingSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            backingImage.color = backingColor;
            backingImage.raycastTarget = false;

            if (sprite != null)
            {
                Image frameImage = CreateStretchImage(
                    panelName + "MetalBorder",
                    panelObject.transform,
                    sprite: sprite,
                    color: color,
                    raycastTarget: false);
                frameImage.type = Image.Type.Sliced;
                skinTrackedFrames.Add(frameImage);
            }
            else
            {
                skinTrackedFrames.Add(backingImage);
            }

            return panelObject;
        }

        private static Image CreateAnchoredImage(
            string objectName,
            Transform parentTransform,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Sprite sprite,
            Color color,
            bool useSliced)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform));
            imageObject.transform.SetParent(parentTransform, false);

            RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = sizeDelta;

            Image image = imageObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = useSliced && sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void CreateIconBadge(
            string badgeName,
            Transform parentTransform,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Sprite iconSprite,
            Color iconColor)
        {
            Image badgeImage = CreateAnchoredImage(
                badgeName,
                parentTransform,
                anchorMin: new Vector2(0f, 1f),
                anchorMax: new Vector2(0f, 1f),
                pivot: new Vector2(0f, 1f),
                anchoredPosition: anchoredPosition,
                sizeDelta: sizeDelta,
                sprite: iconSprite,
                color: iconSprite != null ? iconColor : new Color(iconColor.r, iconColor.g, iconColor.b, 0.72f),
                useSliced: false);
            badgeImage.preserveAspect = true;
        }

        private static Image CreateStretchImage(
            string objectName,
            Transform parentTransform,
            Sprite sprite,
            Color color,
            bool raycastTarget)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform));
            imageObject.transform.SetParent(parentTransform, false);

            RectTransform rectTransform = imageObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            Image image = imageObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Text CreateLabel(
            string labelName,
            Transform parentTransform,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            string initialText,
            Font font,
            int fontSize,
            FontStyle fontStyle,
            TextAnchor alignment,
            Color color)
        {
            GameObject labelObject = new GameObject(labelName, typeof(RectTransform));
            labelObject.transform.SetParent(parentTransform, false);

            RectTransform rectTransform = labelObject.GetComponent<RectTransform>();
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = sizeDelta;

            Text textComponent = labelObject.AddComponent<Text>();
            textComponent.text = initialText;
            textComponent.font = font;
            textComponent.fontSize = fontSize;
            textComponent.fontStyle = fontStyle;
            textComponent.alignment = alignment;
            textComponent.color = color;
            textComponent.horizontalOverflow = HorizontalWrapMode.Wrap;
            textComponent.verticalOverflow = VerticalWrapMode.Overflow;
            textComponent.raycastTarget = false;

            Shadow shadow = labelObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            return textComponent;
        }

        private static Sprite LoadSpriteIfPresent(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Font LoadDefaultUiFont()
        {
            Font legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legacyFont != null)
            {
                return legacyFont;
            }

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void SetReference(SerializedObject serializedObject, string propertyName, Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }
    }
}
