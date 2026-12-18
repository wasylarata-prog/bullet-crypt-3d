using System;
using System.Collections.Generic;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Perfil persistente entre partidas: Rat Coin guardado en el
    /// campamento, récord y desbloqueos. DTO puro sin UnityEngine;
    /// los campos son públicos porque <c>JsonUtility</c> (en
    /// Gameplay) serializa campos, no propiedades.
    ///
    /// Versiones del archivo: v0 sin campo version (ausente = 0);
    /// v1 con <see cref="brasas"/> como moneda persistente; v2
    /// (fase 1 v0.4) renombra la moneda a <see cref="ratCoin"/>
    /// (Rat Coin guardado); v3 (fase 2 v0.4) añade la tienda del
    /// campamento: equipo persistente comprado/equipado (3
    /// huecos), nivel de campamento y cosméticos; v4 (fase 3
    /// v0.4) añade los contratos/misiones: activos con progreso,
    /// oferta visible, únicas completadas y generación de
    /// rotación de la oferta; v5 (fase 5 v0.4) añade cuerpos
    /// (Mara liberada y cuerpo elegido); v6 (v0.5) almas de sector
    /// y campana rota; v7 (Bloque 1 v0.6) es la migración
    /// combinada Historia+Armas+UI: idioma/ajustes/tutorial,
    /// acto/sellos/almas con nombre/cuerpos/lore/frases, contratos
    /// aparcados y libro de pagos, reliquias y pool de armas.
    /// Una sola migración para que los Bloques 2-4 consuman
    /// campos ya creados sin competir por el número de versión.
    /// El campo
    /// <see cref="brasas"/> se
    /// conserva solo como campo legado de lectura: al migrar o
    /// sanear, su valor pasa a <see cref="ratCoin"/> y queda a 0,
    /// para que ningún guardado v0/v1 pierda su moneda. El código
    /// nuevo no debe leer ni escribir <see cref="brasas"/>.
    /// </summary>
    [Serializable]
    public sealed class ProfileData
    {
        public const int CurrentVersion = 8;

        public int version = CurrentVersion;

        /// <summary>Rat Coin guardado en el campamento: la muerte
        /// nunca lo toca; solo crece con la liquidación de la
        /// bolsa y se gasta en la tienda del campamento (fase 2).</summary>
        public int ratCoin;

        /// <summary>Campo legado v0/v1 (moneda persistente antes de
        /// llamarse Rat Coin). Solo para migrar: tras migrar/sanear
        /// vale 0 y el JSON v2 lo escribe a 0.</summary>
        public int brasas;

        /// <summary>Equipo persistente comprado (ids de
        /// CampShop.Equipment), en orden de compra.</summary>
        public string[] campEquipmentOwned = Array.Empty<string>();

        /// <summary>Equipo equipado ahora: subconjunto de
        /// <see cref="campEquipmentOwned"/>, máximo 3 huecos.</summary>
        public string[] campEquipmentEquipped = Array.Empty<string>();

        /// <summary>Nivel de campamento 0..2: tienda de la cripta
        /// un 10%/20% más barata (Economy.CryptPrice).</summary>
        public int campLevel;

        /// <summary>Cosméticos comprados (ids de
        /// CampShop.Cosmetics), sin ventaja de poder.</summary>
        public string[] cosmeticsOwned = Array.Empty<string>();

        /// <summary>Cosmético equipado, o vacío = aspecto base.</summary>
        public string cosmeticEquipped = string.Empty;

        /// <summary>Contratos activos (ids de MissionCatalog,
        /// máximo 2), en orden de aceptación.</summary>
        public string[] missionActiveIds = Array.Empty<string>();

        /// <summary>Progreso de cada contrato activo, paralelo a
        /// <see cref="missionActiveIds"/>.</summary>
        public int[] missionActiveProgress = Array.Empty<int>();

        /// <summary>Contratos ofrecidos en campamento (ids,
        /// máximo 3): la oferta visible hasta la próxima
        /// rotación de fin de partida.</summary>
        public string[] missionOfferIds = Array.Empty<string>();

        /// <summary>Generación de la oferta: cada partida cerrada
        /// la incrementa y la terna se deriva de ella
        /// (MissionCatalog.OfferFor, determinista).</summary>
        public int missionOfferGeneration;

        /// <summary>Misiones únicas ya completadas: no vuelven a
        /// ofertarse nunca.</summary>
        public string[] missionsCompletedUnique =
            Array.Empty<string>();

        /// <summary>Total de contratos completados (repetibles
        /// incluidos), para estadísticas.</summary>
        public int missionsCompletedTotal;

        /// <summary>Mara liberada jugando la misión principal
        /// (fase 5): una vez true no se pierde al morir ni al
        /// cerrar la app, y su alma no vuelve a aparecer.</summary>
        public bool maraFreed;

        /// <summary>Cuerpo elegido para bajar (ids de
        /// BodyCatalog): «rata» siempre disponible, «mara» solo
        /// tras liberarla. El saneado cae a la rata si el valor
        /// es corrupto o está bloqueado.</summary>
        public string selectedBodyId = BodyCatalog.RatId;

        /// <summary>Almas de sector liberadas en total (mini-
        /// bosses nuevos v0.5): progreso de Vespera persistente;
        /// el campamento gana luces/almas con cada una.</summary>
        public int soulsFreedTotal;

        /// <summary>Campana de Tollan rota al menos una vez
        /// (v0.5): el campamento amanece con vida visible. No
        /// decide Ultima Bala ni cuerpo final (pendientes).</summary>
        public bool bellBroken;

        // ---------- v7 UI (Bloque 2 consume; defaults seguros) ----------

        /// <summary>Idioma de la UI: "es" (defecto) o "en".
        /// Cualquier otro valor se sanea a "es".</summary>
        public string languageId = "es";

        /// <summary>Intro de 3 viñetas ya vista (solo primera
        /// vez; saltable).</summary>
        public bool introSeen;

        /// <summary>Tutorial de 30 s ya hecho o saltado; sigue
        /// repetible desde Ajustes.</summary>
        public bool tutorialSeen;

        /// <summary>Modo zurdo: espeja los controles.</summary>
        public bool leftHanded;

        /// <summary>Joystick fijo (true) o flotante (false). El
        /// Bloque 2 verifica que el defecto coincide con el
        /// comportamiento actual antes de leerlo.</summary>
        public bool joystickFixed;

        /// <summary>Tamaño de botones en % (80..150).</summary>
        public int buttonScalePercent = 100;

        /// <summary>Opacidad de los botones táctiles y del HUD
        /// en % (40..100): nunca invisible del todo. No es la
        /// opacidad de paneles/menús (esos van opacos).</summary>
        public int hudOpacityPercent = 100;

        /// <summary>Escala de texto de la UI en % (100..150,
        /// «texto grande» de ui-pantallas-spec §5). 100 = tamaño
        /// de diseño; nunca por debajo.</summary>
        public int textScalePercent = 100;

        /// <summary>Nivel de autoapuntado 0..2 (1 = actual).</summary>
        public int aimAssistLevel = 1;

        /// <summary>Disparo mantenido (true, actual) o por
        /// toque (false).</summary>
        public bool holdToFire = true;

        /// <summary>Vibración háptica: apagada por defecto
        /// (corrección revisión Bloque 1); quien la quiera la
        /// enciende en Ajustes (Bloque 2).</summary>
        public bool vibrationEnabled;

        /// <summary>Viñeta roja de daño recibido
        /// (ui-pantallas-spec §5): encendida por defecto,
        /// apagable sin perder el aviso (flash/números/subtítulo
        /// son ajustes separados).</summary>
        public bool damageVignetteEnabled = true;

        /// <summary>Sacudida de pantalla en % (0..100).</summary>
        public int screenShakePercent = 100;

        public bool flashEffectsEnabled = true;
        public bool damageNumbersEnabled = true;

        /// <summary>Volúmenes separados en % (0..100).</summary>
        public int musicVolumePercent = 100;
        public int sfxVolumePercent = 100;

        /// <summary>Subtítulos de sonidos clave ([tañido],
        /// [sello roto]).</summary>
        public bool soundSubtitlesEnabled = true;

        // ---------- v7 Historia (Bloque 3 consume) ----------

        /// <summary>Acto de historia 0..4 (0 rata/Mara, 1 Forja,
        /// 2 Archivo/Jardín, 3 Catacumbas/centro, 4 final hecho).
        /// Saneado por clamp; <see cref="bellBroken"/> previo
        /// fuerza 4 (post-final sin repetir la pelea). Las
        /// transiciones finas las hace el Bloque 3.</summary>
        public int storyAct;

        /// <summary>Pasos de cadena de sello 0..3 (0 bloqueado,
        /// 1 alma guía, 2 mecanismo roto, 3 sello roto). Morir
        /// conserva el paso; nunca retroceden al sanear.</summary>
        public int sealForjaStep;
        public int sealArchivoStep;
        public int sealJardinStep;

        /// <summary>Almas con nombre liberadas (mara, sabela,
        /// ivo, odilia, bruno, vera, menores por sector).
        /// <see cref="maraFreed"/> se mantiene sincronizado.</summary>
        public string[] soulsFreedIds = Array.Empty<string>();

        /// <summary>Cuerpos desbloqueados: "rata" siempre,
        /// "mara" al liberarla; ivo/bruno/vesperano llegan en
        /// el Bloque 3. Ids futuros se conservan; la selección
        /// se sanea contra cuerpos jugables hoy.</summary>
        public string[] bodiesUnlockedIds =
            new[] { BodyCatalog.RatId };

        /// <summary>Objetos de lore de secretos encontrados.</summary>
        public string[] loreFoundIds = Array.Empty<string>();

        /// <summary>Claves de frase ya vistas (banco de 134).</summary>
        public string[] seenPhraseIds = Array.Empty<string>();

        /// <summary>Última frase por grupo, en arrays paralelos
        /// (JsonUtility no serializa Dictionary): rotar variantes
        /// sin repetir la última.</summary>
        public string[] lastPhraseGroupIds = Array.Empty<string>();
        public string[] lastPhraseKeys = Array.Empty<string>();

        /// <summary>Contrato aparcado al pasar a 1 activo
        /// (Bloque 3): el segundo activo heredado de v6 se
        /// aparca aquí con su progreso entre bajadas en vez de
        /// perderse. En el Bloque 1 nadie lo mueve todavía.</summary>
        public string[] missionParkedIds = Array.Empty<string>();
        public int[] missionParkedProgress = Array.Empty<int>();

        /// <summary>Libro de pagos de contrato ya acreditados:
        /// id único por aceptación (lo genera el Bloque 3), no
        /// por contrato, para que un repetible pague en bajadas
        /// distintas pero nunca dos veces la misma aceptación
        /// ante un doble cierre.</summary>
        public string[] paidContractPaymentIds =
            Array.Empty<string>();

        // ---------- v7 Armas (Bloque 4 consume) ----------

        /// <summary>Reliquias de mini-boss en el pool
        /// permanente (primera vez que se DERROTA al
        /// mini-boss, no cuando se elige la reliquia).</summary>
        public string[] relicUnlocks = Array.Empty<string>();

        /// <summary>Reliquias de capítulo del modo historia
        /// v0.7.0 (ids de StoryChapters, 15): permanentes,
        /// morir no las quita; el capítulo pendiente y el
        /// poder se derivan de aquí.</summary>
        public string[] storyRelicIds = Array.Empty<string>();

        /// <summary>Capítulo de historia seleccionado en
        /// campamento (1..15; 0 = el pendiente). Solo puede
        /// apuntar a un capítulo desbloqueado en secuencia.</summary>
        public int storySelectedChapter;

        /// <summary>Rotación de identidades de sala (50
        /// identidades): último capítulo, repeticiones
        /// seguidas, rotación A/B, fijada tras 3 seguidas y
        /// completados de otro capítulo para liberarla.</summary>
        public int identityLastChapter;
        public int identityConsecutivePlays;
        public int identityRotation;
        public bool identityLocked;
        public int identityOtherCompletions;

        /// <summary>Armas desbloqueadas al pool; vacío = pool
        /// del piloto de 12. Alias heredados (rapid/shotgun/
        /// melee) se leen como ids nuevos al sanear. Sin campo
        /// de arma equipada ni maldición: la build no se
        /// persiste a mitad de bajada (spec Armas §5).</summary>
        public string[] weaponPoolUnlocks = Array.Empty<string>();

        public int runsPlayed;
        public int runsWon;
        public int bestRoomsCleared;
        public string[] unlocks = Array.Empty<string>();

        // ---------- v7 extensión Bloque 3 correcciones ----------
        // Campos añadidos dentro de v7 (JSON viejo: JsonUtility
        // deja defaults y Sanitize los normaliza; sin bump de
        // versión de perfil porque ningún campo cambia de
        // significado).

        /// <summary>Sellos de historia rotos por piso (ids
        /// sello-*): fuente propia, nunca loreFoundIds (que es
        /// solo lore de secretos).</summary>
        public string[] sealBrokenFloorIds =
            Array.Empty<string>();

        /// <summary>Semilla de la bajada pendiente (decimal en
        /// texto: ulong no viaja seguro en JsonUtility) y pisos
        /// ofrecidos: reabrir la app no rerollea la oferta.</summary>
        public string pendingDescentSeed = string.Empty;
        public int[] pendingFirstFloors = Array.Empty<int>();

        /// <summary>Historial de contratos ya ofrecidos por
        /// grupo: no se repiten hasta agotar el grupo.</summary>
        public string[] missionOfferHistoryIds =
            Array.Empty<string>();

        /// <summary>Id único de la aceptación activa y contador
        /// monótono de aceptaciones: el paymentId nace de aquí,
        /// no de generación+total (robusto ante abandono y
        /// reaceptación del mismo contrato).</summary>
        public string missionActiveAcceptanceId = string.Empty;
        public int missionAcceptanceCounter;

        /// <summary>Snapshot de bajada en curso para reanudar
        /// al inicio de la sala actual al reabrir (semilla,
        /// pisos visitados, sala, economía, estado de salas y
        /// vida/armas). Se escribe en hitos, se limpia al
        /// cerrar la bajada.</summary>
        public bool descentActive;
        public string descentSeed = string.Empty;
        public int[] descentVisitedFloors = Array.Empty<int>();
        /// <summary>Capítulo de historia del snapshot
        /// (0 = bajada libre; JSON viejo sin el campo reanuda
        /// libre). Sin esto, cerrar tras sello/alma en
        /// capítulo reabría como piso libre con botín
        /// (bug P0 oleada 1 balance/QA).</summary>
        public int descentStoryChapter;
        /// <summary>Rotación de identidades con la que se
        /// generó el capítulo: reanudar reconstruye las
        /// mismas salas aunque el perfil rote después.</summary>
        public int descentIdentityRotation;
        public int descentRoomIndex;
        public bool descentAtStair;
        public int descentSeals;
        public bool descentReviveUsed;
        public bool descentRevivedThisFloor;
        public bool descentProjectileDamageThisFloor;
        public int descentBag;
        public int descentCollected;
        public int descentSpent;
        public int descentKeys;
        public int descentLevel = 1;
        public int descentXp;
        public int descentPendingLevels;
        public int descentOfferCounter;
        public string[] descentUpgradeIds =
            Array.Empty<string>();
        public int[] descentClearedChambers =
            Array.Empty<int>();
        public int[] descentVisitedChambers =
            Array.Empty<int>();
        public int[] descentDiscoveredAreas =
            Array.Empty<int>();
        public int[] descentClaimedSeals = Array.Empty<int>();
        public int[] descentClaimedServices =
            Array.Empty<int>();
        public int[] descentDiscoveredSecrets =
            Array.Empty<int>();
        public int[] descentClaimedSecretRewards =
            Array.Empty<int>();
        public int[] descentMiniBossRewards =
            Array.Empty<int>();
        public int[] descentMechanismsBroken =
            Array.Empty<int>();
        public bool descentGuideMet;
        public bool descentMinorSoulClaimed;
        public bool descentMaraSoulClaimed;
        public bool descentCenterDoorOpened;
        public bool descentBossDefeated;
        public bool descentLastBulletPicked;
        public bool descentChoiceResolved;
        public bool descentChoiceRisk;
        public int descentElitesKilled;
        public int descentSoulsFreedThisRun;
        public int descentRoomsClearedTotal;
        public int descentSecretsTotal;
        public int descentElitesTotal;
        public int descentContractPaidSaved;
        public float descentHealthCurrent;
        public string[] descentWeaponIds =
            Array.Empty<string>();
        public string descentBodyId = string.Empty;

        // --- Bloque 4 correcciones: reanudación idempotente ---
        // JSON viejo: defaults; Sanitize normaliza.
        /// <summary>Rareza y tier de efecto por hueco (paralelo
        /// a descentWeaponIds; "" = hueco vacío real).</summary>
        public int[] descentWeaponRarities =
            Array.Empty<int>();
        public int[] descentWeaponEffectTiers =
            Array.Empty<int>();
        public int descentActiveWeaponSlot;
        /// <summary>Elección de reliquia pendiente sin resolver:
        /// mini-boss, aceptación y ledger de pagos ya hechos.
        /// Reanudar la re-presenta sin duplicar pago ni
        /// desbloqueo.</summary>
        public string descentPendingRelicMiniBossId =
            string.Empty;
        public string descentPendingRelicAcceptance =
            string.Empty;
        public string[] descentRelicLedger =
            Array.Empty<string>();
        /// <summary>Descarte gratuito de oferta usado y mejora
        /// descartada (no reaparece en la bajada).</summary>
        public bool descentDiscardUsed;
        public string descentDiscardedUpgradeId =
            string.Empty;

        /// <summary>Poción de Odilia preparada: se consume al
        /// bajar (escudo de un golpe, su «pocion extra»).</summary>
        public bool odiliaPotionReady;

        public static ProfileData New()
        {
            return new ProfileData();
        }

        /// <summary>Nueva partida (solo desde Ajustes con
        /// confirmación, delta título): progreso a cero
        /// conservando idioma y ajustes de accesibilidad/
        /// controles/sonido del jugador. Intro y tutorial
        /// vuelven a verse como primera vez.</summary>
        public ProfileData FreshPreservingSettings()
        {
            var fresh = new ProfileData
            {
                languageId = languageId,
                leftHanded = leftHanded,
                joystickFixed = joystickFixed,
                buttonScalePercent = buttonScalePercent,
                hudOpacityPercent = hudOpacityPercent,
                textScalePercent = textScalePercent,
                aimAssistLevel = aimAssistLevel,
                holdToFire = holdToFire,
                vibrationEnabled = vibrationEnabled,
                damageVignetteEnabled = damageVignetteEnabled,
                screenShakePercent = screenShakePercent,
                flashEffectsEnabled = flashEffectsEnabled,
                damageNumbersEnabled = damageNumbersEnabled,
                musicVolumePercent = musicVolumePercent,
                sfxVolumePercent = sfxVolumePercent,
                soundSubtitlesEnabled = soundSubtitlesEnabled,
            };
            fresh.Sanitize();
            return fresh;
        }

        /// <summary>
        /// Suma Rat Coin guardado saturando en
        /// <see cref="int.MaxValue"/> en vez de desbordar. Cantidades
        /// negativas lanzan: restar guardado es gasto de tienda
        /// (fase 2) y tendrá su propio camino validado.
        /// </summary>
        public void AddRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Rat Coin guardado no admite sumas negativas.");
            long total = (long)ratCoin + amount;
            ratCoin = total > int.MaxValue ? int.MaxValue : (int)total;
        }

        /// <summary>
        /// Gasta Rat Coin guardado (tienda del campamento) solo si
        /// hay fondos: sin saldo devuelve false sin tocar nada y
        /// el guardado nunca queda negativo. Cantidades negativas
        /// lanzan: eso sería una suma encubierta.
        /// </summary>
        public bool TrySpendRatCoin(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Gasto de Rat Coin guardado negativo.");
            if (amount > ratCoin)
                return false;
            ratCoin -= amount;
            return true;
        }

        /// <summary>
        /// Deja el perfil en un estado válido tras cargar o antes de
        /// guardar: pliega el campo legado <see cref="brasas"/> en
        /// <see cref="ratCoin"/> (migración v1→v2 también si alguien
        /// guarda un objeto v1 sin cargar), Rat Coin y contadores
        /// nunca negativos, victorias nunca por encima de partidas
        /// jugadas, unlocks sin nulos, vacíos ni duplicados
        /// (conservando el orden).
        /// </summary>
        public void Sanitize()
        {
            if (brasas > 0)
            {
                long total = (long)ratCoin + brasas;
                ratCoin = total > int.MaxValue
                    ? int.MaxValue : (int)total;
            }
            brasas = 0;
            if (ratCoin < 0)
                ratCoin = 0;
            if (runsPlayed < 0)
                runsPlayed = 0;
            if (runsWon < 0)
                runsWon = 0;
            if (runsWon > runsPlayed)
                runsWon = runsPlayed;
            if (bestRoomsCleared < 0)
                bestRoomsCleared = 0;
            if (soulsFreedTotal < 0)
                soulsFreedTotal = 0;

            unlocks = CleanIds(unlocks, null);

            // Tienda del campamento (v3): solo ids del catálogo,
            // sin duplicados; equipado subconjunto de comprado y
            // con techo de 3 huecos; nivel acotado; cosmético
            // equipado solo si está comprado.
            campEquipmentOwned = CleanIds(campEquipmentOwned,
                id => CampShop.FindEquipment(id) != null);
            var owned = new HashSet<string>(campEquipmentOwned);
            campEquipmentEquipped = CleanIds(campEquipmentEquipped,
                id => owned.Contains(id));
            if (campEquipmentEquipped.Length >
                CampShop.MaxEquipmentSlots)
            {
                var capped = new string[CampShop.MaxEquipmentSlots];
                Array.Copy(campEquipmentEquipped, capped, capped.Length);
                campEquipmentEquipped = capped;
            }
            if (campLevel < 0)
                campLevel = 0;
            if (campLevel > CampShop.MaxCampLevel)
                campLevel = CampShop.MaxCampLevel;
            cosmeticsOwned = CleanIds(cosmeticsOwned,
                id => CampShop.FindCosmetic(id) != null);
            if (string.IsNullOrEmpty(cosmeticEquipped) ||
                Array.IndexOf(cosmeticsOwned, cosmeticEquipped) < 0)
                cosmeticEquipped = string.Empty;

            SanitizeMissions();
            SanitizeV7();

            // Cuerpos (v5): selección válida y desbloqueada o
            // rata. Nunca toca moneda, equipo ni contratos.
            selectedBodyId = BodyCatalog.SelectedBody(this).Id;
        }

        /// <summary>Alias heredados de armas (spec Armas §3):
        /// solo para leer guardados/unlocks antiguos; el código
        /// nuevo usa ids nuevos.</summary>
        internal static string MapWeaponAlias(string id)
        {
            switch (id)
            {
                case "rapid": return "pistola-chispa";
                case "shotgun": return "trabuco-metralla";
                case "melee": return "hoja-ceniza";
                default: return id;
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }

        /// <summary>Porcentaje sin cero legítimo: no positivo =
        /// campo ausente/corrupto => 100; si no, clamp.</summary>
        private static int PercentOrDefault(int value, int min, int max)
        {
            return value <= 0 ? 100 : Clamp(value, min, max);
        }

        /// <summary>
        /// Campos v7 (Bloque 1 v0.6): clamps e ids limpios sin
        /// tocar moneda, equipo, cosméticos ni contratos
        /// activos. Idempotente: sanear dos veces deja el mismo
        /// JSON. <see cref="soulsFreedTotal"/> legado es un
        /// suelo que nunca baja (en v0.5 contaba almas de
        /// mini-boss repetibles y Mara no sumaba ahí): el total
        /// es max(legado, almas con nombre sin Mara), así
        /// migrar no borra luces del campamento y liberar
        /// almas nuevas sí suma cuando supera el suelo.
        /// </summary>
        private void SanitizeV7()
        {
            // v7 parcial (JSON sin campos v7: JsonUtility deja
            // default de tipo, no el inicializador): si TODOS los
            // porcentajes que un v7 completo nunca guarda a 0
            // están a 0, los booleanos también son ausentes y se
            // restauran los seguros — en particular holdToFire
            // ausente no apaga el disparo mantenido. Un v7
            // completo jamás cumple el patrón (este saneado
            // garantiza buttonScale/hudOpacity/textScale >= 40 y
            // volúmenes 1..100 en disco), así que ningún ajuste
            // legítimo se pisa; solo un JSON editado a mano con
            // los cinco a 0 y disparo por toque lo vería
            // restaurado, preferible a un disparo apagado.
            bool partialV7 = buttonScalePercent == 0 &&
                hudOpacityPercent == 0 && textScalePercent == 0 &&
                musicVolumePercent == 0 && sfxVolumePercent == 0;
            if (partialV7)
            {
                holdToFire = true;
                flashEffectsEnabled = true;
                damageNumbersEnabled = true;
                damageVignetteEnabled = true;
                soundSubtitlesEnabled = true;
            }

            // Veterano no repite intro/tutorial, venga de la
            // migración v6->v7 o de un v7 parcial/corrupto: si ya
            // bajó alguna vez, ambas se dan por vistas (siguen
            // repetibles desde Ajustes, Bloque 2).
            if (runsPlayed > 0)
            {
                introSeen = true;
                tutorialSeen = true;
            }

            if (languageId != "es" && languageId != "en")
                languageId = "es";
            // 0/ausente (o negativo corrupto) en porcentajes sin
            // cero legítimo = campo ausente: default seguro 100,
            // no el suelo del clamp. Consecuencia asumida: el
            // volumen 0 no es persistible (se lee como ausente);
            // el Bloque 2 no debe ofrecer 0 en el slider (mínimo
            // >0 o mute como ajuste separado si se pide).
            buttonScalePercent = PercentOrDefault(
                buttonScalePercent, 80, 150);
            hudOpacityPercent = PercentOrDefault(
                hudOpacityPercent, 40, 100);
            textScalePercent = PercentOrDefault(
                textScalePercent, 100, 150);
            aimAssistLevel = Clamp(aimAssistLevel, 0, 2);
            screenShakePercent = Clamp(screenShakePercent, 0, 100);
            musicVolumePercent = PercentOrDefault(
                musicVolumePercent, 1, 100);
            sfxVolumePercent = PercentOrDefault(
                sfxVolumePercent, 1, 100);

            sealForjaStep = Clamp(sealForjaStep, 0, 3);
            sealArchivoStep = Clamp(sealArchivoStep, 0, 3);
            sealJardinStep = Clamp(sealJardinStep, 0, 3);
            // Campana rota implica los tres sellos rotos (el
            // centro solo se abre con los 3): post-final sin
            // cadenas a medias heredadas de v0.5.
            if (bellBroken)
            {
                sealForjaStep = 3;
                sealArchivoStep = 3;
                sealJardinStep = 3;
            }
            // Suelo de acto inequívoco desde sellos (spec
            // Historia: 1 Forja, 2 Archivo/Jardín, 3 centro,
            // 4 final). Solo sube, nunca baja el guardado. La
            // derivación fina (Mara => 1, almas guía) la fija
            // el Bloque 3 en StoryState; ver plan v0.6.
            storyAct = Clamp(storyAct, 0, 4);
            if (maraFreed && storyAct < 1)
                storyAct = 1;
            if (sealForjaStep >= 3 && storyAct < 2)
                storyAct = 2;
            if (sealForjaStep >= 3 && sealArchivoStep >= 3 &&
                sealJardinStep >= 3 && storyAct < 3)
                storyAct = 3;
            if (bellBroken)
                storyAct = 4;

            // Triángulo Mara, una sola verdad: cualquiera de las
            // tres señales (maraFreed legado, alma en
            // soulsFreedIds, cuerpo en bodiesUnlockedIds) vale
            // como liberada y el saneado propaga a las tres.
            // Nunca se deslibera.
            soulsFreedIds = CleanIds(soulsFreedIds, null);
            bodiesUnlockedIds = CleanIds(bodiesUnlockedIds, null);
            if (Array.IndexOf(soulsFreedIds, BodyCatalog.MaraId) >= 0 ||
                Array.IndexOf(bodiesUnlockedIds,
                    BodyCatalog.MaraId) >= 0)
                maraFreed = true;
            if (maraFreed &&
                Array.IndexOf(soulsFreedIds, BodyCatalog.MaraId) < 0)
            {
                soulsFreedIds = AppendId(soulsFreedIds,
                    BodyCatalog.MaraId);
            }
            if (Array.IndexOf(bodiesUnlockedIds,
                    BodyCatalog.RatId) < 0)
            {
                var withRat = new string[bodiesUnlockedIds.Length + 1];
                withRat[0] = BodyCatalog.RatId;
                Array.Copy(bodiesUnlockedIds, 0, withRat, 1,
                    bodiesUnlockedIds.Length);
                bodiesUnlockedIds = withRat;
            }
            if (maraFreed &&
                Array.IndexOf(bodiesUnlockedIds, BodyCatalog.MaraId) < 0)
            {
                bodiesUnlockedIds = AppendId(bodiesUnlockedIds,
                    BodyCatalog.MaraId);
            }

            int namedWithoutMara = 0;
            foreach (string id in soulsFreedIds)
                if (id != BodyCatalog.MaraId)
                    namedWithoutMara++;
            if (soulsFreedTotal < namedWithoutMara)
                soulsFreedTotal = namedWithoutMara;

            // loreFoundIds es SOLO lore: los marcadores de
            // sello heredados (sello-*) se mudan a su campo.
            sealBrokenFloorIds = CleanIds(sealBrokenFloorIds,
                id => id != null &&
                      id.StartsWith("sello-"));
            var sealSet = new HashSet<string>(
                sealBrokenFloorIds);
            loreFoundIds = CleanIds(loreFoundIds, id =>
            {
                if (id != null && id.StartsWith("sello-"))
                {
                    sealSet.Add(id);
                    return false;
                }
                return true;
            });
            var sealList = new List<string>(sealSet);
            sealList.Sort(StringComparer.Ordinal);
            sealBrokenFloorIds = sealList.ToArray();
            SanitizeDescentResume();
            seenPhraseIds = CleanIds(seenPhraseIds, null);
            SanitizeParallelIds(ref lastPhraseGroupIds,
                ref lastPhraseKeys);
            SanitizeParkedMissions();
            paidContractPaymentIds =
                CleanIds(paidContractPaymentIds, null);
            relicUnlocks = CleanIds(relicUnlocks, null);
            storyRelicIds = CleanIds(storyRelicIds,
                id => StoryChapters.ForRelic(id) != null);
            identityLastChapter = Clamp(identityLastChapter, 0,
                StoryChapters.TotalChapters);
            identityConsecutivePlays =
                Clamp(identityConsecutivePlays, 0, 99);
            identityRotation = Clamp(identityRotation, 0, 9999);
            identityOtherCompletions =
                Clamp(identityOtherCompletions, 0, 2);
            if (storySelectedChapter < 0 ||
                storySelectedChapter >
                    StoryChapters.TotalChapters)
                storySelectedChapter = 0;
            weaponPoolUnlocks = CleanMappedWeaponIds(
                weaponPoolUnlocks);
            unlocks = CleanMappedWeaponIds(unlocks);
        }

        /// <summary>Campos de reanudación/oferta pendiente:
        /// semillas parseables o vacías, pisos 0..5 sin
        /// duplicados, contadores no negativos y snapshot
        /// coherente o apagado (nunca reanudar basura).</summary>
        private void SanitizeDescentResume()
        {
            if (!ulong.TryParse(pendingDescentSeed,
                    out ulong pending) || pending == 0)
                pendingDescentSeed = string.Empty;
            pendingFirstFloors = CleanFloorInts(
                pendingFirstFloors, 2);
            missionOfferHistoryIds = CleanIds(
                missionOfferHistoryIds,
                id => MissionCatalog.Find(id) != null);
            if (missionAcceptanceCounter < 0)
                missionAcceptanceCounter = 0;
            missionActiveAcceptanceId =
                missionActiveAcceptanceId ?? string.Empty;
            if (missionActiveIds == null ||
                missionActiveIds.Length == 0)
                missionActiveAcceptanceId = string.Empty;

            descentVisitedFloors = CleanFloorInts(
                descentVisitedFloors, 3);
            // Snapshot de capítulo coherente: capítulo válido
            // y único piso visitado = diseño del capítulo.
            // Incoherente (o fuera de rango) no reanuda: ni
            // capítulo falso ni piso libre con su botín.
            StoryChapterDef snapshotChapter =
                descentStoryChapter >= 1 &&
                descentStoryChapter <=
                    StoryChapters.TotalChapters
                    ? StoryChapters.All[
                        descentStoryChapter - 1]
                    : null;
            bool chapterCoherent = snapshotChapter != null &&
                descentVisitedFloors.Length == 1 &&
                descentVisitedFloors[0] ==
                    (int)snapshotChapter.Floor;
            // Capítulo = 8 salas (0..7); libre = 6 (0..5).
            int maxRoom = chapterCoherent ? 7 : 5;
            descentIdentityRotation = Clamp(
                descentIdentityRotation, 0, 9999);
            descentUpgradeIds = CleanIdsKeepDuplicates(
                descentUpgradeIds);
            // Huecos con "" = vacío real: se conserva la
            // posición (paralelo a rarezas/tiers).
            descentWeaponIds = descentWeaponIds ??
                Array.Empty<string>();
            for (int i = 0; i < descentWeaponIds.Length; i++)
                descentWeaponIds[i] =
                    descentWeaponIds[i] ?? string.Empty;
            descentWeaponRarities = CleanSlotInts(
                descentWeaponRarities, 3);
            descentWeaponEffectTiers = CleanSlotInts(
                descentWeaponEffectTiers, 2);
            descentActiveWeaponSlot = Clamp(
                descentActiveWeaponSlot, 0, 1);
            descentPendingRelicMiniBossId =
                descentPendingRelicMiniBossId ?? string.Empty;
            descentPendingRelicAcceptance =
                descentPendingRelicAcceptance ?? string.Empty;
            descentRelicLedger = CleanIds(
                descentRelicLedger, null);
            descentDiscardedUpgradeId =
                descentDiscardedUpgradeId ?? string.Empty;
            descentClearedChambers = CleanRoomInts(
                descentClearedChambers, maxRoom);
            descentVisitedChambers = CleanRoomInts(
                descentVisitedChambers, maxRoom);
            descentDiscoveredAreas = CleanRoomInts(
                descentDiscoveredAreas, 20);
            descentClaimedSeals = CleanRoomInts(
                descentClaimedSeals, maxRoom);
            descentClaimedServices = CleanRoomInts(
                descentClaimedServices, maxRoom);
            descentDiscoveredSecrets = CleanRoomInts(
                descentDiscoveredSecrets);
            descentClaimedSecretRewards = CleanRoomInts(
                descentClaimedSecretRewards);
            descentMiniBossRewards = CleanRoomInts(
                descentMiniBossRewards, maxRoom);
            descentMechanismsBroken = CleanRoomInts(
                descentMechanismsBroken, maxRoom);
            descentRoomIndex = Clamp(descentRoomIndex, 0,
                maxRoom);
            descentSeals = Clamp(descentSeals, 0, 3);
            descentBag = Math.Max(0, descentBag);
            descentCollected = Math.Max(0, descentCollected);
            descentSpent = Math.Max(0, descentSpent);
            descentKeys = Math.Max(0, descentKeys);
            descentLevel = Math.Max(1, descentLevel);
            descentXp = Math.Max(0, descentXp);
            descentPendingLevels =
                Math.Max(0, descentPendingLevels);
            descentOfferCounter =
                Math.Max(0, descentOfferCounter);
            descentElitesKilled =
                Math.Max(0, descentElitesKilled);
            descentSoulsFreedThisRun =
                Math.Max(0, descentSoulsFreedThisRun);
            descentRoomsClearedTotal =
                Math.Max(0, descentRoomsClearedTotal);
            descentSecretsTotal =
                Math.Max(0, descentSecretsTotal);
            descentElitesTotal =
                Math.Max(0, descentElitesTotal);
            descentContractPaidSaved =
                Math.Max(0, descentContractPaidSaved);
            if (!(descentHealthCurrent > 0f) ||
                float.IsInfinity(descentHealthCurrent))
                descentHealthCurrent = 0f;
            descentBodyId = descentBodyId ?? string.Empty;
            if (!ulong.TryParse(descentSeed,
                    out ulong seed) || seed == 0 ||
                descentVisitedFloors.Length == 0 ||
                (descentStoryChapter != 0 && !chapterCoherent))
            {
                descentActive = false;
                descentSeed = string.Empty;
            }
            if (!descentActive)
                descentStoryChapter = 0;
        }

        private static int[] CleanSlotInts(int[] values,
            int max)
        {
            if (values == null)
                return Array.Empty<int>();
            for (int i = 0; i < values.Length; i++)
                values[i] = Clamp(values[i], 0, max);
            return values;
        }

        private static int[] CleanFloorInts(int[] values,
            int max)
        {
            var clean = new List<int>();
            if (values != null)
                foreach (int value in values)
                    if (value >= 0 && value < DescentPlan.StyleCount &&
                        !clean.Contains(value) &&
                        clean.Count < max)
                        clean.Add(value);
            return clean.ToArray();
        }

        private static int[] CleanRoomInts(int[] values,
            int maxValue = 5)
        {
            var clean = new List<int>();
            if (values != null)
                foreach (int value in values)
                    if (value >= 0 && value <= maxValue &&
                        !clean.Contains(value))
                        clean.Add(value);
            clean.Sort();
            return clean.ToArray();
        }

        private static string[] CleanIdsKeepDuplicates(
            string[] ids)
        {
            var clean = new List<string>();
            if (ids != null)
                foreach (string id in ids)
                    if (!string.IsNullOrEmpty(id))
                        clean.Add(id);
            return clean.ToArray();
        }

        /// <summary>
        /// Aparcados con las mismas reglas que activos: fuera
        /// desconocidos, únicos ya completados y los que ya
        /// están activos (un contrato no vive en dos sitios);
        /// progreso acotado a [0, objetivo) como en activos;
        /// duplicado fusionado conservando el progreso mayor.
        /// Paralelo truncado: el id sin progreso se conserva
        /// con 0 en vez de perderse.
        /// </summary>
        private void SanitizeParkedMissions()
        {
            var ids = new List<string>();
            var progress = new List<int>();
            if (missionParkedIds != null)
            {
                var active = new HashSet<string>(
                    missionActiveIds ?? Array.Empty<string>());
                var uniqueDone = new HashSet<string>(
                    missionsCompletedUnique ??
                    Array.Empty<string>());
                var indexById = new Dictionary<string, int>();
                for (int i = 0; i < missionParkedIds.Length; i++)
                {
                    string id = MissionCatalog.MapLegacyId(
                        missionParkedIds[i]);
                    MissionDef def = MissionCatalog.Find(id);
                    if (def == null || active.Contains(id) ||
                        uniqueDone.Contains(id))
                        continue;
                    int value = missionParkedProgress != null &&
                                i < missionParkedProgress.Length
                        ? missionParkedProgress[i] : 0;
                    if (value < 0)
                        value = 0;
                    if (value >= def.Target)
                        value = def.Target - 1;
                    int existing;
                    if (indexById.TryGetValue(id, out existing))
                    {
                        if (value > progress[existing])
                            progress[existing] = value;
                        continue;
                    }
                    indexById[id] = ids.Count;
                    ids.Add(id);
                    progress.Add(value);
                }
            }
            missionParkedIds = ids.ToArray();
            missionParkedProgress = progress.ToArray();
        }

        private static void SanitizeParallelIds(
            ref string[] groups, ref string[] keys)
        {
            var cleanGroups = new List<string>();
            var cleanKeys = new List<string>();
            if (groups != null)
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < groups.Length; i++)
                {
                    if (string.IsNullOrEmpty(groups[i]) ||
                        !seen.Add(groups[i]))
                        continue;
                    // Paralelo truncado: el grupo sin clave se
                    // conserva con clave vacía (sin última frase)
                    // en vez de perderse; MarkPhraseSeen lo rellena.
                    string key = keys != null && i < keys.Length &&
                                 keys[i] != null
                        ? keys[i] : string.Empty;
                    cleanGroups.Add(groups[i]);
                    cleanKeys.Add(key);
                }
            }
            groups = cleanGroups.ToArray();
            keys = cleanKeys.ToArray();
        }

        private static string[] CleanMappedWeaponIds(string[] ids)
        {
            if (ids == null || ids.Length == 0)
                return Array.Empty<string>();
            var mapped = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
                mapped[i] = ids[i] == null
                    ? null : MapWeaponAlias(ids[i]);
            return CleanIds(mapped, null);
        }

        internal static string[] AppendId(string[] ids, string id)
        {
            var result = new string[(ids?.Length ?? 0) + 1];
            if (ids != null)
                Array.Copy(ids, result, ids.Length);
            result[result.Length - 1] = id;
            return result;
        }

        /// <summary>
        /// Contratos (v4): solo ids del catálogo, sin duplicados;
        /// activos máximo 2 y nunca una única ya completada;
        /// progreso paralelo acotado a [0, objetivo) —un progreso
        /// corrupto que ya alcanzara el objetivo se acota en vez
        /// de pagar sin jugar—; oferta máximo 3 sin activos ni
        /// únicas completadas; generación y total nunca
        /// negativos. Nunca toca Rat Coin, equipo ni cosméticos.
        /// </summary>
        private void SanitizeMissions()
        {
            // Ids heredados (v0.4/v0.5) se mapean a su
            // contrato nuevo equivalente en activos, aparcados
            // y oferta; los sin equivalente se sanean fuera.
            missionsCompletedUnique = CleanIds(
                MapLegacyIds(missionsCompletedUnique),
                id =>
                {
                    MissionDef def = MissionCatalog.Find(id);
                    return def != null && !def.Repeatable;
                });
            var uniqueDone =
                new HashSet<string>(missionsCompletedUnique);

            var activeIds = new List<string>();
            var activeProgress = new List<int>();
            var overflowIds = new List<string>();
            var overflowProgress = new List<int>();
            if (missionActiveIds != null)
            {
                var seen = new HashSet<string>();
                for (int i = 0; i < missionActiveIds.Length; i++)
                {
                    string id = MissionCatalog.MapLegacyId(
                        missionActiveIds[i]);
                    MissionDef def = MissionCatalog.Find(id);
                    if (def == null || uniqueDone.Contains(id) ||
                        !seen.Add(id))
                        continue;
                    int progress = missionActiveProgress != null &&
                                   i < missionActiveProgress.Length
                        ? missionActiveProgress[i] : 0;
                    if (progress < 0)
                        progress = 0;
                    if (progress >= def.Target)
                        progress = def.Target - 1;
                    // MaxActive bajó a 1 (Bloque 3): el 2º
                    // activo heredado se aparca con su
                    // progreso, nunca se pierde.
                    if (activeIds.Count <
                        MissionCatalog.MaxActive)
                    {
                        activeIds.Add(id);
                        activeProgress.Add(progress);
                    }
                    else
                    {
                        overflowIds.Add(id);
                        overflowProgress.Add(progress);
                    }
                }
            }
            missionActiveIds = activeIds.ToArray();
            missionActiveProgress = activeProgress.ToArray();
            if (overflowIds.Count > 0)
            {
                var parkedIds = new List<string>(
                    missionParkedIds ?? Array.Empty<string>());
                var parkedProgress = new List<int>(
                    missionParkedProgress ?? Array.Empty<int>());
                while (parkedProgress.Count < parkedIds.Count)
                    parkedProgress.Add(0);
                for (int i = 0; i < overflowIds.Count; i++)
                {
                    if (parkedIds.Contains(overflowIds[i]) ||
                        activeIds.Contains(overflowIds[i]))
                        continue;
                    parkedIds.Add(overflowIds[i]);
                    parkedProgress.Add(overflowProgress[i]);
                }
                missionParkedIds = parkedIds.ToArray();
                missionParkedProgress =
                    parkedProgress.ToArray();
            }

            var activeSet = new HashSet<string>(missionActiveIds);
            missionOfferIds = CleanIds(
                MapLegacyIds(missionOfferIds),
                id => MissionCatalog.Find(id) != null &&
                      !activeSet.Contains(id) &&
                      !uniqueDone.Contains(id));
            if (missionOfferIds.Length > MissionCatalog.OfferSize)
            {
                var capped =
                    new string[MissionCatalog.OfferSize];
                Array.Copy(missionOfferIds, capped, capped.Length);
                missionOfferIds = capped;
            }
            if (missionOfferGeneration < 0)
                missionOfferGeneration = 0;
            if (missionsCompletedTotal <
                missionsCompletedUnique.Length)
                missionsCompletedTotal =
                    missionsCompletedUnique.Length;
        }

        private static string[] MapLegacyIds(string[] ids)
        {
            if (ids == null)
                return Array.Empty<string>();
            var mapped = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
                mapped[i] = MissionCatalog.MapLegacyId(ids[i]);
            return mapped;
        }

        private static string[] CleanIds(
            string[] ids, Func<string, bool> known)
        {
            if (ids == null || ids.Length == 0)
                return Array.Empty<string>();
            var seen = new HashSet<string>();
            var clean = new List<string>(ids.Length);
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id))
                    continue;
                if (known != null && !known(id))
                    continue;
                if (seen.Add(id))
                    clean.Add(id);
            }
            return clean.ToArray();
        }

        /// <summary>
        /// Migra en sitio hasta <see cref="CurrentVersion"/>, paso a
        /// paso. Devuelve false sin tocar los datos si la versión es
        /// futura (la escribió una build más nueva y no se debe
        /// interpretar ni pisar) o inválida. Cada migración se
        /// conserva para siempre: borrar una deja tirados los
        /// guardados de esa versión.
        /// </summary>
        public static bool TryMigrateToCurrent(ProfileData data, out string error)
        {
            if (data == null)
            {
                error = "ProfileData es null.";
                return false;
            }
            if (data.version < 0)
            {
                error = "Versión de perfil inválida: " + data.version + ".";
                return false;
            }
            if (data.version > CurrentVersion)
            {
                error = "El perfil es de una versión futura (" + data.version +
                        " > " + CurrentVersion + ").";
                return false;
            }

            // v0 -> v1: v0 no tenía campo version; el resto de
            // campos ya existían con el mismo significado, solo
            // falta el sello.
            if (data.version == 0)
                data.version = 1;

            // v1 -> v2 (fase 1 v0.4): la moneda persistente pasa a
            // llamarse Rat Coin guardado. El valor de brasas pasa a
            // ratCoin sin perder runs/wins/best/unlocks; el campo
            // legado queda a 0.
            if (data.version == 1)
            {
                if (data.brasas > 0)
                {
                    long total = (long)data.ratCoin + data.brasas;
                    data.ratCoin = total > int.MaxValue
                        ? int.MaxValue : (int)total;
                }
                data.brasas = 0;
                data.version = 2;
            }

            // v2 -> v3 (fase 2 v0.4): tienda del campamento. Los
            // campos nuevos nacen vacíos/nivel 0 (JsonUtility ya
            // los deja así si el JSON v2 no los trae); Rat Coin y
            // progreso no se tocan. Sanitize limpia cualquier
            // valor corrupto que trajera un JSON manipulado.
            if (data.version == 2)
            {
                if (data.campEquipmentOwned == null)
                    data.campEquipmentOwned = Array.Empty<string>();
                if (data.campEquipmentEquipped == null)
                    data.campEquipmentEquipped = Array.Empty<string>();
                if (data.cosmeticsOwned == null)
                    data.cosmeticsOwned = Array.Empty<string>();
                if (data.cosmeticEquipped == null)
                    data.cosmeticEquipped = string.Empty;
                data.version = 3;
            }

            // v3 -> v4 (fase 3 v0.4): contratos/misiones. Los
            // campos nuevos nacen vacíos (JsonUtility ya los deja
            // así si el JSON v3 no los trae) y la oferta se genera
            // al entrar en campamento; Rat Coin, equipo,
            // cosméticos y progreso no se tocan.
            if (data.version == 3)
            {
                if (data.missionActiveIds == null)
                    data.missionActiveIds = Array.Empty<string>();
                if (data.missionActiveProgress == null)
                    data.missionActiveProgress = Array.Empty<int>();
                if (data.missionOfferIds == null)
                    data.missionOfferIds = Array.Empty<string>();
                if (data.missionsCompletedUnique == null)
                    data.missionsCompletedUnique =
                        Array.Empty<string>();
                data.version = 4;
            }

            // v4 -> v5 (fase 5 v0.4): cuerpos. Mara nace sin
            // liberar y el cuerpo elegido es la rata (JsonUtility
            // ya deja esos valores si el JSON v4 no los trae);
            // Rat Coin, equipo, cosméticos y contratos no se
            // tocan. Un JSON manipulado con Mara elegida sin
            // liberar se sanea a la rata al cargar/guardar.
            if (data.version == 4)
            {
                if (string.IsNullOrEmpty(data.selectedBodyId))
                    data.selectedBodyId = BodyCatalog.RatId;
                data.version = 5;
            }

            // v5 -> v6 (v0.5): almas de sector y campana rota.
            // Nacen a 0/false; moneda, cuerpos y contratos no se
            // tocan.
            if (data.version == 5)
            {
                if (data.soulsFreedTotal < 0)
                    data.soulsFreedTotal = 0;
                data.version = 6;
            }

            // v6 -> v7 (Bloque 1 v0.6): migración combinada
            // Historia+Armas+UI. JsonUtility deja los campos
            // ausentes a default de tipo, no al inicializador,
            // así que los defaults seguros se escriben aquí
            // explícitamente. Moneda, equipo, cosméticos,
            // contratos activos (siguen pudiendo ser 2 hasta el
            // Bloque 3), Mara, almas legadas y campana no se
            // tocan; el saneado posterior sincroniza
            // maraFreed→soulsFreedIds/bodiesUnlockedIds y
            // bellBroken→storyAct 4.
            if (data.version == 6)
            {
                data.languageId = "es";
                // Veterano (ya bajó alguna vez) no repite intro
                // ni tutorial; nuevo sí los ve. Ambos siguen
                // repetibles desde Ajustes (Bloque 2).
                data.introSeen = data.runsPlayed > 0;
                data.tutorialSeen = data.runsPlayed > 0;
                data.leftHanded = false;
                data.joystickFixed = false;
                data.buttonScalePercent = 100;
                data.hudOpacityPercent = 100;
                data.textScalePercent = 100;
                data.aimAssistLevel = 1;
                data.holdToFire = true;
                data.vibrationEnabled = false;
                data.damageVignetteEnabled = true;
                data.screenShakePercent = 100;
                data.flashEffectsEnabled = true;
                data.damageNumbersEnabled = true;
                data.musicVolumePercent = 100;
                data.sfxVolumePercent = 100;
                data.soundSubtitlesEnabled = true;
                data.storyAct = 0;
                data.sealForjaStep = 0;
                data.sealArchivoStep = 0;
                data.sealJardinStep = 0;
                data.soulsFreedIds = Array.Empty<string>();
                data.bodiesUnlockedIds =
                    new[] { BodyCatalog.RatId };
                data.loreFoundIds = Array.Empty<string>();
                data.seenPhraseIds = Array.Empty<string>();
                data.lastPhraseGroupIds = Array.Empty<string>();
                data.lastPhraseKeys = Array.Empty<string>();
                data.missionParkedIds = Array.Empty<string>();
                data.missionParkedProgress = Array.Empty<int>();
                data.paidContractPaymentIds =
                    Array.Empty<string>();
                data.relicUnlocks = Array.Empty<string>();
                data.weaponPoolUnlocks = Array.Empty<string>();
                data.version = 7;
            }

            // v7 -> v8 (historia por capítulos v0.7.0):
            // aditiva, nace sin reliquias de capítulo; todo
            // lo demás intacto (campana rota legada sigue
            // post-final aunque falten reliquias).
            if (data.version == 7)
            {
                if (data.storyRelicIds == null)
                    data.storyRelicIds = Array.Empty<string>();
                data.version = 8;
            }

            error = null;
            return true;
        }
    }
}
