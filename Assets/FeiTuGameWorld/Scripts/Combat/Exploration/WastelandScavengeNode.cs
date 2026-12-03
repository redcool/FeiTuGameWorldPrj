using System;
using BoxSouls;
using FeiTuGameWorld.Combat.Player;
using FeiTuGameWorld.Combat.Ui;
using FTGameWorld.Diagnostics;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeiTuGameWorld.Combat.Exploration
{
    /// <summary>
    /// 废土可搜刮物资节点（对应《废土中的正义》五金店、废车阵、前哨拾取高熵合金与工业零件）。
    /// 从 ScavengeLootTable.bytes 读取奖励数值，玩家靠近按 E 搜刮后发放高熵合金并防止重复刷取。
    /// </summary>
    public sealed class WastelandScavengeNode : MonoBehaviour
    {
        private const string ModuleName = nameof(WastelandScavengeNode);

        private static ScavengeLootTableRepository sharedRepository;
        private static TextAsset cachedBinaryTableAsset;

        [Header("二进制物资表绑定")]
        [SerializeField]
        private TextAsset scavengeBinaryTableAsset;

        [SerializeField]
        private int lootTableId = 3001;

        [Header("交互与视觉提示")]
        [Min(1f)]
        [SerializeField]
        private float interactionRadiusMeters = 3.5f;

        [SerializeField]
        private GameObject availableBeaconVisual;

        private PlayerControl cachedPlayerControl;
        private PlayerEconomyAndMechState cachedPlayerEconomy;
        private bool isPlayerInRange;

        public int LootTableId => lootTableId;
        public string LootDisplayName { get; private set; } = "废土物资箱";
        public int HighEntropyAlloyReward { get; private set; } = 25;
        public string FlavorNote { get; private set; } = string.Empty;
        public bool IsLooted { get; private set; }

        public static WastelandScavengeNode ActivePromptNode { get; private set; }
        public static event Action<WastelandScavengeNode, int> AnyNodeScavenged;

        public event Action<WastelandScavengeNode, int> NodeScavenged;

        private void Awake()
        {
            LoadLootMetadataFromBinaryTable();
        }

        private void OnDisable()
        {
            if (ActivePromptNode == this)
            {
                ActivePromptNode = null;
            }
        }

        private void Update()
        {
            if (IsLooted)
            {
                isPlayerInRange = false;
                if (ActivePromptNode == this)
                {
                    ActivePromptNode = null;
                }

                return;
            }

            if (cachedPlayerControl == null)
            {
                ResolvePlayerReferences();
                if (cachedPlayerControl == null)
                {
                    return;
                }
            }

            float horizontalDistance = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(cachedPlayerControl.transform.position.x, 0f, cachedPlayerControl.transform.position.z));

            isPlayerInRange = horizontalDistance <= interactionRadiusMeters;
            if (isPlayerInRange)
            {
                ActivePromptNode = this;
            }
            else if (ActivePromptNode == this)
            {
                ActivePromptNode = null;
            }

            if (isPlayerInRange && WasInteractKeyPressed())
            {
                TryScavenge();
            }
        }

        private void OnGUI()
        {
            if (ApocalypseHudViewOrchestrator.HasActiveInstance || IsLooted || !isPlayerInRange)
            {
                return;
            }

            Rect promptRect = new Rect((Screen.width * 0.5f) - 185f, Screen.height - 144f, 370f, 38f);
            GUI.Box(promptRect, $"[E] 搜刮 {LootDisplayName}（+{HighEntropyAlloyReward} 高熵合金）");
        }

        public bool TryScavenge()
        {
            if (IsLooted)
            {
                return false;
            }

            ResolvePlayerReferences();
            IsLooted = true;
            isPlayerInRange = false;
            if (ActivePromptNode == this)
            {
                ActivePromptNode = null;
            }

            if (availableBeaconVisual != null)
            {
                availableBeaconVisual.SetActive(false);
            }

            cachedPlayerEconomy?.AddHighEntropyAlloy(HighEntropyAlloyReward);
            WorldStreamingLogger.LogInfo(
                ModuleName,
                $"已搜刮「{LootDisplayName}」，获得高熵合金 +{HighEntropyAlloyReward}（{FlavorNote}）。");

            NodeScavenged?.Invoke(this, HighEntropyAlloyReward);
            AnyNodeScavenged?.Invoke(this, HighEntropyAlloyReward);
            return true;
        }

        private void LoadLootMetadataFromBinaryTable()
        {
            if (scavengeBinaryTableAsset == null || lootTableId <= 0)
            {
                return;
            }

            try
            {
                if (sharedRepository == null || cachedBinaryTableAsset != scavengeBinaryTableAsset)
                {
                    sharedRepository = new ScavengeLootTableRepository();
                    sharedRepository.LoadFromTextAsset(scavengeBinaryTableAsset);
                    cachedBinaryTableAsset = scavengeBinaryTableAsset;
                }

                if (sharedRepository.TryGetLootRow(lootTableId, out ScavengeLootTableRow row))
                {
                    LootDisplayName = row.LootDisplayName;
                    HighEntropyAlloyReward = row.HighEntropyAlloyReward;
                    FlavorNote = row.FlavorNote;
                }
            }
            catch (Exception exception)
            {
                WorldStreamingLogger.LogWarning(
                    ModuleName,
                    $"读取 ScavengeLootTable 二进制表失败，沿用默认物资奖励：{exception.Message}");
            }
        }

        private void ResolvePlayerReferences()
        {
            if (cachedPlayerControl == null)
            {
                cachedPlayerControl = FindObjectOfType<PlayerControl>();
            }

            if (cachedPlayerEconomy == null && cachedPlayerControl != null)
            {
                cachedPlayerEconomy = cachedPlayerControl.GetComponent<PlayerEconomyAndMechState>();
            }
        }

        private static bool WasInteractKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }
    }
}
