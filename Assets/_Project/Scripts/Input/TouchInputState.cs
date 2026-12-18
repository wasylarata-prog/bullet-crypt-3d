using BulletCrypt.Core;

namespace BulletCrypt.Input
{
    /// <summary>
    /// Estado táctil compartido y mutable: lo escribe el HUD (joystick y
    /// botones) y lo consume RoomController una vez por frame con Consume().
    /// Los flags de un toque (esquiva/habilidad/cambiar/equipar) se limpian
    /// al consumir. El botón CAMBIAR no usa SwapPressed: pide equipar la
    /// otra arma en hueco (PendingEquipIndex); solo alterna entre los
    /// 2 huecos, nunca llega a una conocida sustituida.
    /// </summary>
    public sealed class TouchInputState
    {
        /// <summary>Vector del joystick, magnitud 0..1. Lo fija el HUD mientras se arrastra.</summary>
        public Float2 Move;

        /// <summary>Botón DISPARO mantenido.</summary>
        public bool FireHeld;

        // Flags de un toque: el HUD los pone a true al pulsar; Consume los limpia.
        public bool DodgePressed;
        public bool AbilityPressed;
        public bool SwapPressed;
        public bool InteractPressed;

        /// <summary>
        /// Índice de arma a equipar pedido por CAMBIAR (la del otro
        /// hueco), o -1 si ninguno. Consume lo pasa a EquipIndex y el
        /// Core solo lo acepta si sigue en un hueco.
        /// </summary>
        public int PendingEquipIndex = -1;

        /// <summary>True desde el primer toque detectado (muestra los controles táctiles).</summary>
        public bool Active;

        /// <summary>Hay algún flag de un toque pendiente de consumir.</summary>
        public bool HasPendingPress =>
            DodgePressed || AbilityPressed || SwapPressed || InteractPressed || PendingEquipIndex >= 0;

        public void PressDodge() => DodgePressed = true;
        public void PressAbility() => AbilityPressed = true;
        public void PressSwap() => SwapPressed = true;
        public void PressInteract() => InteractPressed = true;

        /// <summary>Pide equipar el arma de ese índice en el próximo Consume.</summary>
        public void PressEquip(int weaponIndex)
        {
            if (weaponIndex >= 0)
                PendingEquipIndex = weaponIndex;
        }

        /// <summary>
        /// Descarta los flags de un toque sin ejecutarlos (p. ej. pulsados
        /// durante la pausa: no deben dispararse al reanudar).
        /// </summary>
        public void ClearPendingPresses()
        {
            DodgePressed = false;
            AbilityPressed = false;
            SwapPressed = false;
            InteractPressed = false;
            PendingEquipIndex = -1;
        }

        /// <summary>
        /// Devuelve el estado del frame con autoapuntado y limpia los flags
        /// de un toque. Move y FireHeld se conservan (son estados mantenidos).
        /// </summary>
        public PlayerInputState Consume()
        {
            var state = new PlayerInputState
            {
                Move = Move,
                AimDirection = new Float2(1f, 0f),
                HasAim = false,
                UseAutoAim = true,
                FireHeld = FireHeld,
                DodgePressed = DodgePressed,
                AbilityPressed = AbilityPressed,
                SwapPressed = SwapPressed,
                InteractPressed = InteractPressed,
                EquipIndex = PendingEquipIndex,
            };
            ClearPendingPresses();
            return state;
        }

        /// <summary>Resetea todo (p. ej. al reiniciar la partida).</summary>
        public void Reset()
        {
            Move = new Float2(0f, 0f);
            FireHeld = false;
            ClearPendingPresses();
        }
    }
}
