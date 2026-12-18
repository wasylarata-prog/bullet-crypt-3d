using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Reparto de escenas aprobado por Alvaro (2026-12-14):
    /// Bootstrap persistente (arranque/guardado/audio/ajustes,
    /// nunca se descarga), TituloCampamento, Bajada reutilizable
    /// (piso generado por semilla; NO una escena por sala ni por
    /// piso), CamaraCampana (centro del piso campana: Tollan y
    /// final) y UI aditiva (HUD/pausa/ajustes/resumen).
    ///
    /// Core puro, sin UnityEngine: el catálogo y la decisión de
    /// qué escena de contenido toca se prueban en EditMode sin
    /// cargar escenas. Entre escenas solo viajan datos
    /// (SceneRequest: semilla, piso, sellos, cuerpo), nunca
    /// referencias a objetos de otra escena.
    /// </summary>
    public enum ContentScene
    {
        TituloCampamento = 0,
        Bajada = 1,
        CamaraCampana = 2,
    }

    /// <summary>Datos que viajan entre escenas en cada
    /// transición. Es una foto de solo lectura del estado de la
    /// partida en el momento de cambiar de escena; la verdad
    /// sigue en RunController/perfil (Bootstrap).</summary>
    public readonly struct SceneRequest
    {
        public readonly ContentScene Target;
        public readonly ulong Seed;
        public readonly int FloorIndex;
        public readonly int SealsObtained;
        public readonly string BodyId;

        public SceneRequest(ContentScene target, ulong seed,
            int floorIndex, int sealsObtained, string bodyId)
        {
            Target = target;
            Seed = seed;
            FloorIndex = floorIndex;
            SealsObtained = sealsObtained;
            BodyId = bodyId ?? string.Empty;
        }
    }

    public static class SceneCatalog
    {
        public const string ScenesFolder =
            "Assets/_Project/Scenes";
        public const string BootstrapName = "Bootstrap";
        public const string TituloCampamentoName =
            "TituloCampamento";
        public const string BajadaName = "Bajada";
        public const string CamaraCampanaName = "CamaraCampana";
        public const string UiName = "UI";

        public const string BootstrapPath =
            ScenesFolder + "/" + BootstrapName + ".unity";
        public const string TituloCampamentoPath =
            ScenesFolder + "/" + TituloCampamentoName + ".unity";
        public const string BajadaPath =
            ScenesFolder + "/" + BajadaName + ".unity";
        public const string CamaraCampanaPath =
            ScenesFolder + "/" + CamaraCampanaName + ".unity";
        public const string UiPath =
            ScenesFolder + "/" + UiName + ".unity";

        /// <summary>Orden de Build Settings: Bootstrap primero
        /// (es la escena de arranque), luego contenido y UI.</summary>
        public static readonly string[] BuildScenePaths =
        {
            BootstrapPath,
            TituloCampamentoPath,
            BajadaPath,
            CamaraCampanaPath,
            UiPath,
        };

        public static string NameFor(ContentScene scene)
        {
            switch (scene)
            {
                case ContentScene.TituloCampamento:
                    return TituloCampamentoName;
                case ContentScene.Bajada:
                    return BajadaName;
                case ContentScene.CamaraCampana:
                    return CamaraCampanaName;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(scene), scene,
                        "Escena de contenido desconocida.");
            }
        }

        public static string PathFor(ContentScene scene)
        {
            return ScenesFolder + "/" + NameFor(scene) + ".unity";
        }

        /// <summary>Rol que el SceneMarker de cada escena
        /// guardada debe declarar; la validación fail-closed de
        /// build lo exige tal cual en disco.</summary>
        public static string RoleForPath(string scenePath)
        {
            switch (scenePath)
            {
                case BootstrapPath: return BootstrapName;
                case TituloCampamentoPath:
                    return TituloCampamentoName;
                case BajadaPath: return BajadaName;
                case CamaraCampanaPath: return CamaraCampanaName;
                case UiPath: return UiName;
                default: return null;
            }
        }
    }

    public static class SceneFlow
    {
        /// <summary>
        /// Qué escena de contenido corresponde al estado actual.
        /// Campamento (sin partida) = TituloCampamento. En
        /// partida = Bajada, salvo dentro del área centro del
        /// piso campana (IsBellChamber) = CamaraCampana. Muerte
        /// y victoria NO cambian de escena por sí solas: el
        /// resumen (UI aditiva) se lee sobre la escena donde
        /// terminó la partida y el cambio llega al volver al
        /// campamento (inCamp vuelve a ser true).
        /// </summary>
        public static ContentScene Decide(bool inCamp,
            bool inBellCenter)
        {
            if (inCamp)
                return ContentScene.TituloCampamento;
            return inBellCenter
                ? ContentScene.CamaraCampana
                : ContentScene.Bajada;
        }
    }
}
