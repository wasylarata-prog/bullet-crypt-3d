using System;
using System.IO;
using BulletCrypt.Core;
using BulletCrypt.Gameplay;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    /// <summary>
    /// Guardado de perfil: JSON versionado y atómico (temp + .bak +
    /// rename). Corrupto o truncado cae al .bak; ambos corruptos dan
    /// perfil nuevo sin excepción; una versión futura se rechaza y
    /// nunca se pisa al guardar. Fase 1 v0.4: v0/v1 (brasas) migran
    /// a v2 (Rat Coin guardado) sin perder progreso.
    /// </summary>
    public sealed class ProfileSaveTests
    {
        private string _dir;
        private string _path;
        private ProfileSaveService _service;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(),
                "bulletcrypt-profile-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "profile.json");
            _service = new ProfileSaveService(_path);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
                Directory.Delete(_dir, recursive: true);
        }

        private static ProfileData Sample(int ratCoin)
        {
            return new ProfileData
            {
                version = ProfileData.CurrentVersion,
                ratCoin = ratCoin,
                runsPlayed = 7,
                runsWon = 2,
                bestRoomsCleared = 9,
                unlocks = new[] { "clase-ivo", "arma-eco" },
            };
        }

        private static void AssertSample(ProfileData actual, int ratCoin)
        {
            Assert.IsNotNull(actual);
            Assert.AreEqual(ProfileData.CurrentVersion, actual.version);
            Assert.AreEqual(ratCoin, actual.ratCoin);
            Assert.AreEqual(0, actual.brasas, "El campo legado queda a 0 tras migrar/sanear.");
            Assert.AreEqual(7, actual.runsPlayed);
            Assert.AreEqual(2, actual.runsWon);
            Assert.AreEqual(9, actual.bestRoomsCleared);
            Assert.AreEqual(new[] { "clase-ivo", "arma-eco" }, actual.unlocks);
        }

        [Test]
        public void RoundTrip_GuardarYCargar_ConservaTodo()
        {
            Assert.IsTrue(_service.Save(Sample(ratCoin: 135)));

            ProfileData loaded = new ProfileSaveService(_path).Load();

            AssertSample(loaded, ratCoin: 135);
        }

        [Test]
        public void Load_SinArchivo_DevuelvePerfilNuevo()
        {
            ProfileData loaded = _service.Load();

            Assert.IsNotNull(loaded);
            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            Assert.AreEqual(0, loaded.ratCoin);
            Assert.AreEqual(0, loaded.runsPlayed);
            Assert.AreEqual(0, loaded.runsWon);
            Assert.AreEqual(0, loaded.bestRoomsCleared);
            Assert.IsNotNull(loaded.unlocks);
            Assert.AreEqual(0, loaded.unlocks.Length);
            Assert.IsFalse(_service.SaveBlockedByFutureVersion);
        }

        [Test]
        public void Load_PrincipalCorrupto_CargaElBak()
        {
            Assert.IsTrue(_service.Save(Sample(ratCoin: 50)));
            Assert.IsTrue(_service.Save(Sample(ratCoin: 80)));
            // Truncado a mitad de escritura, el caso que el .bak cubre.
            File.WriteAllText(_path, "{\"version\":1,\"brasas\":");

            ProfileData loaded = new ProfileSaveService(_path).Load();

            AssertSample(loaded, ratCoin: 50);
        }

        [Test]
        public void Load_PrincipalAusentePeroBakPresente_CargaElBak()
        {
            Assert.IsTrue(_service.Save(Sample(ratCoin: 50)));
            Assert.IsTrue(_service.Save(Sample(ratCoin: 80)));
            // Crash entre los dos renames: solo queda el .bak.
            File.Delete(_path);

            ProfileData loaded = new ProfileSaveService(_path).Load();

            AssertSample(loaded, ratCoin: 50);
        }

        [Test]
        public void Load_AmbosCorruptos_PerfilNuevoSinExcepcion()
        {
            File.WriteAllText(_path, "esto no es json");
            File.WriteAllText(_path + ".bak", "{\"version\":1,\"brasas\":");

            ProfileData loaded = null;
            Assert.DoesNotThrow(() => loaded = _service.Load());

            Assert.IsNotNull(loaded);
            Assert.AreEqual(0, loaded.ratCoin);
            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            // Y se puede volver a guardar encima de la basura.
            Assert.IsTrue(_service.Save(Sample(ratCoin: 10)));
            AssertSample(new ProfileSaveService(_path).Load(), ratCoin: 10);
        }

        [Test]
        public void Load_VersionFutura_RechazadaYGuardarNoPisaElArchivo()
        {
            const string futureJson =
                "{\"version\":99,\"brasas\":500,\"runsPlayed\":40," +
                "\"runsWon\":9,\"bestRoomsCleared\":12,\"unlocks\":[\"x\"]}";
            File.WriteAllText(_path, futureJson);

            ProfileData loaded = _service.Load();

            // Perfil nuevo en memoria: no se interpreta lo que no se conoce.
            Assert.IsNotNull(loaded);
            Assert.AreEqual(0, loaded.ratCoin);
            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            Assert.IsTrue(_service.SaveBlockedByFutureVersion);

            // Guardar NO sobrescribe el archivo de la versión futura:
            // una build vieja no debe destruir el progreso de una nueva.
            Assert.IsFalse(_service.Save(Sample(ratCoin: 10)));
            Assert.AreEqual(futureJson, File.ReadAllText(_path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Load_BakDeVersionFutura_TambienBloqueaElGuardado()
        {
            const string futureJson = "{\"version\":99,\"brasas\":500}";
            File.WriteAllText(_path, "corrupto");
            File.WriteAllText(_path + ".bak", futureJson);

            ProfileData loaded = _service.Load();

            Assert.AreEqual(0, loaded.ratCoin);
            Assert.IsTrue(_service.SaveBlockedByFutureVersion);
            Assert.IsFalse(_service.Save(Sample(ratCoin: 10)));
            Assert.AreEqual(futureJson, File.ReadAllText(_path + ".bak"));
        }

        [Test]
        public void Save_SinLoadPrevio_VersionFuturaEnPrincipal_NoPisaNada()
        {
            // Save se protege solo: aunque nadie haya llamado a Load en
            // esta instancia, debe mirar el disco antes de escribir.
            const string futureJson =
                "{\"version\":99,\"brasas\":500,\"runsPlayed\":40," +
                "\"runsWon\":9,\"bestRoomsCleared\":12,\"unlocks\":[\"x\"]}";
            const string bakJson =
                "{\"version\":1,\"brasas\":50,\"runsPlayed\":7," +
                "\"runsWon\":2,\"bestRoomsCleared\":9,\"unlocks\":[]}";
            File.WriteAllText(_path, futureJson);
            File.WriteAllText(_path + ".bak", bakJson);
            byte[] mainBefore = File.ReadAllBytes(_path);
            byte[] bakBefore = File.ReadAllBytes(_path + ".bak");

            var fresh = new ProfileSaveService(_path);
            Assert.IsFalse(fresh.Save(Sample(ratCoin: 10)),
                "Guardar sobre una versión futura debe negarse sin Load previo.");
            Assert.IsTrue(fresh.SaveBlockedByFutureVersion);

            Assert.AreEqual(mainBefore, File.ReadAllBytes(_path),
                "El principal de versión futura queda byte a byte intacto.");
            Assert.AreEqual(bakBefore, File.ReadAllBytes(_path + ".bak"),
                "El .bak tampoco se toca.");
            Assert.IsFalse(File.Exists(_path + ".tmp"),
                "Ni siquiera se crea el temporal.");
        }

        [Test]
        public void Save_SinLoadPrevio_VersionFuturaSoloEnBak_NoPisaNada()
        {
            // La comprobación cubre principal Y .bak: un .bak futuro con
            // principal válido tampoco se puede pisar al rotar.
            const string mainJson =
                "{\"version\":1,\"brasas\":80,\"runsPlayed\":7," +
                "\"runsWon\":2,\"bestRoomsCleared\":9,\"unlocks\":[]}";
            const string bakJson = "{\"version\":99,\"brasas\":500}";
            File.WriteAllText(_path, mainJson);
            File.WriteAllText(_path + ".bak", bakJson);
            byte[] mainBefore = File.ReadAllBytes(_path);
            byte[] bakBefore = File.ReadAllBytes(_path + ".bak");

            var fresh = new ProfileSaveService(_path);
            Assert.IsFalse(fresh.Save(Sample(ratCoin: 10)));
            Assert.IsTrue(fresh.SaveBlockedByFutureVersion);

            Assert.AreEqual(mainBefore, File.ReadAllBytes(_path));
            Assert.AreEqual(bakBefore, File.ReadAllBytes(_path + ".bak"));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Save_PrincipalCorrupto_NoDegradaElBakBueno()
        {
            Assert.IsTrue(_service.Save(Sample(ratCoin: 50)));
            Assert.IsTrue(_service.Save(Sample(ratCoin: 80)));
            // Principal corrupto (p. ej. truncado por un corte de luz) y
            // .bak bueno con el guardado de 50 brasas.
            File.WriteAllText(_path, "{\"version\":1,\"brasas\":");
            byte[] bakBefore = File.ReadAllBytes(_path + ".bak");

            Assert.IsTrue(new ProfileSaveService(_path).Save(Sample(ratCoin: 120)));

            // El corrupto NO se promueve a .bak: el bueno se conserva
            // byte a byte y el nuevo guardado queda en el principal.
            Assert.AreEqual(bakBefore, File.ReadAllBytes(_path + ".bak"),
                "Guardar no debe degradar un .bak bueno con basura.");
            AssertSample(new ProfileSaveService(_path).Load(), ratCoin: 120);

            // Crash simulado entre renames (principal ausente): Load
            // recupera el perfil válido del .bak conservado.
            File.Delete(_path);
            AssertSample(new ProfileSaveService(_path).Load(), ratCoin: 50);
        }

        [Test]
        public void Save_PrincipalCorruptoSinBak_GuardaSinInventarBak()
        {
            File.WriteAllText(_path, "esto no es json");

            Assert.IsTrue(_service.Save(Sample(ratCoin: 10)));

            AssertSample(new ProfileSaveService(_path).Load(), ratCoin: 10);
            Assert.IsFalse(File.Exists(_path + ".bak"),
                "Sin .bak previo y con el principal corrupto no hay nada " +
                "bueno que conservar como .bak.");
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void Load_V0SinCampoVersion_MigraAActualConservandoDatos()
        {
            File.WriteAllText(_path,
                "{\"brasas\":120,\"runsPlayed\":7,\"runsWon\":2," +
                "\"bestRoomsCleared\":9,\"unlocks\":[\"clase-ivo\",\"arma-eco\"]}");

            ProfileData loaded = _service.Load();

            AssertSample(loaded, ratCoin: 120);

            // Al guardar, el archivo ya lleva la versión actual y el
            // Rat Coin guardado con su nombre nuevo.
            Assert.IsTrue(_service.Save(loaded));
            StringAssert.Contains("\"version\":" + ProfileData.CurrentVersion,
                File.ReadAllText(_path));
            StringAssert.Contains("\"ratCoin\":120",
                File.ReadAllText(_path));
        }

        [Test]
        public void Load_V1ConBrasas_MigraAActualComoRatCoinGuardado()
        {
            // Guardado real de la 0.3: version 1 y moneda en brasas.
            File.WriteAllText(_path,
                "{\"version\":1,\"brasas\":235,\"runsPlayed\":11," +
                "\"runsWon\":3,\"bestRoomsCleared\":6," +
                "\"unlocks\":[\"clase-ivo\"]}");

            ProfileData loaded = _service.Load();

            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            Assert.AreEqual(235, loaded.ratCoin,
                "Las brasas v1 pasan a Rat Coin guardado sin perder nada.");
            Assert.AreEqual(0, loaded.brasas);
            Assert.AreEqual(11, loaded.runsPlayed);
            Assert.AreEqual(3, loaded.runsWon);
            Assert.AreEqual(6, loaded.bestRoomsCleared);
            Assert.AreEqual(new[] { "clase-ivo" }, loaded.unlocks);

            // Roundtrip v3: guardar y recargar conserva el Rat Coin.
            Assert.IsTrue(_service.Save(loaded));
            ProfileData reloaded = new ProfileSaveService(_path).Load();
            Assert.AreEqual(ProfileData.CurrentVersion, reloaded.version);
            Assert.AreEqual(235, reloaded.ratCoin);
            StringAssert.Contains("\"version\":" + ProfileData.CurrentVersion, File.ReadAllText(_path));
            StringAssert.Contains("\"ratCoin\":235", File.ReadAllText(_path));
        }

        [Test]
        public void Load_V2MigraAActual_ConservaRatCoinGuardado()
        {
            File.WriteAllText(_path,
                "{\"version\":2,\"ratCoin\":88,\"brasas\":0," +
                "\"runsPlayed\":4,\"runsWon\":1," +
                "\"bestRoomsCleared\":5,\"unlocks\":[]}");

            ProfileData loaded = _service.Load();

            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            Assert.AreEqual(88, loaded.ratCoin);
            Assert.AreEqual(4, loaded.runsPlayed);
        }

        [Test]
        public void Guardar_NoDejaTmpYConservaBakAnterior()
        {
            Assert.IsTrue(_service.Save(Sample(ratCoin: 50)));
            Assert.IsFalse(File.Exists(_path + ".tmp"),
                "La escritura atómica no debe dejar el .tmp.");

            Assert.IsTrue(_service.Save(Sample(ratCoin: 80)));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
            Assert.IsTrue(File.Exists(_path + ".bak"),
                "El guardado anterior debe quedar como .bak.");
            StringAssert.Contains("\"ratCoin\":50", File.ReadAllText(_path + ".bak"));
        }

        [Test]
        public void Load_ValoresInvalidos_SeSanean()
        {
            File.WriteAllText(_path,
                "{\"version\":1,\"brasas\":-50,\"runsPlayed\":3,\"runsWon\":9," +
                "\"bestRoomsCleared\":-2," +
                "\"unlocks\":[\"clase-ivo\",null,\"\",\"clase-ivo\"]}");

            ProfileData loaded = _service.Load();

            Assert.AreEqual(0, loaded.ratCoin, "El Rat Coin guardado nunca es negativo.");
            Assert.AreEqual(3, loaded.runsPlayed);
            Assert.AreEqual(3, loaded.runsWon,
                "No se pueden ganar más partidas de las jugadas.");
            Assert.AreEqual(0, loaded.bestRoomsCleared);
            Assert.AreEqual(new[] { "clase-ivo" }, loaded.unlocks,
                "Unlocks sin nulos, vacíos ni duplicados.");
        }

        [Test]
        public void Save_SaneaYFuerzaLaVersionActual()
        {
            var dirty = new ProfileData
            {
                version = 0,
                ratCoin = -5,
                runsPlayed = -1,
                runsWon = -1,
                bestRoomsCleared = -1,
                unlocks = null,
            };

            Assert.IsTrue(_service.Save(dirty));

            ProfileData loaded = new ProfileSaveService(_path).Load();
            Assert.AreEqual(ProfileData.CurrentVersion, loaded.version);
            Assert.AreEqual(0, loaded.ratCoin);
            Assert.AreEqual(0, loaded.runsPlayed);
            Assert.IsNotNull(loaded.unlocks);
            Assert.AreEqual(0, loaded.unlocks.Length);
        }

        [Test]
        public void MigracionPura_V0YV1SubenAActual_YFuturaSeRechaza()
        {
            var v0 = new ProfileData { version = 0, brasas = 30 };
            string error;
            Assert.IsTrue(ProfileData.TryMigrateToCurrent(v0, out error));
            Assert.AreEqual(ProfileData.CurrentVersion, v0.version);
            Assert.AreEqual(30, v0.ratCoin);
            Assert.AreEqual(0, v0.brasas);

            var v1 = new ProfileData
            {
                version = 1, brasas = 77, runsPlayed = 5, runsWon = 1,
            };
            Assert.IsTrue(ProfileData.TryMigrateToCurrent(v1, out error));
            Assert.AreEqual(ProfileData.CurrentVersion, v1.version);
            Assert.AreEqual(77, v1.ratCoin);
            Assert.AreEqual(0, v1.brasas);
            Assert.AreEqual(5, v1.runsPlayed);

            var future = new ProfileData { version = 99, ratCoin = 30 };
            Assert.IsFalse(ProfileData.TryMigrateToCurrent(future, out error));
            Assert.IsFalse(string.IsNullOrEmpty(error));
            Assert.AreEqual(99, future.version,
                "Una versión futura no se toca.");
        }

        [Test]
        public void Load_JsonV4RealSinCamposDeCuerpos_MigraAV5()
        {
            // JSON v4 tal como lo escribía la fase 4: sin
            // maraFreed ni selectedBodyId (correcciones fase 5:
            // migración real vía ProfileSaveService, no solo el
            // objeto en memoria con los campos ya presentes).
            const string v4Json =
                "{\"version\":4,\"ratCoin\":1234,\"brasas\":0," +
                "\"campEquipmentOwned\":[\"pata-ligera\"]," +
                "\"campEquipmentEquipped\":[\"pata-ligera\"]," +
                "\"campLevel\":2," +
                "\"cosmeticsOwned\":[\"rata-brasa\"]," +
                "\"cosmeticEquipped\":\"rata-brasa\"," +
                "\"missionActiveIds\":[\"caza-cripta\"]," +
                "\"missionActiveProgress\":[10]," +
                "\"missionOfferIds\":[\"exterminio\"," +
                "\"almas-sector\",\"caza-elites\"]," +
                "\"missionOfferGeneration\":3," +
                "\"missionsCompletedUnique\":[\"campana-calla\"]," +
                "\"missionsCompletedTotal\":3," +
                "\"runsPlayed\":9,\"runsWon\":2," +
                "\"bestRoomsCleared\":6,\"unlocks\":[]}";
            StringAssert.DoesNotContain("maraFreed", v4Json);
            StringAssert.DoesNotContain("selectedBodyId", v4Json);
            File.WriteAllText(_path, v4Json);

            ProfileData loaded = _service.Load();

            Assert.AreEqual(8, loaded.version);
            Assert.IsFalse(loaded.maraFreed,
                "Mara nace sin liberar al migrar.");
            Assert.AreEqual(BodyCatalog.RatId,
                loaded.selectedBodyId);
            Assert.AreEqual(1234, loaded.ratCoin);
            Assert.AreEqual(2, loaded.campLevel);
            Assert.AreEqual(new[] { "pata-ligera" },
                loaded.campEquipmentEquipped);
            Assert.AreEqual("rata-brasa",
                loaded.cosmeticEquipped);
            Assert.AreEqual(new[] { "general.elites" },
                loaded.missionActiveIds);
            Assert.AreEqual(new[] { 1 },
                loaded.missionActiveProgress);
            Assert.AreEqual(3, loaded.missionOfferGeneration);
            Assert.AreEqual(3, loaded.missionsCompletedTotal);
            Assert.AreEqual(9, loaded.runsPlayed);
            Assert.AreEqual(2, loaded.runsWon);
            Assert.AreEqual(6, loaded.bestRoomsCleared);

            // Al guardar ya es v5 con los campos nuevos, y la
            // recarga conserva todo.
            Assert.IsTrue(_service.Save(loaded));
            string saved = File.ReadAllText(_path);
            StringAssert.Contains("\"version\":8", saved);
            StringAssert.Contains("\"maraFreed\":false", saved);
            StringAssert.Contains(
                "\"selectedBodyId\":\"rata\"", saved);
            ProfileData reloaded =
                new ProfileSaveService(_path).Load();
            Assert.AreEqual(1234, reloaded.ratCoin);
            Assert.IsFalse(reloaded.maraFreed);
            Assert.AreEqual(BodyCatalog.RatId,
                reloaded.selectedBodyId);
            Assert.AreEqual(new[] { "general.elites" },
                reloaded.missionActiveIds);
        }
    }
}
