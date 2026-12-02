using UnityEngine;

namespace FeiTuGameWorld.Combat.Enemies
{
    /// <summary>
    /// 敌人状态视觉反馈控制器（使用 MaterialPropertyBlock 避免运行期产生材质实例泄漏）。
    /// 对应《废土中的正义》视觉锚点：常态天启霓虹蓝，蓄力前摇警示红，受击瞬白闪光。
    /// </summary>
    public sealed class EnemyVisualTelegraphFeedback : MonoBehaviour
    {
        private static readonly int BaseColorPropertyId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorPropertyId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Renderer bodyRenderer;

        [SerializeField]
        private Renderer visorOrWeaponRenderer;

        [SerializeField]
        private Color idleBodyColor = new Color(0.20f, 0.22f, 0.25f, 1f);

        [SerializeField]
        private Color idleAccentColor = new Color(0.16f, 0.66f, 1.0f, 1f);

        [SerializeField]
        private Color attackWindupColor = new Color(1.0f, 0.16f, 0.12f, 1f);

        [SerializeField]
        private Color attackActiveColor = new Color(1.0f, 0.55f, 0.10f, 1f);

        [SerializeField]
        private Color staggeredColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        [SerializeField]
        private Color deadColor = new Color(0.12f, 0.12f, 0.12f, 1f);

        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();

            if (bodyRenderer == null)
            {
                bodyRenderer = GetComponentInChildren<Renderer>();
            }
        }

        public void ConfigureRenderers(Renderer targetBodyRenderer, Renderer targetVisorOrWeaponRenderer)
        {
            bodyRenderer = targetBodyRenderer;
            visorOrWeaponRenderer = targetVisorOrWeaponRenderer;
        }

        public void ApplyVisualForState(EnemyCombatState combatState)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            switch (combatState)
            {
                case EnemyCombatState.AttackWindup:
                    SetRendererColor(bodyRenderer, idleBodyColor);
                    SetRendererColor(visorOrWeaponRenderer, attackWindupColor);
                    break;

                case EnemyCombatState.AttackActive:
                    SetRendererColor(bodyRenderer, attackActiveColor);
                    SetRendererColor(visorOrWeaponRenderer, attackWindupColor);
                    break;

                case EnemyCombatState.Staggered:
                    SetRendererColor(bodyRenderer, staggeredColor);
                    SetRendererColor(visorOrWeaponRenderer, staggeredColor);
                    break;

                case EnemyCombatState.Dead:
                    SetRendererColor(bodyRenderer, deadColor);
                    SetRendererColor(visorOrWeaponRenderer, deadColor);
                    break;

                default:
                    SetRendererColor(bodyRenderer, idleBodyColor);
                    SetRendererColor(visorOrWeaponRenderer, idleAccentColor);
                    break;
            }
        }

        private void SetRendererColor(Renderer targetRenderer, Color targetColor)
        {
            if (targetRenderer == null)
            {
                return;
            }

            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorPropertyId, targetColor);
            propertyBlock.SetColor(LegacyColorPropertyId, targetColor);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
