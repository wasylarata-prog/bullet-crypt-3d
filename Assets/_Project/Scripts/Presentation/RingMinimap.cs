using System.Collections.Generic;
using BulletCrypt.Core;

namespace BulletCrypt.Presentation
{
    /// <summary>Marca del minimapa (letra + color, nunca solo color).</summary>
    public enum MinimapMarkKind
    {
        Seal,
        Shop,
        Chest,
        Rest,
        Secret,
        CenterDoor,
    }

    /// <summary>Celda de área del minimapa con su niebla.</summary>
    public struct MinimapCell
    {
        public int AreaId;
        public RingAreaKind Kind;
        public RingSector Sector;
        public bool HasSector;
        public bool Discovered;
        public bool Cleared;
        /// <summary>Corona: silueta visible pero sala aún
        /// no visitada (mapa acorde, sin delatar secreto).</summary>
        public bool Dimmed;
        public UiRect Rect;
    }

    /// <summary>Marca puntual del minimapa.</summary>
    public struct MinimapMark
    {
        public MinimapMarkKind Kind;
        public UiRect Rect;
        /// <summary>Ya reclamada (sello/cofre/descanso/secreto):
        /// se atenúa, no desaparece, para recordar el sitio.</summary>
        public bool Dimmed;
        public string Letter;
    }

    /// <summary>
    /// Modelo puro del minimapa de rectángulos del Anillo (B6,
    /// Task 5): proyecta los rectángulos del mapa al panel con
    /// escala uniforme, aplica la niebla del estado y decide las
    /// marcas. Centro y puerta central siempre visibles;
    /// sello/servicios solo tras descubrir su sector; secreto
    /// marcado al romper el muro aunque su alcoba siga con niebla
    /// hasta entrar. Las celdas sin descubrir se pintan del color
    /// exacto del panel (HudController), así su silueta no delata
    /// cámaras ni alcobas secretas. Sin UnityEngine: el HUD solo
    /// pinta esto.
    /// </summary>
    public sealed class RingMinimapModel
    {
        public List<MinimapCell> Cells { get; } =
            new List<MinimapCell>();
        public List<MinimapMark> Marks { get; } =
            new List<MinimapMark>();
        public UiRect PlayerRect { get; private set; }
        /// <summary>Centro de la cámara central en el panel: de ahí
        /// sale la onda visual del tañido.</summary>
        public UiRect CenterRect { get; private set; }

        private const float PanelPadding = 10f;
        private const float MarkSize = 24f;
        private const float PlayerSize = 13f;

