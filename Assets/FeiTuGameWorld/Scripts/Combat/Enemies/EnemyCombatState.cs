namespace FeiTuGameWorld.Combat.Enemies
{
    /// <summary>
    /// 轻魂类敌人战斗状态枚举。
    /// 显式区分前摇（Windup）、判定（Active）与后摇（Recovery），保证读招与反击手感清晰。
    /// </summary>
    public enum EnemyCombatState
    {
        Idle = 0,
        Patrol = 1,
        Chase = 2,
        AttackWindup = 3,
        AttackActive = 4,
        AttackRecovery = 5,
        Staggered = 6,
        Dead = 7
    }
}
