namespace FeiTuGameWorld.Combat.Death
{
    /// <summary>
    /// 死亡发生时所处的战斗场景类型。
    /// </summary>
    public enum DeathEncounterMode
    {
        FieldExploration = 0,
        BossChallenge = 1
    }

    /// <summary>
    /// 玩家死亡后可选的处理方案（适中难度设计：拒绝强制受苦循环）。
    /// </summary>
    public enum DeathResolutionOption
    {
        RetryBossChallenge = 1,
        RetreatAndLayLow = 2,
        ReviveOnSpotWithAlloy = 3,
        ReturnToBaseRescue = 4
    }

    /// <summary>
    /// 单个死亡选项的可用性评估结果，供编排器与 UI 直接展示，无需在 UI 中散落规则判断。
    /// </summary>
    public readonly struct DeathOptionAvailability
    {
        public DeathResolutionOption Option { get; }
        public string DisplayTitle { get; }
        public string Description { get; }
        public bool IsAvailable { get; }
        public string UnavailableReason { get; }

        public DeathOptionAvailability(
            DeathResolutionOption option,
            string displayTitle,
            string description,
            bool isAvailable,
            string unavailableReason = "")
        {
            Option = option;
            DisplayTitle = displayTitle;
            Description = description;
            IsAvailable = isAvailable;
            UnavailableReason = unavailableReason ?? string.Empty;
        }
    }

    /// <summary>
    /// 死亡决策评估输入快照（纯值类型，便于 EditMode 单元测试全分支覆盖）。
    /// </summary>
    public readonly struct DeathDecisionContext
    {
        public DeathEncounterMode EncounterMode { get; }
        public bool IsPilotingMech { get; }
        public int HighEntropyAlloyBalance { get; }
        public int FieldMechReviveAlloyCost { get; }

        public DeathDecisionContext(
            DeathEncounterMode encounterMode,
            bool isPilotingMech,
            int highEntropyAlloyBalance,
            int fieldMechReviveAlloyCost)
        {
            EncounterMode = encounterMode;
            IsPilotingMech = isPilotingMech;
            HighEntropyAlloyBalance = highEntropyAlloyBalance;
            FieldMechReviveAlloyCost = fieldMechReviveAlloyCost;
        }
    }

    /// <summary>
    /// 适中难度双模式死亡规则纯逻辑计算器。
    /// 方式1（Boss 战）：重来 / 蛰伏（退出 Boss 战继续养成）。
    /// 方式2（野外）：驾驶机甲时消耗高熵合金原地复活 / 昏迷被运回基地复活。
    /// </summary>
    public static class DeathDecisionPolicy
    {
        public static DeathOptionAvailability[] EvaluateAvailableOptions(DeathDecisionContext context)
        {
            if (context.EncounterMode == DeathEncounterMode.BossChallenge)
            {
                return new[]
                {
                    new DeathOptionAvailability(
                        DeathResolutionOption.RetryBossChallenge,
                        "重来",
                        "立即重开本场 Boss 战，免去重复跑图。",
                        isAvailable: true),
                    new DeathOptionAvailability(
                        DeathResolutionOption.RetreatAndLayLow,
                        "蛰伏",
                        "退出 Boss 战回到安全掩体，继续养成科技或收集装备后再战。",
                        isAvailable: true)
                };
            }

            bool canReviveOnSpot = context.IsPilotingMech &&
                                   context.HighEntropyAlloyBalance >= context.FieldMechReviveAlloyCost;

            string unavailableReason = string.Empty;
            if (!context.IsPilotingMech)
            {
                unavailableReason = "需处于机甲驾驶状态才可启动原地应急复活";
            }
            else if (context.HighEntropyAlloyBalance < context.FieldMechReviveAlloyCost)
            {
                unavailableReason = $"高熵合金不足（需 {context.FieldMechReviveAlloyCost}，当前 {context.HighEntropyAlloyBalance}）";
            }

            return new[]
            {
                new DeathOptionAvailability(
                    DeathResolutionOption.ReviveOnSpotWithAlloy,
                    $"消耗 {context.FieldMechReviveAlloyCost} 高熵合金原地复活",
                    "启动机甲应急修复回路，在当前位置满状态重返战斗。",
                    isAvailable: canReviveOnSpot,
                    unavailableReason: unavailableReason),
                new DeathOptionAvailability(
                    DeathResolutionOption.ReturnToBaseRescue,
                    "回基地复活",
                    "野外昏迷后由过路幸存者运回安全掩体休整（不消耗高熵合金）。",
                    isAvailable: true)
            };
        }

        public static bool IsOptionSelectable(DeathDecisionContext context, DeathResolutionOption requestedOption)
        {
            DeathOptionAvailability[] options = EvaluateAvailableOptions(context);
            for (int index = 0; index < options.Length; index++)
            {
                if (options[index].Option == requestedOption)
                {
                    return options[index].IsAvailable;
                }
            }

            return false;
        }
    }
}
