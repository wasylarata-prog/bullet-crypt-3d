using System;
using System.IO;
using BulletCrypt.Core;
using UnityEngine;

namespace BulletCrypt.Gameplay
{
    /// <summary>
    /// Guardado del perfil en JSON versionado con escritura atómica:
    /// se escribe <c>.tmp</c>, el archivo anterior pasa a <c>.bak</c> y el
    /// temporal se renombra a su sitio. Un crash a mitad deja el guardado
    /// viejo, el nuevo o (entre los dos renames) solo el <c>.bak</c>, que
    /// <see cref="Load"/> prueba a continuación. Nunca se escribe en sitio.
    ///
    /// Comportamiento ante versión futura: si el archivo principal o el
    /// .bak fue escrito por una build más nueva, <see cref="Load"/>
    /// devuelve un perfil nuevo en memoria y <see cref="Save"/> se niega
    /// a sobrescribir nada. <see cref="Save"/> comprueba la versión en
    /// disco (principal y .bak) por sí mismo antes de escribir, sin
    /// depender de que <see cref="Load"/> se hubiera llamado antes en la
    /// misma instancia: una build vieja no debe destruir el progreso de
    /// una nueva. El juego sigue jugable; el progreso de esa sesión
    /// simplemente no se guarda.
    ///
    /// Rotación del .bak: solo se promueve a .bak un principal que parsea
    /// como perfil válido. Si el principal está corrupto, se descarta sin
    /// tocar el .bak anterior (bueno o no): degradar un .bak bueno con
    /// basura dejaría el crash entre renames sin nada que recuperar.
    /// </summary>
    public sealed class ProfileSaveService
    {
        private enum FileState
        {
            Missing,
            Valid,
            Corrupt,
            FutureVersion,
        }

        private readonly string _filePath;
        private bool _futureVersionBlocked;

        /// <summary>Perfil en <c>Application.persistentDataPath</c>.</summary>
        public ProfileSaveService()
            : this(Path.Combine(Application.persistentDataPath, "profile.json"))
        {
        }

        /// <summary>Ruta inyectable para tests.</summary>
        public ProfileSaveService(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException(
                    "La ruta del perfil no puede estar vacía.", nameof(filePath));
            _filePath = filePath;
        }

        public string FilePath => _filePath;

        /// <summary>
        /// True cuando el último <see cref="Load"/> o <see cref="Save"/>
        /// encontró en disco un guardado de una versión futura. Es solo
        /// informativo: <see cref="Save"/> vuelve a comprobar el disco en
        /// cada llamada, así que el bloqueo se levanta solo si el archivo
        /// futuro desaparece.
        /// </summary>
        public bool SaveBlockedByFutureVersion => _futureVersionBlocked;

        /// <summary>
        /// Carga el perfil: nuevo si no existe ninguno; si el principal
        /// está corrupto o truncado, cae al .bak; si ambos fallan, perfil
        /// nuevo sin excepción. Un archivo de versión futura no se
        /// interpreta ni se toca: perfil nuevo en memoria y bloqueo de
        /// guardado. Lo cargado se migra a la versión actual y se sanea
        /// (Rat Coin guardado nunca negativo).
        /// </summary>
        public ProfileData Load()
        {
            ProfileData profile;
            FileState mainState = InspectFile(_filePath, out profile);
            if (mainState == FileState.Valid)
            {
                _futureVersionBlocked = false;
                return profile;
            }
            if (mainState == FileState.FutureVersion)
            {
                _futureVersionBlocked = true;
                return ProfileData.New();
            }

            FileState bakState = InspectFile(_filePath + ".bak", out profile);
            if (bakState == FileState.Valid)
            {
                _futureVersionBlocked = false;
                return profile;
            }
            _futureVersionBlocked = bakState == FileState.FutureVersion;
            return ProfileData.New();
        }

        /// <summary>
        /// Guarda de forma atómica (temp + .bak + rename), migrando
        /// el objeto a la versión actual antes de sellarla (un v6 en
        /// memoria no se sella con defaults de tipo; un objeto de
        /// versión futura devuelve false sin tocar disco) y saneando. Antes de escribir
        /// comprueba en disco el principal y el .bak: si alguno es de
        /// una versión futura, devuelve false sin tocar ningún archivo
        /// ni crear el temporal. El principal anterior solo pasa a .bak
        /// si parsea como perfil válido; si está corrupto se descarta y
        /// el .bak anterior se conserva tal cual. Devuelve true si el
        /// perfil quedó en disco.
        /// </summary>
        public bool Save(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));

            ProfileData ignored;
            FileState mainState = InspectFile(_filePath, out ignored);
            FileState bakState = InspectFile(_filePath + ".bak", out ignored);
            _futureVersionBlocked =
                mainState == FileState.FutureVersion ||
                bakState == FileState.FutureVersion;
            if (_futureVersionBlocked)
                return false;

            // Migrar antes de sellar: un objeto v6 (o anterior)
            // en memoria que nunca pasó por Load trae los campos
            // v7 a default de tipo (holdToFire false, volúmenes
            // 0); sellarlo tal cual apagaría el disparo y
            // enmudecería el juego. Un objeto de versión futura
            // o inválida no se sella ni se pisa: false.
            string migrateError;
            if (!ProfileData.TryMigrateToCurrent(
                    profile, out migrateError))
                return false;
            profile.Sanitize();
            string json = JsonUtility.ToJson(profile);

            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string tmpPath = _filePath + ".tmp";
            string bakPath = _filePath + ".bak";
            using (var stream = new FileStream(
                       tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                // Flush a disco: sin esto un corte de luz puede dejar el
                // temporal truncado aunque el rename ya haya ocurrido.
                stream.Flush(flushToDisk: true);
            }

            if (mainState == FileState.Valid)
            {
                if (File.Exists(bakPath))
                    File.Delete(bakPath);
                File.Move(_filePath, bakPath);
            }
            else if (mainState == FileState.Corrupt)
            {
                // No degradar el .bak: el principal corrupto se descarta
                // y el .bak anterior (si lo hay) queda intacto, así un
                // crash antes del rename del temporal aún recupera un
                // perfil válido. Sin .bak previo no se inventa ninguno.
                File.Delete(_filePath);
            }
            // Principal ausente: el .bak anterior también se conserva.
            File.Move(tmpPath, _filePath);
            return true;
        }

        /// <summary>
        /// Clasifica un archivo de perfil sin tocarlo: ausente, válido
        /// (ya migrado y saneado en <paramref name="profile"/>), corrupto
        /// o de una versión futura que esta build no debe interpretar.
        /// </summary>
        private static FileState InspectFile(string path, out ProfileData profile)
        {
            profile = null;
            if (!File.Exists(path))
                return FileState.Missing;

            ProfileData parsed;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                    return FileState.Corrupt;
                parsed = JsonUtility.FromJson<ProfileData>(json);
            }
            catch (Exception)
            {
                // Corrupto o truncado: el llamante prueba el .bak.
                return FileState.Corrupt;
            }

            if (parsed == null)
                return FileState.Corrupt;
            if (parsed.version > ProfileData.CurrentVersion)
                return FileState.FutureVersion;

            string error;
            if (!ProfileData.TryMigrateToCurrent(parsed, out error))
                return FileState.Corrupt;

            parsed.Sanitize();
            profile = parsed;
            return FileState.Valid;
        }
    }
}
