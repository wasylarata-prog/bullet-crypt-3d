using System;

namespace BulletCrypt.Core
{
    /// <summary>Estado visible de un capítulo en el selector
    /// Archivo (spec 12/12 + arte 8/8): forma + texto, nunca
    /// solo color.</summary>
    public enum ChapterViewState
    {
        Completed,
        Current,
        Unlocked,
        Locked,
    }

    /// <summary>
    /// Modelo puro del selector de capítulos Archivo: todo se
    /// deriva del perfil vivo (reliquias ganadas), sin datos
    /// quemados en arte. Nombres de diseño y descripciones
    /// cortas ES/EN por capítulo; jefe/reliquia/poder salen de
    /// StoryChapters.
    /// </summary>
    public static class ChapterSelectorModel
    {
        private static readonly string[] DesignEs =
        {
            "Forja", "Catacumbas", "Archivo",
            "Jardín de Ceniza", "Taller",
            "Acueducto Ahogado", "Bazar Sepultado",
            "Salina de Lágrimas", "Observatorio Hundido",
            "Nevera de la Ciudad",
            "Teatro Hundido", "Termas de Vapor",
            "Astillero Seco", "Colmenar de Cera",
            "Mina de Carbón Vivo",
        };

        private static readonly string[] DesignEn =
        {
            "Forge", "Catacombs", "Archive",
            "Ash Garden", "Workshop",
            "Drowned Aqueduct", "Buried Bazaar",
            "Salt Flat of Tears", "Sunken Observatory",
            "City Cold Room",
            "Sunken Theatre", "Steam Baths",
            "Dry Dock", "Wax Hive",
            "Living Coal Mine",
        };

        private static readonly string[] DescEs =
        {
            "El yunque aún respira bajo la escoria. Ocho salas de brasa hasta la Bestia.",
            "Entre nichos de hueso arde la vela que nadie apagó. Ocho salas de ceniza hasta el nido de la Sierpe.",
            "Páginas sin lector y tinta que escucha. Ocho salas de silencio hasta el Escriba.",
            "Flores de ceniza que no se marchitan. Ocho salas de espinas hasta la Madre.",
            "Cuatro manos golpean el mismo yunque. Ocho salas de hierro hasta el Capataz.",
            "El agua subió y nunca bajó. Ocho salas ahogadas hasta la Compuerta.",
            "Todo tiene precio, menos una moneda. Ocho salas de puestos hasta el Tasador.",
            "Sal de lágrimas en cada pared. Ocho salas blancas hasta la Viuda.",
            "Un ojo de cristal mira el fondo del mar. Ocho salas de lente hasta el Vigía.",
            "Frío que conserva hasta los nombres. Ocho salas de escarcha hasta el Carnicero.",
            "La función sigue sin público. Ocho salas de telón hasta el Apuntador.",
            "Vapor que huele a cobre y a sueño. Ocho salas de niebla hasta la Matrona.",
            "Barcos que nunca tocaron el agua. Ocho salas de madera seca hasta el Capitán.",
            "Cera tibia y zumbido constante. Ocho salas de panal hasta la Reina.",
            "Carbón que late como un corazón. Ocho salas de veta hasta la Madre final.",
        };

        private static readonly string[] DescEn =
        {
            "The anvil still breathes under the slag. Eight rooms of ember to the Beast.",
            "Among bone niches burns the candle nobody put out. Eight rooms of ash to the Serpent's nest.",
            "Pages with no reader and ink that listens. Eight rooms of silence to the Scribe.",
            "Ash flowers that never wither. Eight rooms of thorns to the Mother.",
            "Four hands strike the same anvil. Eight rooms of iron to the Foreman.",
            "The water rose and never fell. Eight drowned rooms to the Floodgate.",
            "Everything has a price, except one coin. Eight rooms of stalls to the Appraiser.",
            "Salt of tears on every wall. Eight white rooms to the Widow.",
            "A crystal eye watches the sea floor. Eight rooms of lens to the Watcher.",
            "Cold that preserves even names. Eight rooms of frost to the Butcher.",
            "The show goes on with no audience. Eight rooms of curtain to the Prompter.",
            "Steam that smells of copper and sleep. Eight rooms of fog to the Matron.",
            "Ships that never touched water. Eight rooms of dry wood to the Captain.",
            "Warm wax and a constant hum. Eight rooms of honeycomb to the Queen.",
            "Coal that beats like a heart. Eight rooms of vein to the final Mother.",
        };

        public static string DesignName(int chapterNumber, bool english) =>
            english ? DesignEn[chapterNumber - 1]
                    : DesignEs[chapterNumber - 1];

        public static string Description(int chapterNumber, bool english) =>
            english ? DescEn[chapterNumber - 1]
                    : DescEs[chapterNumber - 1];

        public static ChapterViewState StateOf(ProfileData profile,
            StoryChapterDef chapter)
        {
            if (StoryChapters.HasRelic(profile, chapter))
                return ChapterViewState.Completed;
            if (!StoryChapters.IsUnlocked(profile, chapter))
                return ChapterViewState.Locked;
            StoryChapterDef next = StoryChapters.NextChapter(profile);
            return next != null && next.Number == chapter.Number
                ? ChapterViewState.Current
                : ChapterViewState.Unlocked;
        }

        /// <summary>Capítulos completados del acto (0..5).</summary>
        public static int ActCompleted(ProfileData profile, int act)
        {
            int count = 0;
            foreach (StoryChapterDef chapter in StoryChapters.All)
                if (chapter.Act == act &&
                    StoryChapters.HasRelic(profile, chapter))
                    count++;
            return count;
        }

        /// <summary>Acto bloqueado si su primer capítulo lo está.</summary>
        public static bool ActLocked(ProfileData profile, int act) =>
            !StoryChapters.IsUnlocked(profile,
                StoryChapters.All[(act - 1) * 5]);

        public static bool CanDescend(ProfileData profile,
            StoryChapterDef chapter) =>
            StoryChapters.IsUnlocked(profile, chapter);

        public static string StateText(ChapterViewState state,
            bool english)
        {
            switch (state)
            {
                case ChapterViewState.Completed:
                    return english ? "COMPLETED" : "COMPLETADO";
                case ChapterViewState.Current:
                    return english ? "CURRENT" : "ACTUAL";
                case ChapterViewState.Locked:
                    return english ? "LOCKED" : "BLOQUEADO";
                default:
                    return english ? "UNLOCKED" : "DESBLOQUEADO";
            }
        }
    }
}
