using System;
using FTGameWorld.Diagnostics;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeiTuGameWorld.Combat.Player
{
    /// <summary>
    /// 玩家经济（高熵合金）与机甲驾驶状态组件。
    /// 对应《废土中的正义》设定：高熵合金为废土硬通货，且野外消耗高熵合金原地复活要求当前正驾驶机甲。
    /// </summary>
    public sealed class PlayerEconomyAndMechState : MonoBehaviour
    {
        private const string ModuleName = nameof(PlayerEconomyAndMechState);

        [Header("高熵合金货币")]
        [Min(0)]
        [SerializeField]
        private int highEntropyAlloyBalance = 100;

        [Header("机甲驾驶状态")]
        [SerializeField]
        private bool isPilotingMech = false;

        [Tooltip("原型测试期允许按 M 键切换机甲驾驶状态，便于试玩验证野外高熵合金复活条件。")]
        [SerializeField]
        private bool allowPrototypeMechToggleHotkey = true;

        public int HighEntropyAlloyBalance => highEntropyAlloyBalance;
        public bool IsPilotingMech => isPilotingMech;

        public event Action<int> AlloyBalanceChanged;
        public event Action<bool> MechPilotStateChanged;

        private void Update()
        {
            if (allowPrototypeMechToggleHotkey && WasMechToggleKeyPressed())
            {
                SetPilotingMech(!isPilotingMech);
            }
        }

        public void AddHighEntropyAlloy(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            highEntropyAlloyBalance += amount;
            AlloyBalanceChanged?.Invoke(highEntropyAlloyBalance);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"获得高熵合金 +{amount}，当前余额={highEntropyAlloyBalance}");
        }

        public bool TrySpendHighEntropyAlloy(int amount)
        {
            if (amount < 0)
            {
                return false;
            }

            if (highEntropyAlloyBalance < amount)
            {
                return false;
            }

            highEntropyAlloyBalance -= amount;
            AlloyBalanceChanged?.Invoke(highEntropyAlloyBalance);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"消耗高熵合金 -{amount}，剩余余额={highEntropyAlloyBalance}");
            return true;
        }

        public void SetHighEntropyAlloyBalanceForTesting(int newBalance)
        {
            highEntropyAlloyBalance = Mathf.Max(0, newBalance);
            AlloyBalanceChanged?.Invoke(highEntropyAlloyBalance);
        }

        public void SetPilotingMech(bool pilotingMech)
        {
            if (isPilotingMech == pilotingMech)
            {
                return;
            }

            isPilotingMech = pilotingMech;
            MechPilotStateChanged?.Invoke(isPilotingMech);

            WorldStreamingLogger.LogInfo(
                ModuleName,
                isPilotingMech ? "已切换为机甲驾驶状态（允许野外高熵合金应急复活）。" : "已切换为徒步状态。");
        }

        private static bool WasMechToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.M);
#else
            return false;
#endif
        }
    }
}
