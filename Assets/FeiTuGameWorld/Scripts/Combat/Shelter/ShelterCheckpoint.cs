using System;
using BoxSouls;
using FeiTuGameWorld.Combat.Player;
using FTGameWorld.Coordinates;
using FTGameWorld.Diagnostics;
using FTGameWorld.FloatingOrigin;
using FTGameWorld.Streaming;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && FEITU_COMBAT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FeiTuGameWorld.Combat.Shelter
{
    /// <summary>
    /// 废土掩体安全点（对应小说《废土中的正义》03 号掩体，承担轻魂类“篝火”职责）。
    /// 自动向 PlayerRespawnOrchestrator 注册双精度逻辑坐标；玩家靠近按 E 键即可休整回满生命与精力。
    /// </summary>
    public sealed class ShelterCheckpoint : MonoBehaviour
    {
        private const string ModuleName = nameof(ShelterCheckpoint);

        [SerializeField]
        private string shelterDisplayName = "03 号掩体安全点";

        [Min(1f)]
        [SerializeField]
        private float interactionRadiusMeters = 4.5f;

        [SerializeField]
        private Vector3 respawnLocalOffset = new Vector3(0f, 0.5f, -2.2f);

        private PlayerControl cachedPlayerControl;
        private PlayerCombatResilienceController cachedPlayerResilience;
        private PlayerRespawnOrchestrator cachedRespawnOrchestrator;
        private bool isPlayerInsideRadius;
        private bool hasRegisteredAsActiveCheckpoint;

        public string ShelterDisplayName => shelterDisplayName;

        public event Action<ShelterCheckpoint> PlayerRestedAtShelter;

        private void Start()
        {
            ResolveSceneReferences();
            RegisterSelfIfNoCheckpointActive();
        }

        private void Update()
        {
            if (cachedPlayerControl == null)
            {
                ResolveSceneReferences();
                if (cachedPlayerControl == null)
                {
                    return;
                }
            }

            float horizontalDistance = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(cachedPlayerControl.transform.position.x, 0f, cachedPlayerControl.transform.position.z));

            isPlayerInsideRadius = horizontalDistance <= interactionRadiusMeters;

            if (isPlayerInsideRadius && !hasRegisteredAsActiveCheckpoint)
            {
                ActivateCheckpoint();
            }

            if (isPlayerInsideRadius && WasInteractKeyPressed())
            {
                RestAtShelter();
            }
        }

        private void OnGUI()
        {
            if (!isPlayerInsideRadius)
            {
                return;
            }

            Rect promptRect = new Rect((Screen.width * 0.5f) - 160f, Screen.height - 96f, 320f, 38f);
            GUI.Box(promptRect, $"[E] 在 {shelterDisplayName} 休整（恢复生命与精力）");
        }

        public void ActivateCheckpoint()
        {
            ResolveSceneReferences();
            if (cachedRespawnOrchestrator == null)
            {
                return;
            }

            LogicalWorldPosition respawnLogicalPosition = CalculateRespawnLogicalPosition();
            cachedRespawnOrchestrator.SetActiveShelterCheckpoint(shelterDisplayName, respawnLogicalPosition);
            hasRegisteredAsActiveCheckpoint = true;
        }

        public void RestAtShelter()
        {
            ResolveSceneReferences();
            ActivateCheckpoint();

            if (cachedPlayerResilience != null)
            {
                cachedPlayerResilience.RestoreFullHealthAndEnergy();
            }

            PlayerRestedAtShelter?.Invoke(this);
            WorldStreamingLogger.LogInfo(ModuleName, $"玩家在 {shelterDisplayName} 完成休整。");
        }

        public LogicalWorldPosition CalculateRespawnLogicalPosition()
        {
            Vector3 respawnWorldPosition = transform.TransformPoint(respawnLocalOffset);

            FloatingOriginOrchestrator floatingOriginOrchestrator = FindObjectOfType<FloatingOriginOrchestrator>();
            WorldStreamingOrchestrator streamingOrchestrator = FindObjectOfType<WorldStreamingOrchestrator>();

            if (floatingOriginOrchestrator != null &&
                streamingOrchestrator != null &&
                streamingOrchestrator.StreamingSettings != null)
            {
                return WorldCoordinateConverter.UnityToLogicalPosition(
                    respawnWorldPosition,
                    floatingOriginOrchestrator.OriginChunkCoordinate,
                    streamingOrchestrator.StreamingSettings.ChunkSizeMeters);
            }

            return new LogicalWorldPosition(respawnWorldPosition.x, respawnWorldPosition.y, respawnWorldPosition.z);
        }

        private void RegisterSelfIfNoCheckpointActive()
        {
            if (cachedRespawnOrchestrator != null && !cachedRespawnOrchestrator.HasActiveCheckpoint)
            {
                ActivateCheckpoint();
            }
        }

        private void ResolveSceneReferences()
        {
            if (cachedPlayerControl == null)
            {
                cachedPlayerControl = FindObjectOfType<PlayerControl>();
            }

            if (cachedPlayerResilience == null && cachedPlayerControl != null)
            {
                cachedPlayerResilience = cachedPlayerControl.GetComponent<PlayerCombatResilienceController>();
            }

            if (cachedRespawnOrchestrator == null)
            {
                cachedRespawnOrchestrator = FindObjectOfType<PlayerRespawnOrchestrator>();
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
