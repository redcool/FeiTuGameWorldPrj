using BoxSouls;
using UnityEngine;

namespace FeiTuGameWorld.WorldIntegration
{
    /// <summary>
    /// 角色外观动画镜像器（零侵入替换 boxMan 视觉外观）。
    /// 在保留 BoxSouls 原生骨骼与 WeaponSocket 挂载点完整不变的前提下，
    /// 隐藏盒子网格并每帧把主 Animator 参数与状态镜像到 Synty Humanoid 外观角色，避免改动 BoxSouls 子模块。
    /// </summary>
    public sealed class AnimatorStateMirror : MonoBehaviour
    {
        [SerializeField]
        private Animator sourceAnimator;

        [SerializeField]
        private Animator targetVisualAnimator;

        private static readonly int SpeedXHash = Animator.StringToHash(Consts.AnimatorParameters.SpeedX);
        private static readonly int SpeedZHash = Animator.StringToHash(Consts.AnimatorParameters.SpeedZ);
        private static readonly int IsTwoHandsHash = Animator.StringToHash(Consts.AnimatorParameters.IsTwoHands);
        private static readonly int IsInteractingHash = Animator.StringToHash(Consts.AnimatorParameters.IsInteracting);
        private static readonly int IsFallingHash = Animator.StringToHash(Consts.AnimatorParameters.IsFalling);
        private static readonly int IsJumpLaunchHash = Animator.StringToHash(Consts.AnimatorParameters.IsJumpLaunch);
        private static readonly int CanComboHash = Animator.StringToHash(Consts.AnimatorParameters.CanCombo);
        private static readonly int AttackIndexHash = Animator.StringToHash(Consts.AnimatorParameters.AttackIndex);
        private static readonly int IsLeftHandPutBackHash = Animator.StringToHash(Consts.AnimatorParameters.IsLeftHandPutBack);

        private int lastOverrideStateHash;

        public void Configure(Animator source, Animator targetVisual)
        {
            sourceAnimator = source;
            targetVisualAnimator = targetVisual;
        }

        private void LateUpdate()
        {
            if (sourceAnimator == null || targetVisualAnimator == null)
            {
                return;
            }

            if (sourceAnimator.runtimeAnimatorController == null || targetVisualAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            targetVisualAnimator.SetFloat(SpeedXHash, sourceAnimator.GetFloat(SpeedXHash));
            targetVisualAnimator.SetFloat(SpeedZHash, sourceAnimator.GetFloat(SpeedZHash));
            targetVisualAnimator.SetBool(IsTwoHandsHash, sourceAnimator.GetBool(IsTwoHandsHash));
            targetVisualAnimator.SetBool(IsInteractingHash, sourceAnimator.GetBool(IsInteractingHash));
            targetVisualAnimator.SetBool(IsFallingHash, sourceAnimator.GetBool(IsFallingHash));
            targetVisualAnimator.SetBool(IsJumpLaunchHash, sourceAnimator.GetBool(IsJumpLaunchHash));
            targetVisualAnimator.SetBool(CanComboHash, sourceAnimator.GetBool(CanComboHash));
            targetVisualAnimator.SetInteger(AttackIndexHash, sourceAnimator.GetInteger(AttackIndexHash));
            targetVisualAnimator.SetBool(IsLeftHandPutBackHash, sourceAnimator.GetBool(IsLeftHandPutBackHash));

            // 当 Override 层进入新动作状态（翻滚、攻击、受击等）时，同步切入目标外观 Animator 对应状态。
            if (sourceAnimator.layerCount > 1 && targetVisualAnimator.layerCount > 1)
            {
                AnimatorStateInfo sourceOverrideInfo = sourceAnimator.GetCurrentAnimatorStateInfo(1);
                if (sourceOverrideInfo.fullPathHash != lastOverrideStateHash)
                {
                    lastOverrideStateHash = sourceOverrideInfo.fullPathHash;
                    targetVisualAnimator.CrossFade(sourceOverrideInfo.fullPathHash, 0.08f, 1, sourceOverrideInfo.normalizedTime);
                }
            }
        }
    }
}
