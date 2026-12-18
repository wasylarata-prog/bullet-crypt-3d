using System;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Transacciones de progreso permanente idempotentes
    /// (Bloque 1 v0.6): pago de contrato, liberación de alma,
    /// desbloqueos, paso de sello y frases vistas.
    ///
    /// Contrato de doble cierre para los Bloques 2-4: mutar con
    /// estas operaciones y guardar el perfil
    /// <b>inmediatamente después, antes de anunciar</b> la
    /// recompensa. Cerrar la app antes del guardado = el evento
    /// no ocurrió en disco y puede repetirse sin pérdida;
    /// cerrar después = ya persistió y repetir la misma
    /// transacción tras recargar es no-op (devuelve false sin
    /// pagar, cobrar ni duplicar). Si el guardado falla
    /// (versión futura/IO), no anunciar como permanente.
    ///
    /// Cada operación sanea primero, así un perfil recién
    /// cargado o construido a mano entra siempre válido, y
    /// devuelve true solo si cambió el perfil.
    ///
    /// <b>Regla de eventos compuestos</b> (corrección revisión
    /// Bloque 1): cuando un evento toca varias operaciones
    /// (pago + retiro de activo + marca de única, alma +
    /// cuerpo + servicio…), se aplican <b>todas</b> sobre el
    /// mismo objeto sin condicionar unas al bool de otras
    /// —un false de «ya pagado» no debe saltarse el retiro
    /// pendiente—, se guarda <b>una sola vez</b> y se anuncia
    /// <b>después</b> del guardado. El bool devuelto es solo
    /// informativo (hubo cambio); nunca es la puerta de las
    /// demás operaciones ni del anuncio. Así, cerrar entre
    /// operaciones (o repetir el evento entero tras recargar)
    /// ni duplica ni pierde: el replay completa lo que falte
    /// y lo ya hecho es no-op.
    /// </summary>
    public static class ProfileProgress
    {
        /// <summary>
        /// Acredita el pago instantáneo de un contrato a Rat
        /// Coin guardado una sola vez por aceptación.
        /// <paramref name="paymentId"/> debe ser único por
        /// aceptación (p. ej. contrato + generación de oferta),
        /// no por contrato: un repetible debe poder pagar en
        /// bajadas distintas. Para completar un contrato usa
        /// <see cref="TryCompleteContractPayment"/> (pago +
        /// retiro + marca en la misma operación compuesta);
        /// este crédito suelto queda para pagos sin contrato
        /// que retirar (p. ej. recompensa reliquia-o-monedas
        /// del Bloque 4, con su propio id en el mismo libro).
        /// </summary>
        public static bool TryCreditContractPayment(
            ProfileData profile, string paymentId, int amount)
        {
            RequireProfile(profile);
            if (string.IsNullOrEmpty(paymentId))
                throw new ArgumentException(
                    "Id de pago vacío.", nameof(paymentId));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Pago de contrato no positivo.");
            profile.Sanitize();
            if (Array.IndexOf(profile.paidContractPaymentIds,
                    paymentId) >= 0)
                return false;
            profile.paidContractPaymentIds = ProfileData.AppendId(
                profile.paidContractPaymentIds, paymentId);
            profile.AddRatCoin(amount);
            return true;
        }

        /// <summary>
        /// Completa un contrato como evento compuesto: acredita
        /// el pago una sola vez por aceptación, retira el
        /// contrato de activos (y de aparcados, para que no
        /// resucite) y marca la única / suma
        /// <c>missionsCompletedTotal</c>, todo en el mismo
        /// objeto para un único guardado posterior. Todas las
        /// operaciones se aplican siempre, sin condicionar el
        /// retiro a que el pago sea nuevo: si un cierre entre
        /// operaciones dejó el pago en disco con el contrato
        /// aún activo, repetir este método tras recargar
        /// completa el retiro sin repagar; repetirlo ya
        /// completo es no-op total. Devuelve true si cambió
        /// algo (pago nuevo o retiro/marca pendientes).
        /// Nunca llamar con un <paramref name="paymentId"/>
        /// viejo para una aceptación nueva del mismo contrato:
        /// el id identifica la aceptación que se retira.
        /// </summary>
        public static bool TryCompleteContractPayment(
            ProfileData profile, string paymentId,
            string contractId, int amount)
        {
            RequireProfile(profile);
            RequireId(contractId, nameof(contractId));
            if (string.IsNullOrEmpty(paymentId))
                throw new ArgumentException(
                    "Id de pago vacío.", nameof(paymentId));
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Pago de contrato no positivo.");
            contractId = MissionCatalog.MapLegacyId(contractId)
                         ?? contractId;
            profile.Sanitize();

            bool changed = false;
            bool alreadyPaid = Array.IndexOf(
                profile.paidContractPaymentIds, paymentId) >= 0;
            bool wasActive = Array.IndexOf(
                    profile.missionActiveIds, contractId) >= 0 ||
                Array.IndexOf(
                    profile.missionParkedIds, contractId) >= 0;
            if (!alreadyPaid)
            {
                profile.paidContractPaymentIds =
                    ProfileData.AppendId(
                        profile.paidContractPaymentIds, paymentId);
                profile.AddRatCoin(amount);
                profile.missionsCompletedTotal++;
                changed = true;
            }
            else if (wasActive)
            {
                // Cierre entre ops: el pago persistió pero el
                // total no llegó a sumarse en ese guardado.
                profile.missionsCompletedTotal++;
                changed = true;
            }

            if (RemoveMission(profile, contractId))
                changed = true;
            // La aceptación pagada se retira: la próxima
            // aceptación del mismo contrato tendrá otro id.
            if (!string.IsNullOrEmpty(
                    profile.missionActiveAcceptanceId) &&
                paymentId.EndsWith("#" +
                    profile.missionActiveAcceptanceId))
            {
                profile.missionActiveAcceptanceId =
                    string.Empty;
                changed = true;
            }

            MissionDef def = MissionCatalog.Find(contractId);
            if (def != null && !def.Repeatable &&
                Array.IndexOf(profile.missionsCompletedUnique,
                    contractId) < 0)
            {
                profile.missionsCompletedUnique =
                    ProfileData.AppendId(
                        profile.missionsCompletedUnique, contractId);
                changed = true;
            }

            profile.Sanitize();
            return changed;
        }

        private static bool RemoveMission(
            ProfileData profile, string contractId)
        {
            bool removed = RemoveParallel(
                ref profile.missionActiveIds,
                ref profile.missionActiveProgress, contractId);
            removed |= RemoveParallel(
                ref profile.missionParkedIds,
                ref profile.missionParkedProgress, contractId);
            return removed;
        }

        private static bool RemoveParallel(
            ref string[] ids, ref int[] progress, string id)
        {
            int index = ids == null ? -1 : Array.IndexOf(ids, id);
            if (index < 0)
                return false;
            var newIds = new string[ids.Length - 1];
            var newProgress = new int[ids.Length - 1];
            int w = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                if (i == index)
                    continue;
                newIds[w] = ids[i];
                newProgress[w] = progress != null &&
                                 i < progress.Length
                    ? progress[i] : 0;
                w++;
            }
            ids = newIds;
            progress = newProgress;
            return true;
        }

        /// <summary>
        /// Libera un alma con nombre una sola vez. Mara
        /// sincroniza <c>maraFreed</c> y su cuerpo desbloqueado
        /// vía saneado. Repetir tras recargar es no-op.
        /// </summary>
        public static bool TryFreeSoul(
            ProfileData profile, string soulId)
        {
            RequireProfile(profile);
            RequireId(soulId, nameof(soulId));
            profile.Sanitize();
            if (Array.IndexOf(profile.soulsFreedIds, soulId) >= 0)
                return false;
            profile.soulsFreedIds = ProfileData.AppendId(
                profile.soulsFreedIds, soulId);
            profile.Sanitize();
            return true;
        }

        /// <summary>Desbloquea un cuerpo una sola vez (ids
        /// futuros como ivo/bruno/vesperano se conservan aunque
        /// aún no sean jugables). Desbloquear «mara» libera su
        /// alma: el saneado propaga el triángulo Mara
        /// (maraFreed/soulsFreedIds/bodiesUnlockedIds, una sola
        /// verdad en ProfileData.Sanitize).</summary>
        public static bool TryUnlockBody(
            ProfileData profile, string bodyId)
        {
            RequireProfile(profile);
            RequireId(bodyId, nameof(bodyId));
            profile.Sanitize();
            if (Array.IndexOf(profile.bodiesUnlockedIds,
                    bodyId) >= 0)
                return false;
            profile.bodiesUnlockedIds = ProfileData.AppendId(
                profile.bodiesUnlockedIds, bodyId);
            profile.Sanitize();
            return true;
        }

        /// <summary>Entra una reliquia al pool permanente una
        /// sola vez (primera elección tras mini-boss).</summary>
        public static bool TryUnlockRelic(
            ProfileData profile, string relicId)
        {
            RequireProfile(profile);
            RequireId(relicId, nameof(relicId));
            profile.Sanitize();
            if (Array.IndexOf(profile.relicUnlocks, relicId) >= 0)
                return false;
            profile.relicUnlocks = ProfileData.AppendId(
                profile.relicUnlocks, relicId);
            return true;
        }

        /// <summary>Desbloquea un arma al pool una sola vez; el
        /// alias heredado y el id nuevo son el mismo desbloqueo.</summary>
        public static bool TryUnlockWeaponPool(
            ProfileData profile, string weaponId)
        {
            RequireProfile(profile);
            RequireId(weaponId, nameof(weaponId));
            string mapped = ProfileData.MapWeaponAlias(weaponId);
            profile.Sanitize();
            if (Array.IndexOf(profile.weaponPoolUnlocks,
                    mapped) >= 0)
                return false;
            profile.weaponPoolUnlocks = ProfileData.AppendId(
                profile.weaponPoolUnlocks, mapped);
            return true;
        }

        /// <summary>
        /// Avanza la cadena de un sello ("forja", "archivo" o
        /// "jardin") a un paso 0..3. Monótono: repetir un paso
        /// ya alcanzado o intentar retroceder es no-op, así
        /// morir o cerrar la app conserva el paso.
        /// </summary>
        public static bool TryAdvanceSealStep(
            ProfileData profile, string sealId, int step)
        {
            RequireProfile(profile);
            if (step < 0 || step > 3)
                throw new ArgumentOutOfRangeException(
                    nameof(step), "Paso de sello fuera de 0..3.");
            profile.Sanitize();
            switch (sealId)
            {
                case "forja":
                    if (step <= profile.sealForjaStep)
                        return false;
                    profile.sealForjaStep = step;
                    return true;
                case "archivo":
                    if (step <= profile.sealArchivoStep)
                        return false;
                    profile.sealArchivoStep = step;
                    return true;
                case "jardin":
                    if (step <= profile.sealJardinStep)
                        return false;
                    profile.sealJardinStep = step;
                    return true;
                default:
                    throw new ArgumentException(
                        "Sello desconocido: " + sealId,
                        nameof(sealId));
            }
        }

        /// <summary>
        /// Marca una frase como vista y la deja como última de
        /// su grupo (rotación sin repetir variante dos veces
        /// seguidas). Repetir la misma frase como última de su
        /// grupo es no-op.
        /// </summary>
        public static bool MarkPhraseSeen(
            ProfileData profile, string groupId, string phraseKey)
        {
            RequireProfile(profile);
            RequireId(groupId, nameof(groupId));
            RequireId(phraseKey, nameof(phraseKey));
            profile.Sanitize();
            int groupIndex = Array.IndexOf(
                profile.lastPhraseGroupIds, groupId);
            if (groupIndex >= 0 &&
                profile.lastPhraseKeys[groupIndex] == phraseKey)
                return false;
            if (Array.IndexOf(profile.seenPhraseIds,
                    phraseKey) < 0)
            {
                profile.seenPhraseIds = ProfileData.AppendId(
                    profile.seenPhraseIds, phraseKey);
            }
            if (groupIndex >= 0)
            {
                profile.lastPhraseKeys[groupIndex] = phraseKey;
            }
            else
            {
                profile.lastPhraseGroupIds = ProfileData.AppendId(
                    profile.lastPhraseGroupIds, groupId);
                profile.lastPhraseKeys = ProfileData.AppendId(
                    profile.lastPhraseKeys, phraseKey);
            }
            return true;
        }

        private static void RequireProfile(ProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
        }

        private static void RequireId(string id, string paramName)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException(
                    "Id vacío.", paramName);
        }
    }
}
