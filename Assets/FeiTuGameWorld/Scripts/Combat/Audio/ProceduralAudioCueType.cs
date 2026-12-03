namespace FeiTuGameWorld.Combat.Audio
{
    /// <summary>
    /// 《废土中的正义》程序化合成音效事件类型。
    /// 全部由纯数学波形在运行期实时生成 AudioClip，零外部版权音频文件依赖。
    /// </summary>
    public enum ProceduralAudioCueType
    {
        None = 0,
        WeaponSwing = 1,
        EnemyHitMetal = 2,
        EnemyKilled = 3,
        PlayerDamaged = 4,
        PlayerRoll = 5,
        ScavengeLoot = 6,
        PlayerDeath = 7,
        PlayerRevive = 8,
        BossEncounterStart = 9
    }
}
