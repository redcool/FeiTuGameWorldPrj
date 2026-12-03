using BoxSouls;
using FTGameWorld.Diagnostics;
using UnityEngine;

namespace FeiTuGameWorld.WorldIntegration
{
    /// <summary>
    /// 废土武器外观手骨绑定器。
    /// 在 PlayerControl.Awake() 初始化完原生武器碰撞盒后，隐藏旧 boxMan 骨骼上浮空的红/绿测试剑网格
    /// （保留其 WeaponDamageCollider 伤害判定不受影响），并把真实 Synty 废土武器挂接到角色手骨。
    /// </summary>
    public sealed class SyntyWeaponVisualBinder : MonoBehaviour
    {
        private const string ModuleName = nameof(SyntyWeaponVisualBinder);

        [SerializeField]
        private PlayerControl playerControl;

        [SerializeField]
        private Animator syntyVisualAnimator;

        [SerializeField]
        private Transform rightHandWeaponVisual;

        [SerializeField]
        private Transform leftHandWeaponVisual;

        [SerializeField]
        private Vector3 rightHandLocalPosition = new Vector3(0.02f, 0.04f, 0.03f);

        [SerializeField]
        private Vector3 rightHandLocalEulerAngles = new Vector3(0f, 90f, 90f);

        [SerializeField]
        private Vector3 leftHandLocalPosition = new Vector3(-0.02f, 0.04f, 0.03f);

        [SerializeField]
        private Vector3 leftHandLocalEulerAngles = new Vector3(0f, -90f, -90f);

        private Transform lastHiddenLeftWeaponInstance;
        private Transform lastHiddenRightWeaponInstance;

        public Transform RightHandWeaponVisual => rightHandWeaponVisual;
        public Transform LeftHandWeaponVisual => leftHandWeaponVisual;
        public bool AreWeaponsAttachedToHands { get; private set; }

        public void Configure(
            PlayerControl targetPlayerControl,
            Animator targetSyntyAnimator,
            Transform rightVisual,
            Transform leftVisual)
        {
            playerControl = targetPlayerControl;
            syntyVisualAnimator = targetSyntyAnimator;
            rightHandWeaponVisual = rightVisual;
            leftHandWeaponVisual = leftVisual;
        }

        private void Start()
        {
            HideLegacyDebugWeaponRenderers();
            AttachWeaponVisualsToHumanoidHands();
        }

        private void LateUpdate()
        {
            // 若玩家运行期切换左右手武器，原生 BoxSouls 会重建 weaponInst，此处以轻量引用比对同步隐藏测试剑模型。
            if (playerControl == null || playerControl.playerWeaponControl == null)
            {
                return;
            }

            Transform currentLeftInstance = playerControl.playerWeaponControl.leftHandWeaponInfo?.weaponInst;
            Transform currentRightInstance = playerControl.playerWeaponControl.rightHandWeaponInfo?.weaponInst;
            if (currentLeftInstance != lastHiddenLeftWeaponInstance ||
                currentRightInstance != lastHiddenRightWeaponInstance)
            {
                HideLegacyDebugWeaponRenderers();
            }
        }

        private void HideLegacyDebugWeaponRenderers()
        {
            if (playerControl == null || playerControl.playerWeaponControl == null)
            {
                return;
            }

            lastHiddenLeftWeaponInstance = playerControl.playerWeaponControl.leftHandWeaponInfo?.weaponInst;
            lastHiddenRightWeaponInstance = playerControl.playerWeaponControl.rightHandWeaponInfo?.weaponInst;
            HideRenderersOnly(lastHiddenLeftWeaponInstance);
            HideRenderersOnly(lastHiddenRightWeaponInstance);
        }

        private static void HideRenderersOnly(Transform weaponInstanceTransform)
        {
            if (weaponInstanceTransform == null)
            {
                return;
            }

            Renderer[] renderers = weaponInstanceTransform.GetComponentsInChildren<Renderer>(includeInactive: true);
            for (int index = 0; index < renderers.Length; index++)
            {
                renderers[index].enabled = false;
            }
        }

        private void AttachWeaponVisualsToHumanoidHands()
        {
            if (syntyVisualAnimator == null || !syntyVisualAnimator.isHuman)
            {
                return;
            }

            bool attachedRight = false;
            bool attachedLeft = false;

            if (rightHandWeaponVisual != null)
            {
                Transform rightHandBone = syntyVisualAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHandBone != null)
                {
                    rightHandWeaponVisual.SetParent(rightHandBone, worldPositionStays: false);
                    rightHandWeaponVisual.localPosition = rightHandLocalPosition;
                    rightHandWeaponVisual.localEulerAngles = rightHandLocalEulerAngles;
                    attachedRight = true;
                }
            }

            if (leftHandWeaponVisual != null)
            {
                Transform leftHandBone = syntyVisualAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
                if (leftHandBone != null)
                {
                    leftHandWeaponVisual.SetParent(leftHandBone, worldPositionStays: false);
                    leftHandWeaponVisual.localPosition = leftHandLocalPosition;
                    leftHandWeaponVisual.localEulerAngles = leftHandLocalEulerAngles;
                    attachedLeft = true;
                }
            }

            AreWeaponsAttachedToHands = attachedRight || attachedLeft;
            WorldStreamingLogger.LogInfo(ModuleName, "已隐藏旧测试双剑并完成 Synty 废土武器手骨绑定。");
        }
    }
}
