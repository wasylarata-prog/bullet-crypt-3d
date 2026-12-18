using System;
using BulletCrypt.Core;
using UnityEngine;

namespace BulletCrypt.Input
{
    /// <summary>
    /// Entrada PC con Legacy Input: WASD/flechas, ratón para apuntar,
    /// clic izquierdo disparar, Shift/Espacio esquiva, E o clic derecho
    /// habilidad, Q cambiar de hueco, 1/2/3 empuñar el arma de ese
    /// índice si está en un hueco, F usar (Anillo).
    /// Ojo: dentro de este namespace hay que cualificar UnityEngine.Input.
    /// </summary>
    public sealed class PcInputProvider
    {
        private readonly Func<KeyCode, bool> _getKeyDown;

        /// <summary>
        /// La fuente de teclas es inyectable para poder testear el
        /// cableado real (p. ej. F = USAR) en EditMode, donde no hay
        /// teclado físico; en partida es UnityEngine.Input.GetKeyDown.
        /// </summary>
        public PcInputProvider(Func<KeyCode, bool> getKeyDown = null)
        {
            _getKeyDown = getKeyDown ?? UnityEngine.Input.GetKeyDown;
        }

        public PlayerInputState Read(Vector2 playerWorldPos, Camera cam)
        {
            var state = PlayerInputState.Empty;

            float moveX = UnityEngine.Input.GetAxisRaw("Horizontal");
            float moveY = UnityEngine.Input.GetAxisRaw("Vertical");
            var move = new Float2(moveX, moveY);
            if (move.Length > 1f)
                move = move.Normalized;
            state.Move = move;

            // Apuntado: posición del ratón en mundo menos posición del jugador.
            state.HasAim = true;
            state.UseAutoAim = false;
            state.AimDirection = new Float2(1f, 0f);
            if (cam != null)
            {
                Vector3 mouseWorld = cam.ScreenToWorldPoint(UnityEngine.Input.mousePosition);
                var aim = new Float2(mouseWorld.x - playerWorldPos.x, mouseWorld.y - playerWorldPos.y);
                if (aim.Length > 0.001f)
                    state.AimDirection = aim.Normalized;
            }

            state.FireHeld = UnityEngine.Input.GetMouseButton(0);
            state.DodgePressed =
                _getKeyDown(KeyCode.LeftShift) ||
                _getKeyDown(KeyCode.RightShift) ||
                _getKeyDown(KeyCode.Space);
            state.AbilityPressed =
                _getKeyDown(KeyCode.E) ||
                UnityEngine.Input.GetMouseButtonDown(1);
            state.SwapPressed = _getKeyDown(KeyCode.Q);
            state.InteractPressed = _getKeyDown(KeyCode.F);

            state.EquipIndex = -1;
            if (_getKeyDown(KeyCode.Alpha1))
                state.EquipIndex = 0;
            else if (_getKeyDown(KeyCode.Alpha2))
                state.EquipIndex = 1;
            else if (_getKeyDown(KeyCode.Alpha3))
                state.EquipIndex = 2;

            return state;
        }
    }
}
