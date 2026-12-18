using System;
using System.Collections.Generic;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    /// <summary>Modo historia v0.7.0: 15 capítulos, boss y
    /// reliquia por capítulo, orden manda, puerta de Tollan
    /// con las 15, poder acotado y guardado v8 compatible.</summary>
    public class HistoriaCapitulosTests
    {
        private static ProfileData ProfileWithRelics(int count)
        {
            var profile = new ProfileData();
            var ids = new List<string>();
            for (int i = 0; i < count; i++)
                ids.Add(StoryChapters.All[i].RelicId);
            profile.storyRelicIds = ids.ToArray();
            profile.Sanitize();
            return profile;
        }

        [Test]
        public void Catalogo_15CapitulosBossYReliquiaUnicos()
        {
            Assert.AreEqual(15, StoryChapters.All.Count);
            var floors = new HashSet<FloorStyle>();
            var bosses = new HashSet<string>();
            var relics = new HashSet<string>();
            for (int i = 0; i < StoryChapters.All.Count; i++)
            {
                StoryChapterDef ch = StoryChapters.All[i];
                Assert.AreEqual(i + 1, ch.Number);
                Assert.IsTrue(floors.Add(ch.Floor), ch.Floor.ToString());
                Assert.IsTrue(bosses.Add(ch.BossId), ch.BossId);
                Assert.IsTrue(relics.Add(ch.RelicId), ch.RelicId);
                // El boss del capítulo es el mini-boss real
                // del piso (sin rediseñar mini-bosses).
                MiniBossDef mini = V05Content.MiniBossForSector(
                    DescentGenerator.SectorFor(ch.Floor));
                Assert.IsNotNull(mini, ch.Floor.ToString());
                Assert.AreEqual(ch.BossId, mini.Id);
                Assert.IsFalse(string.IsNullOrEmpty(ch.RelicNameEs));
                Assert.IsFalse(string.IsNullOrEmpty(ch.RelicNameEn));
            }
            // Cripta Baja: antesala libre, sin capítulo.
            Assert.IsNull(StoryChapters.ForFloor(
                FloorStyle.CriptaBaja));
        }

        [Test]
        public void Orden_LaReliquiaSoloCaeEnSuCapitulo()
        {
            var profile = new ProfileData();
            // Boss futuro en bajada libre: no suelta reliquia.
            Assert.IsNull(StoryChapters.ApplyBossDefeated(
                profile, FloorStyle.Archivo));
            Assert.AreEqual(0, StoryChapters.RelicsOwned(profile));
            // Capítulo 1: cae, permanente e idempotente.
            StoryChapterDef won = StoryChapters.ApplyBossDefeated(
                profile, FloorStyle.Forja);
            Assert.IsNotNull(won);
            Assert.AreEqual(1, won.Number);
            Assert.AreEqual(1, StoryChapters.RelicsOwned(profile));
            Assert.IsNull(StoryChapters.ApplyBossDefeated(
                profile, FloorStyle.Forja));
            Assert.AreEqual(2,
                StoryChapters.NextChapter(profile).Number);
            // Morir no quita reliquias: el perfil las conserva
            // tras sanear (la muerte solo toca la bolsa).
            profile.Sanitize();
            Assert.AreEqual(1, StoryChapters.RelicsOwned(profile));
        }

        [Test]
        public void PuertaTollan_ExigeLas15_LegadoNoSeRecierra()
        {
            Assert.IsFalse(StoryChapters.CanFaceTollan(
                ProfileWithRelics(0)));
            Assert.IsFalse(StoryChapters.CanFaceTollan(
                ProfileWithRelics(14)));
            Assert.IsTrue(StoryChapters.CanFaceTollan(
                ProfileWithRelics(15)));
            Assert.AreEqual(1, StoryChapters.RelicsMissing(
                ProfileWithRelics(14)));
            var legacy = ProfileWithRelics(3);
            legacy.bellBroken = true;
            Assert.IsTrue(StoryChapters.CanFaceTollan(legacy),
                "post-final legado no se recierra");
        }

        [Test]
        public void PoderAcotado_DpsYServivencia_0_7_15()
        {
            // DPS base de referencia: pistola de chispa.
            const float baseDps = 100f;
            const float baseHp = 100f;
            float[] expectedDamage = { 1f, 1.0457f, 1.0773f };
            // 0 reliquias: sin bono. 7: daño x3, vida x2,
            // velocidad x2. 15: daño x5, vida x5, vel. x5.
            int[] counts = { 0, 7, 15 };
            for (int i = 0; i < counts.Length; i++)
            {
                ProfileData profile = ProfileWithRelics(counts[i]);
                RunModifiers mods = RunModifiers
                    .FromUpgrades(Array.Empty<string>())
                    .WithStoryRelics(profile);
                Assert.AreEqual(expectedDamage[i],
                    mods.DamageMultiplier, 0.001f,
                    "daño con " + counts[i]);
                float dps = baseDps * mods.DamageMultiplier;
                Assert.LessOrEqual(dps, baseDps * 1.08f,
                    "techo DPS +8%");
                float hp = baseHp + mods.MaxHealthBonus;
                Assert.LessOrEqual(hp, baseHp + 20f,
                    "techo vida +20");
                Assert.LessOrEqual(mods.MoveSpeedMultiplier,
                    1.052f, "techo velocidad +5%");
            }
            RunModifiers full = RunModifiers
                .FromUpgrades(Array.Empty<string>())
                .WithStoryRelics(ProfileWithRelics(15));
            Assert.AreEqual(20f, full.MaxHealthBonus, 0.001f);
            Assert.AreEqual(1.05101f, full.MoveSpeedMultiplier,
                0.001f);
        }

        [Test]
        public void GuardadoV8_MigracionAditivaYSaneado()
        {
            Assert.AreEqual(8, ProfileData.CurrentVersion);
            var v7 = new ProfileData
            {
                version = 7,
                ratCoin = 123,
                maraFreed = true,
                storyRelicIds = null,
            };
            Assert.IsTrue(ProfileData.TryMigrateToCurrent(
                v7, out string error), error);
            Assert.AreEqual(8, v7.version);
            Assert.AreEqual(123, v7.ratCoin);
            Assert.IsTrue(v7.maraFreed);
            Assert.AreEqual(0, StoryChapters.RelicsOwned(v7));
            // Ids desconocidos/duplicados se sanean.
            var dirty = new ProfileData
            {
                storyRelicIds = new[]
                {
                    StoryChapters.All[0].RelicId,
                    StoryChapters.All[0].RelicId,
                    "reliquia-inventada", "",
                },
            };
            dirty.Sanitize();
            Assert.AreEqual(1, dirty.storyRelicIds.Length);
            Assert.AreEqual(1, StoryChapters.RelicsOwned(dirty));
            // Versión futura se rechaza sin tocar.
            var future = new ProfileData { version = 99 };
            Assert.IsFalse(ProfileData.TryMigrateToCurrent(
                future, out _));
        }

        [Test]
        public void Eleccion_PisoDeCapituloGarantizado()
        {
            for (ulong seed = 1; seed <= 50; seed++)
            {
                FloorStyle[] offered =
                    DescentPlan.OfferedFirstFloors(seed, true,
                        FloorStyle.MinaDeCarbonVivo);
                Assert.Contains(FloorStyle.MinaDeCarbonVivo,
                    offered, "semilla " + seed);
                FloorStyle[] next = DescentPlan.NextFloorChoices(
                    seed, new[] { FloorStyle.Forja },
                    FloorStyle.TeatroHundido);
                Assert.Contains(FloorStyle.TeatroHundido, next);
            }
        }

        [Test]
        public void ObjetivoYGlifos_EsEn()
        {
            ProfileData profile = ProfileWithRelics(1);
            StringAssert.Contains("Capítulo 2/15 (8 salas)",
                StoryChapters.ObjectiveText(profile, false));
            StringAssert.Contains("Chapter 2/15",
                StoryChapters.ObjectiveText(profile, true));
            string glyphs = StoryChapters.RelicGlyphs(profile);
            Assert.AreEqual(15, glyphs.Length);
            Assert.AreEqual('●', glyphs[0]);
            Assert.AreEqual('○', glyphs[1]);
            StringAssert.Contains("15/15",
                StoryChapters.ObjectiveText(
                    ProfileWithRelics(15), false));
        }
        [Test]
        public void Actos_SeleccionYDesbloqueoEnSecuencia()
        {
            var profile = new ProfileData();
            Assert.AreEqual(1, StoryChapters.All[0].Act);
            Assert.AreEqual(1, StoryChapters.All[4].Act);
            Assert.AreEqual(2, StoryChapters.All[5].Act);
            Assert.AreEqual(3, StoryChapters.All[14].Act);
            // Primero desbloqueado, resto en secuencia.
            Assert.IsTrue(StoryChapters.IsUnlocked(profile,
                StoryChapters.All[0]));
            Assert.IsFalse(StoryChapters.IsUnlocked(profile,
                StoryChapters.All[1]));
            Assert.IsFalse(StoryChapters.SelectChapter(profile, 3));
            Assert.IsTrue(StoryChapters.SelectChapter(profile, 1));
            Assert.AreEqual(1,
                StoryChapters.SelectedChapter(profile).Number);
            StoryChapters.ApplyBossDefeated(profile,
                FloorStyle.Forja);
            Assert.IsTrue(StoryChapters.IsUnlocked(profile,
                StoryChapters.All[1]));
            Assert.IsTrue(StoryChapters.SelectChapter(profile, 2));
            Assert.AreEqual(2,
                StoryChapters.SelectedChapter(profile).Number);
            // Mezcla de diseños: cada capítulo mezcla otro.
            foreach (StoryChapterDef ch in StoryChapters.All)
                Assert.AreNotEqual(ch.Design, ch.MixDesign,
                    "capítulo " + ch.Number);
        }

        [Test]
        public void CapituloLargo_8SalasValido()
        {
            foreach (StoryChapterDef ch in StoryChapters.All)
            {
                RingMap map = DescentGenerator
                    .GenerateChapterFloor(424242UL, ch.Design,
                        ch.MixDesign);
                Assert.AreEqual(8, map.Chambers.Length,
                    "capítulo " + ch.Number);
                Assert.AreEqual(FloorRoomRole.Entrada,
                    map.RoomRoles[0]);
                Assert.AreEqual(FloorRoomRole.Sello,
                    map.RoomRoles[7]);
                Assert.IsTrue(DescentGenerator.ValidateFloor(
                    map, out string error),
                    "capítulo " + ch.Number + ": " + error);
            }
            // Bajada libre sigue a 6 salas.
            RingMap free = DescentGenerator.GenerateFloor(
                424242UL, FloorStyle.Forja, 0, 0);
            Assert.AreEqual(6, free.Chambers.Length);
        }

    }
}