        public static RingMinimapModel Build(RingState state,
            Float2 playerPosition, float panelWidth, float panelHeight)
        {
            var model = new RingMinimapModel();
            if (state == null)
                return model;
            RingMap map = state.Map;
            FloatRect bounds = map.WorldBounds;
            float scaleX = (panelWidth - PanelPadding * 2f) / bounds.Width;
            float scaleY = (panelHeight - PanelPadding * 2f) / bounds.Height;
            float scale = scaleX < scaleY ? scaleX : scaleY;
            float drawnWidth = bounds.Width * scale;
            float drawnHeight = bounds.Height * scale;

            UiRect Project(FloatRect rect)
            {
                float centerX = -drawnWidth * 0.5f +
                    (rect.Center.X - bounds.MinX) * scale;
                float centerY = -drawnHeight * 0.5f +
                    (rect.Center.Y - bounds.MinY) * scale;
                return new UiRect(centerX, centerY,
                    rect.Width * scale, rect.Height * scale);
            }

            UiRect ProjectPoint(Float2 point, float size)
            {
                float x = -drawnWidth * 0.5f +
                    (point.X - bounds.MinX) * scale;
                float y = -drawnHeight * 0.5f +
                    (point.Y - bounds.MinY) * scale;
                float halfW = panelWidth * 0.5f - size * 0.5f;
                float halfH = panelHeight * 0.5f - size * 0.5f;
                if (x < -halfW) x = -halfW;
                if (x > halfW) x = halfW;
                if (y < -halfH) y = -halfH;
                if (y > halfH) y = halfH;
                return new UiRect(x, y, size, size);
            }

            foreach (RingArea area in map.Areas)
            {
                bool hasSector = area.Kind == RingAreaKind.Chamber;
                model.Cells.Add(new MinimapCell
                {
                    AreaId = area.Id,
                    Kind = area.Kind,
                    HasSector = hasSector,
                    Sector = hasSector
                        ? map.Chambers[area.ChamberId].Sector
                        : default(RingSector),
                    Discovered = area.Kind == RingAreaKind.Center ||
                                 state.IsAreaDiscovered(area.Id) ||
                                 (map.IsCorona &&
                                  area.Kind != RingAreaKind.Secret),
                    Dimmed = map.IsCorona &&
                             area.Kind != RingAreaKind.Center &&
                             area.Kind != RingAreaKind.Secret &&
                             !state.IsAreaDiscovered(area.Id),
                    Cleared = hasSector &&
                              state.IsChamberCleared(area.ChamberId),
                    Rect = Project(area.Rect),
                });
                if (area.Kind == RingAreaKind.Center)
                    model.CenterRect = Project(area.Rect);
            }

            // Puerta central: marcada siempre (B6).
            RingDoor centerDoor = map.Doors[map.CenterDoorId];
            model.Marks.Add(new MinimapMark
            {
                Kind = MinimapMarkKind.CenterDoor,
                Rect = ProjectPoint(centerDoor.Center, MarkSize),
                Dimmed = state.CenterDoorOpened,
                Letter = "P",
            });

            foreach (RingChamber chamber in map.Chambers)
            {
                if (!state.IsChamberDiscovered(chamber.Id))
                    continue;
                MinimapMarkKind kind;
                string letter;
                bool dimmed;
                switch (chamber.Role)
                {
                    case RingRole.Seal:
                        kind = MinimapMarkKind.Seal;
                        letter = "S";
                        dimmed = state.IsSealClaimed(chamber.Id);
                        break;
                    case RingRole.Shop:
                        kind = MinimapMarkKind.Shop;
                        letter = "T";
                        dimmed = false; // la tienda sigue abierta
                        break;
                    case RingRole.Chest:
                        kind = MinimapMarkKind.Chest;
                        letter = "C";
                        dimmed = state.IsServiceClaimed(chamber.Id);
                        break;
                    default:
                        kind = MinimapMarkKind.Rest;
                        letter = "D";
                        dimmed = state.IsServiceClaimed(chamber.Id);
                        break;
                }
                model.Marks.Add(new MinimapMark
                {
                    Kind = kind,
                    Rect = ProjectPoint(chamber.InteractablePoint, MarkSize),
                    Dimmed = dimmed,
                    Letter = letter,
                });
            }

            foreach (RingSecretSocket socket in map.Secrets)
            {
                if (!state.IsSecretDiscovered(socket.Id))
                    continue;
                model.Marks.Add(new MinimapMark
                {
                    Kind = MinimapMarkKind.Secret,
                    Rect = ProjectPoint(socket.AlcoveRect.Center, MarkSize),
                    Dimmed = state.IsSecretRewardClaimed(socket.Id),
                    Letter = "?",
                });
            }

            model.PlayerRect = ProjectPoint(playerPosition, PlayerSize);
            return model;
        }

        /// <summary>Rectángulo del jugador sin reconstruir el
        /// modelo entero cada frame (misma proyección que Build).</summary>
        public static UiRect PlayerRectFor(RingMap map,
            Float2 playerPosition, float panelWidth, float panelHeight)
        {
            if (map == null)
                return new UiRect(0f, 0f, PlayerSize, PlayerSize);
            FloatRect bounds = map.WorldBounds;
            float scaleX = (panelWidth - PanelPadding * 2f) / bounds.Width;
            float scaleY = (panelHeight - PanelPadding * 2f) / bounds.Height;
            float scale = scaleX < scaleY ? scaleX : scaleY;
            float x = -bounds.Width * scale * 0.5f +
                (playerPosition.X - bounds.MinX) * scale;
            float y = -bounds.Height * scale * 0.5f +
                (playerPosition.Y - bounds.MinY) * scale;
            float halfW = panelWidth * 0.5f - PlayerSize * 0.5f;
            float halfH = panelHeight * 0.5f - PlayerSize * 0.5f;
            if (x < -halfW) x = -halfW;
            if (x > halfW) x = halfW;
            if (y < -halfH) y = -halfH;
            if (y > halfH) y = halfH;
            return new UiRect(x, y, PlayerSize, PlayerSize);
        }
    }
}
