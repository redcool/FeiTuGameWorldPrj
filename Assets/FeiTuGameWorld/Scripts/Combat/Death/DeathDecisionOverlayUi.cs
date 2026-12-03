using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Ui;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeiTuGameWorld.Combat.Death
{
    /// <summary>
    /// 双模式适中难度死亡决策面板与右上角高熵合金/机甲状态提示（轻量 IMGUI 原型，后续可无缝替换为 Synty Apocalypse HUD）。
    /// 支持鼠标点击或数字键 1 / 2 快速选择。
    /// </summary>
    public sealed class DeathDecisionOverlayUi : MonoBehaviour
    {
        [SerializeField]
        private DeathDecisionOrchestrator deathDecisionOrchestrator;

        [SerializeField]
        private PlayerEconomyAndMechState playerEconomyAndMechState;

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;

        private void Awake()
        {
            if (deathDecisionOrchestrator == null)
            {
                deathDecisionOrchestrator = GetComponent<DeathDecisionOrchestrator>();
            }

            if (playerEconomyAndMechState == null)
            {
                playerEconomyAndMechState = FindObjectOfType<PlayerEconomyAndMechState>();
            }
        }

        private void Update()
        {
            if (deathDecisionOrchestrator == null || !deathDecisionOrchestrator.IsAwaitingPlayerDecision)
            {
                return;
            }

            DeathOptionAvailability[] options = deathDecisionOrchestrator.CurrentOptions;
            if (options.Length >= 1 && WasDigitKeyPressed(1) && options[0].IsAvailable)
            {
                deathDecisionOrchestrator.TrySelectOption(options[0].Option);
            }
            else if (options.Length >= 2 && WasDigitKeyPressed(2) && options[1].IsAvailable)
            {
                deathDecisionOrchestrator.TrySelectOption(options[1].Option);
            }
        }

        private void OnGUI()
        {
            // 当 Apocalypse UGUI 视图编排器已接管屏幕渲染时，仅保留本组件的数字键 1/2 快捷选择逻辑，避免双重绘制。
            if (ApocalypseHudViewOrchestrator.HasActiveInstance)
            {
                return;
            }

            EnsureStyles();
            DrawTopRightResourceStatus();

            if (deathDecisionOrchestrator == null || !deathDecisionOrchestrator.IsAwaitingPlayerDecision)
            {
                return;
            }

            DrawCenterDeathDecisionModal();
        }

        private void DrawTopRightResourceStatus()
        {
            if (playerEconomyAndMechState == null)
            {
                return;
            }

            string mechLabel = playerEconomyAndMechState.IsPilotingMech ? "驾驶中（可野外高熵合金复活）" : "徒步（按 M 切换机甲）";
            Rect statusRect = new Rect(Screen.width - 332f, 12f, 320f, 62f);
            GUILayout.BeginArea(statusRect, GUI.skin.box);
            GUILayout.Label($"<b>高熵合金：</b>{playerEconomyAndMechState.HighEntropyAlloyBalance}", bodyStyle);
            GUILayout.Label($"<b>机甲状态：</b>{mechLabel}", bodyStyle);
            GUILayout.EndArea();
        }

        private void DrawCenterDeathDecisionModal()
        {
            const float panelWidth = 520f;
            const float panelHeight = 270f;
            Rect modalRect = new Rect(
                (Screen.width - panelWidth) * 0.5f,
                (Screen.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);

            DeathDecisionContext context = deathDecisionOrchestrator.CurrentContext;
            DeathOptionAvailability[] options = deathDecisionOrchestrator.CurrentOptions;

            GUILayout.BeginArea(modalRect, GUI.skin.box);
            GUILayout.Space(8f);

            string headingText = context.EncounterMode == DeathEncounterMode.BossChallenge
                ? $"Boss 挑战受挫：{deathDecisionOrchestrator.ActiveBossDisplayName}"
                : "你在废土野外陷入昏迷";
            GUILayout.Label(headingText, titleStyle);
            GUILayout.Space(10f);

            for (int index = 0; index < options.Length; index++)
            {
                DeathOptionAvailability option = options[index];
                bool previousEnabled = GUI.enabled;
                GUI.enabled = option.IsAvailable;

                string buttonLabel = $"[{index + 1}] {option.DisplayTitle}";
                if (GUILayout.Button(buttonLabel, GUILayout.Height(40f)))
                {
                    deathDecisionOrchestrator.TrySelectOption(option.Option);
                }

                GUI.enabled = previousEnabled;

                string helperLine = option.IsAvailable
                    ? option.Description
                    : $"<color=#FF7066>不可用：{option.UnavailableReason}</color>";
                GUILayout.Label(helperLine, bodyStyle);
                GUILayout.Space(8f);
            }

            GUILayout.EndArea();
        }

        private static bool WasDigitKeyPressed(int digit)
        {
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
            if (Keyboard.current == null)
            {
                return false;
            }

            return digit == 1
                ? Keyboard.current.digit1Key.wasPressedThisFrame
                : Keyboard.current.digit2Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(digit == 1 ? KeyCode.Alpha1 : KeyCode.Alpha2);
#else
            return false;
#endif
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
            {
                return;
            }

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            titleStyle.normal.textColor = new Color(1.0f, 0.86f, 0.45f, 1f);

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                richText = true,
                wordWrap = true
            };
            bodyStyle.normal.textColor = Color.white;
        }
    }
}
