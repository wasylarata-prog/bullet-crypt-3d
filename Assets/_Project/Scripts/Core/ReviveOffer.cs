using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Oferta de revivir con anuncio simulado (fase 1 v0.4): al
    /// morir, si aún no se ofreció en esta partida, el juego ofrece
    /// revivir una sola vez con cuenta atrás. Aceptar revive en el
    /// sitio con <see cref="HealthFraction"/> de la vida máxima y
    /// conserva la bolsa íntegra; rechazar o dejar expirar cierra
    /// la muerte y aplica la pérdida de la mitad de la bolsa. Sin
    /// AdMob: la UI dice «simulado» y aceptar no ve ningún anuncio
    /// real todavía.
    ///
    /// Máquina pura: gameplay abre la oferta ANTES de cerrar la
    /// muerte en el estado (la partida sigue viva en el Core
    /// mientras la oferta está pendiente, con el mundo pausado) y
    /// solo llama a morir del todo si se rechaza/expira o si la
    /// oferta ya se usó en esta partida. Mutadores internos: se
    /// opera a través de los wrappers de <see cref="RingState"/>.
    /// </summary>
    public sealed class ReviveOffer
    {
        /// <summary>Segundos para decidir antes de que expire.</summary>
        public const float OfferSeconds = 10f;

        /// <summary>Fracción de vida máxima al revivir (50%).</summary>
        public const float HealthFraction = 0.5f;

        /// <summary>True mientras la oferta espera decisión.</summary>
        public bool Pending { get; private set; }

        /// <summary>True si ya se ofreció en esta partida (aceptada,
        /// rechazada o expirada): no se ofrece dos veces.</summary>
        public bool Offered { get; private set; }

        /// <summary>True si el jugador aceptó y revivió.</summary>
        public bool Revived { get; private set; }

        /// <summary>Segundos que quedan de cuenta atrás.</summary>
        public float SecondsRemaining { get; private set; }

        /// <summary>Abre la oferta si aún no se ofreció en esta
        /// partida. False si ya se ofreció o ya está pendiente.</summary>
        internal bool TryBegin()
        {
            if (Offered || Pending)
                return false;
            Offered = true;
            Pending = true;
            SecondsRemaining = OfferSeconds;
            return true;
        }

        /// <summary>Acepta el anuncio simulado y revive. False sin
        /// oferta pendiente (doble toque incluido).</summary>
        internal bool Accept()
        {
            if (!Pending)
                return false;
            Pending = false;
            SecondsRemaining = 0f;
            Revived = true;
            return true;
        }

        /// <summary>Rechaza la oferta: la muerte se cierra. False
        /// sin oferta pendiente.</summary>
        internal bool Decline()
        {
            if (!Pending)
                return false;
            Pending = false;
            SecondsRemaining = 0f;
            return true;
        }

        /// <summary>
        /// Avanza la cuenta atrás; devuelve true solo en el tick en
        /// que la oferta expira. Sin oferta pendiente no hace nada.
        /// </summary>
        internal bool Tick(float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) ||
                float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
                throw new ArgumentOutOfRangeException(
                    nameof(deltaSeconds),
                    "Delta must be a finite, non-negative frame time.");
            if (!Pending || deltaSeconds <= 0f)
                return false;
            SecondsRemaining -= deltaSeconds;
            if (SecondsRemaining > 0f)
                return false;
            SecondsRemaining = 0f;
            Pending = false;
            return true;
        }

        /// <summary>Bajada: marca la oferta como ya usada en
        /// un piso anterior (1 revivir por bajada, no por
        /// piso).</summary>
        internal void MarkUsed()
        {
            Offered = true;
            Revived = true;
            Pending = false;
            SecondsRemaining = 0f;
        }

        /// <summary>Cierra la oferta sin revivir (la partida terminó
        /// por otra vía con la oferta abierta).</summary>
        internal void Cancel()
        {
            Pending = false;
            SecondsRemaining = 0f;
        }
    }
}
