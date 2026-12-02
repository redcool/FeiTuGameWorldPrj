using UnityEngine;

namespace FTGameWorld.Data
{
    /// <summary>
    /// 大世界流式加载与原点漂移全局参数配置。
    /// 使用 ScriptableObject 集中配置，便于不同项目或不同画质档位复用与切换。
    /// </summary>
    [CreateAssetMenu(
        fileName = "WorldStreamingSettings",
        menuName = "FTGameWorld/World Streaming Settings")]
    public sealed class WorldStreamingSettings : ScriptableObject
    {
        [Header("网格尺寸")]
        [Tooltip("单个区块的边长（米），默认 100m x 100m。")]
        [Min(10f)]
        [SerializeField]
        private float chunkSizeMeters = 100f;

        [Header("流式加载滞回半径")]
        [Tooltip("加载半径（单位：区块）。1 表示以玩家为中心的 3x3 九宫格。")]
        [Min(0)]
        [SerializeField]
        private int loadRadiusInChunks = 1;

        [Tooltip("卸载半径（单位：区块）。必须大于或等于加载半径，用于防止边界来回抖动触发反复加载。")]
        [Min(1)]
        [SerializeField]
        private int unloadRadiusInChunks = 2;

        [Tooltip("同一时间允许并行异步加载的最大区块数，避免瞬时 IO 峰值引起掉帧。")]
        [Min(1)]
        [SerializeField]
        private int maxConcurrentLoads = 2;

        [Header("原点漂移（Floating Origin）")]
        [Tooltip("是否启用整格原点漂移。强烈建议大世界从第一天即开启。")]
        [SerializeField]
        private bool enableFloatingOrigin = true;

        [Tooltip("触发原点平移的阈值（单位：区块）。1 表示离原点超过 1 块加上滞回缓冲距离时触发平移。")]
        [Min(1)]
        [SerializeField]
        private int floatingOriginThresholdChunks = 1;

        [Tooltip("原点平移滞回缓冲（米）。防止玩家在 100m 边界处反复跨越导致来回平移抖动。")]
        [Min(0f)]
        [SerializeField]
        private float floatingOriginHysteresisMeters = 25f;

        [Header("诊断日志")]
        [SerializeField]
        private bool enableVerboseLogging = true;

        public float ChunkSizeMeters => chunkSizeMeters;
        public int LoadRadiusInChunks => loadRadiusInChunks;
        public int UnloadRadiusInChunks => Mathf.Max(loadRadiusInChunks, unloadRadiusInChunks);
        public int MaxConcurrentLoads => Mathf.Max(1, maxConcurrentLoads);
        public bool EnableFloatingOrigin => enableFloatingOrigin;
        public int FloatingOriginThresholdChunks => Mathf.Max(1, floatingOriginThresholdChunks);
        public float FloatingOriginHysteresisMeters => Mathf.Max(0f, floatingOriginHysteresisMeters);
        public bool EnableVerboseLogging => enableVerboseLogging;

        private void OnValidate()
        {
            if (chunkSizeMeters < 10f)
            {
                chunkSizeMeters = 10f;
            }

            if (loadRadiusInChunks < 0)
            {
                loadRadiusInChunks = 0;
            }

            // 强制卸载半径至少不小于加载半径，避免配置失误导致刚加载就立刻卸载的死循环。
            if (unloadRadiusInChunks < loadRadiusInChunks)
            {
                unloadRadiusInChunks = loadRadiusInChunks + 1;
            }

            if (maxConcurrentLoads < 1)
            {
                maxConcurrentLoads = 1;
            }

            if (floatingOriginThresholdChunks < 1)
            {
                floatingOriginThresholdChunks = 1;
            }
        }
    }
}
