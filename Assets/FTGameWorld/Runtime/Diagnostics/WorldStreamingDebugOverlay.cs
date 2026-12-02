using FTGameWorld.Coordinates;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FT_GAME_WORLD_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FTGameWorld.Diagnostics
{
    /// <summary>
    /// 轻量级屏幕左上角调试覆盖层（仅依赖 IMGUI，零额外 UI 资源依赖）。
    /// 自动兼容 New Input System 与旧版 InputManager，防止仅开启新输入系统时抛出 InvalidOperationException。
    /// </summary>
    public sealed class WorldStreamingDebugOverlay : MonoBehaviour
    {
        [SerializeField]
        private WorldStreamingOrchestrator streamingOrchestrator;

        [SerializeField]
        private bool isVisible = true;

        private GUIStyle panelLabelStyle;

        private void Awake()
        {
            if (streamingOrchestrator == null)
            {
                streamingOrchestrator = FindObjectOfType<WorldStreamingOrchestrator>();
            }
        }

        private void Update()
        {
            if (WasToggleHotkeyPressed())
            {
                isVisible = !isVisible;
            }
        }

        private void OnGUI()
        {
            if (!isVisible || streamingOrchestrator == null)
            {
                return;
            }

            EnsureGuiStyle();

            LogicalWorldPosition logicalPosition = streamingOrchestrator.GetCurrentLogicalPosition();
            FloatingOriginOrchestrator originOrchestrator = streamingOrchestrator.FloatingOriginOrchestrator;
            Vector3 unityPosition = streamingOrchestrator.TrackedTransform != null
                ? streamingOrchestrator.TrackedTransform.position
                : Vector3.zero;

            WorldChunkCoordinate originChunk = originOrchestrator != null
                ? originOrchestrator.OriginChunkCoordinate
                : WorldChunkCoordinate.Zero;

            int shiftCount = originOrchestrator != null ? originOrchestrator.TotalShiftCount : 0;

            GUILayout.BeginArea(new Rect(12f, 12f, 440f, 175f), GUI.skin.box);
            GUILayout.Label("<b>FTGameWorld 大世界流式监控</b>（按 F3 显隐）", panelLabelStyle);
            GUILayout.Label($"当前逻辑区块：{streamingOrchestrator.CurrentTrackedChunkCoordinate}", panelLabelStyle);
            GUILayout.Label($"当前原点区块：{originChunk}（累计漂移次数：{shiftCount}）", panelLabelStyle);
            GUILayout.Label($"双精度逻辑坐标：{logicalPosition}", panelLabelStyle);
            GUILayout.Label($"Unity 物理坐标：({unityPosition.x:F2}, {unityPosition.y:F2}, {unityPosition.z:F2})", panelLabelStyle);
            GUILayout.Label(
                $"区块状态：已加载 {streamingOrchestrator.LoadedChunkCount} | 加载中 {streamingOrchestrator.LoadingChunkCount} | 卸载中 {streamingOrchestrator.UnloadingChunkCount}",
                panelLabelStyle);
            GUILayout.EndArea();
        }

        private static bool WasToggleHotkeyPressed()
        {
#if ENABLE_INPUT_SYSTEM && FT_GAME_WORLD_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F3);
#else
            return false;
#endif
        }

        private void EnsureGuiStyle()
        {
            if (panelLabelStyle != null)
            {
                return;
            }

            panelLabelStyle = new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = 13
            };
            panelLabelStyle.normal.textColor = Color.white;
        }
    }
}
