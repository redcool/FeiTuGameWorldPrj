using System;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Shelter;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.Combat.Death
{
    /// <summary>
    /// 适中难度双模式死亡决策集中编排器（Orchestrator）。
    /// 监听玩家死亡事件，依据当前是否处于 Boss 挑战区以及机甲/高熵合金余额生成可选方案，
    /// 执行玩家选定的“重来 / 蛰伏 / 高熵合金原地复活 / 回基地复活”流程。
    /// </summary>
    public sealed class DeathDecisionOrchestrator : MonoBehaviour
    {
        private const string ModuleName = nameof(DeathDecisionOrchestrator);

        [Header("核心依赖组件")]
        [SerializeField]
        private PlayerCombatResilienceController playerCombatResilience;

        [SerializeField]
        private PlayerEconomyAndMechState playerEconomyAndMechState;

        [SerializeField]
        private PlayerRespawnOrchestrator playerRespawnOrchestrator;

        [Header("野外机甲原地复活费用")]
        [Min(0)]
        [SerializeField]
        private int fieldMechReviveAlloyCost = 50;

        private BossEncounterZone activeBossEncounterZone;
        private DeathOptionAvailability[] currentOptions = Array.Empty<DeathOptionAvailability>();
        private CursorLockMode previousCursorLockMode;
        private bool previousCursorVisible;

        public bool IsAwaitingPlayerDecision { get; private set; }
        public DeathDecisionContext CurrentContext { get; private set; }
        public DeathOptionAvailability[] CurrentOptions => currentOptions;
        public string ActiveBossDisplayName =>
            activeBossEncounterZone != null ? activeBossEncounterZone.BossEncounterDisplayName : string.Empty;
        public int FieldMechReviveAlloyCost => fieldMechReviveAlloyCost;

        public event Action<DeathDecisionContext, DeathOptionAvailability[]> DeathDecisionOpened;
        public event Action<DeathResolutionOption> DeathDecisionResolved;

        private void Awake()
        {
            ResolveMissingReferences();
        }

        private void OnEnable()
        {
            ResolveMissingReferences();

            if (playerRespawnOrchestrator != null)
            {
                // 由本决策编排器接管玩家死亡后的选项流程，关闭盲目自动重生。
                playerRespawnOrchestrator.SetAutoRespawnOnDeath(false);
            }

            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (playerCombatResilience != null)
            {
                playerCombatResilience.PlayerDied -= HandlePlayerDied;
            }
        }

        public bool TrySelectOption(DeathResolutionOption selectedOption)
        {
            if (!IsAwaitingPlayerDecision)
            {
                return false;
            }

            if (!DeathDecisionPolicy.IsOptionSelectable(CurrentContext, selectedOption))
            {
                WorldStreamingLogger.LogWarning(
                    ModuleName,
                    $"当前条件不允许选择死亡方案：{selectedOption}");
                return false;
            }

            switch (selectedOption)
            {
                case DeathResolutionOption.RetryBossChallenge:
                    ExecuteBossRetry();
                    break;

                case DeathResolutionOption.RetreatAndLayLow:
                    ExecuteBossRetreat();
                    break;

                case DeathResolutionOption.ReviveOnSpotWithAlloy:
                    if (!ExecuteFieldAlloyRevive())
                    {
                        return false;
                    }
                    break;

                case DeathResolutionOption.ReturnToBaseRescue:
                    ExecuteFieldReturnToBase();
                    break;

                default:
                    return false;
            }

            CloseDecisionPrompt();
            DeathDecisionResolved?.Invoke(selectedOption);
            return true;
        }

        private void HandlePlayerDied()
        {
            activeBossEncounterZone = FindActiveBossEncounterZone();
            DeathEncounterMode encounterMode = activeBossEncounterZone != null
                ? DeathEncounterMode.BossChallenge
                : DeathEncounterMode.FieldExploration;

            bool isPilotingMech = playerEconomyAndMechState != null && playerEconomyAndMechState.IsPilotingMech;
            int alloyBalance = playerEconomyAndMechState != null ? playerEconomyAndMechState.HighEntropyAlloyBalance : 0;

            CurrentContext = new DeathDecisionContext(
                encounterMode: encounterMode,
                isPilotingMech: isPilotingMech,
                highEntropyAlloyBalance: alloyBalance,
                fieldMechReviveAlloyCost: fieldMechReviveAlloyCost);

            currentOptions = DeathDecisionPolicy.EvaluateAvailableOptions(CurrentContext);
            IsAwaitingPlayerDecision = true;

            previousCursorLockMode = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"已弹出死亡决策面板：模式={encounterMode}，机甲={isPilotingMech}，高熵合金={alloyBalance}");

            DeathDecisionOpened?.Invoke(CurrentContext, currentOptions);
        }

        private void ExecuteBossRetry()
        {
            if (activeBossEncounterZone != null)
            {
                LogicalWorldPosition retryEntryPosition = activeBossEncounterZone.CalculateRetryEntryLogicalPosition();
                activeBossEncounterZone.ResetBossForRetry();
                playerRespawnOrchestrator?.RespawnAtLogicalPositionNow(
                    retryEntryPosition,
                    $"{activeBossEncounterZone.BossEncounterDisplayName} 挑战入口");
            }
            else
            {
                playerRespawnOrchestrator?.RespawnAtActiveShelterNow();
            }
        }

        private void ExecuteBossRetreat()
        {
            activeBossEncounterZone?.AbortEncounterForRetreat();
            playerRespawnOrchestrator?.RespawnAtActiveShelterNow();
        }

        private bool ExecuteFieldAlloyRevive()
        {
            if (playerEconomyAndMechState == null ||
                !playerEconomyAndMechState.IsPilotingMech ||
                !playerEconomyAndMechState.TrySpendHighEntropyAlloy(fieldMechReviveAlloyCost))
            {
                return false;
            }

            playerRespawnOrchestrator?.ReviveOnSpotNow();
            return true;
        }

        private void ExecuteFieldReturnToBase()
        {
            playerRespawnOrchestrator?.RespawnAtActiveShelterNow();
        }

        private void CloseDecisionPrompt()
        {
            IsAwaitingPlayerDecision = false;
            activeBossEncounterZone = null;
            currentOptions = Array.Empty<DeathOptionAvailability>();
            Cursor.lockState = previousCursorLockMode;
            Cursor.visible = previousCursorVisible;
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

        private void ResolveMissingReferences()
        {
            if (playerRespawnOrchestrator == null)
            {
                playerRespawnOrchestrator = GetComponent<PlayerRespawnOrchestrator>();
            }

            if (playerCombatResilience == null)
            {
                playerCombatResilience = FindObjectOfType<PlayerCombatResilienceController>();
            }

            if (playerEconomyAndMechState == null)
            {
                playerEconomyAndMechState = FindObjectOfType<PlayerEconomyAndMechState>();
            }
        }
    }
}
