namespace BulletCrypt.Gameplay
{
    /// <summary>
    /// Reproductor de sonidos por nombre de cue. Lo implementa Presentation
    /// (AudioSynth, clips generados por código). Cues: shoot, shotgun,
    /// melee, hit, hurt, dodge, ability, telegraphChaser, telegraphShooter,
    /// telegraphFan, enemyDie, roomClear, death, swap, empty y, desde el
    /// bucle v0.2, telegraphBossCharge, telegraphBossFan,
    /// telegraphBossSummon, bossPhase2, bossCrash, bossDie, hotZoneWarn,
    /// levelUp, upgradePick, chestOpen, buyItem, restHeal y,
    /// desde la fase 4 v0.4, coin y eliteDie.
    /// </summary>
    public interface ISoundPlayer
    {
        void Play(string cue);

        /// <summary>Volúmenes de ajustes v7 en % (10..100, sin
        /// 0). Música aún sin cues: se guarda para Audio.</summary>
        void SetVolumes(int musicPercent, int sfxPercent);
    }
}
