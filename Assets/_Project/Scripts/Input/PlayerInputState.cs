using BulletCrypt.Core;

namespace BulletCrypt.Input
{
    /// <summary>
    /// Estado de entrada de un frame, común a PC y táctil. Lo produce un
    /// proveedor (PcInputProvider / TouchInputState) y lo consume el jugador
    /// a través de RoomController, que resuelve el apuntado final.
    /// </summary>
    public struct PlayerInputState
    {
        /// <summary>Dirección de movimiento deseada, magnitud 0..1 (sin normalizar si es parcial).</summary>
        public Float2 Move;

        /// <summary>Dirección de apuntado pedida (ratón en PC). Sin uso si UseAutoAim.</summary>
        public Float2 AimDirection;

        /// <summary>True si AimDirection es válida este frame.</summary>
        public bool HasAim;

        /// <summary>True en táctil: RoomController apunta al enemigo visible más cercano.</summary>
        public bool UseAutoAim;

        public bool FireHeld;
        public bool DodgePressed;
        public bool AbilityPressed;
        public bool SwapPressed;

        /// <summary>USAR del Anillo (F en PC, botón USAR táctil): reclama sello/tienda/cofre/descanso/secreto cercano.</summary>
        public bool InteractPressed;

        /// <summary>Índice del balance a empuñar (teclas 1/2/3 en PC,
        /// CAMBIAR táctil) o -1. Solo surte efecto si ese arma está en
        /// uno de los 2 huecos; una conocida sustituida se ignora.</summary>
        public int EquipIndex;

        public static PlayerInputState Empty => new PlayerInputState
        {
            Move = new Float2(0f, 0f),
            AimDirection = new Float2(1f, 0f),
            HasAim = false,
            UseAutoAim = false,
            EquipIndex = -1,
        };
    }
}
