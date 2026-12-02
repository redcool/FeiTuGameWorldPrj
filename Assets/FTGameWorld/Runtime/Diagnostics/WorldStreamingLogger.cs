using UnityEngine;

namespace FTGameWorld.Diagnostics
{
    /// <summary>
    /// 大世界模块统一结构化日志输出器。
    /// 集中管控日志前缀与详细开关，避免业务代码中散落裸 Debug.Log 调用。
    /// </summary>
    public static class WorldStreamingLogger
    {
        private const string LogPrefix = "[FTGameWorld]";

        public static bool IsVerboseEnabled { get; set; } = true;

        public static void LogInfo(string moduleName, string message)
        {
            if (!IsVerboseEnabled)
            {
                return;
            }

            Debug.Log($"{LogPrefix}[{moduleName}] {message}");
        }

        public static void LogWarning(string moduleName, string message)
        {
            Debug.LogWarning($"{LogPrefix}[{moduleName}] {message}");
        }

        public static void LogError(string moduleName, string message)
        {
            Debug.LogError($"{LogPrefix}[{moduleName}] {message}");
        }
    }
}
