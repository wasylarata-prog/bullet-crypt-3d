using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>
    /// Banco de frases narrativas aprobado (139 frases con
    /// clave, ES; EN llega por localización cuando toque:
    /// hoy la frase ES es el texto canónico y la UI ES/EN
    /// vive en UiStrings). Generado por
    /// tools/generate_phrase_bank.py desde
    /// banco-de-frases.md: no editar a mano.
    ///
    /// Rotación: las variantes de un grupo (death, shop.greet,
    /// soul.minor.freed...) rotan sin repetir la última
    /// mostrada, guardada en el perfil v7
    /// (lastPhraseGroupIds/lastPhraseKeys) vía
    /// ProfileProgress.MarkPhraseSeen. Ninguna frase bloquea
    /// más de 3 s: son avisos, no cinemáticas.
    /// </summary>
    public static class PhraseBank
    {
        private static readonly Dictionary<string, string>
            Phrases = new Dictionary<string, string>
        {
            { "intro.1", "Vespera no murió. La encerraron." },
            { "intro.2", "Cien años abajo. Una rata. Una grieta. Fuera." },
            { "intro.3", "Libera las almas. Rompe la campana. Devuelve la ciudad." },
            { "tutorial.mover", "La rata conoce el camino. Muévete." },
            { "tutorial.disparar", "Apunta. La cripta escucha." },
            { "tutorial.esquivar", "Cuando suene el tañido, esquiva." },
            { "tutorial.grieta", "Por ahí solo pasa una rata. Por eso eres tú." },
            { "tutorial.objetivo", "Sigue la luz. Alguien sigue encerrado." },
            { "objective.mara", "Libera el alma de Mara" },
            { "objective.seal.forja", "Rompe el sello de la Forja" },
            { "objective.seal.archivo", "Rompe el sello del Archivo" },
            { "objective.seal.jardin", "Rompe el sello del Jardín" },
            { "objective.catacumbas", "Cruza las Catacumbas" },
            { "objective.floor.choose", "Elige el siguiente piso" },
            { "objective.floor.current", "{piso} · Sala {sala}/6" },
            { "objective.floor.seal", "Rompe el sello de {piso}" },
            { "objective.camara", "La Cámara de la Campana está abierta" },
            { "objective.contract", "Elige un contrato" },
            { "objective.vespera", "Vespera despierta: {porcentaje}%" },
            { "floor.forja.enter", "La Forja sigue trabajando. Para él." },
            { "floor.archivo.enter", "Aquí borran nombres. Camina despacio." },
            { "floor.jardin.enter", "Huele a lluvia y a ceniza dulce." },
            { "floor.catacumbas.enter", "Cada nicho fue un vecino." },
            { "floor.taller.enter", "El Taller sigue fabricando para Tollan." },
            { "floor.cripta_baja.enter", "Abajo del todo, las llaves tienen dueño." },
            { "floor.descend", "Un sello menos. Elige cómo seguir bajando." },
            { "floor.camara.enter", "La campana respira. Tú también. Todavía." },
            { "seal.guide.found", "Un alma guía. Escúchala una frase." },
            { "seal.mechanism.progress", "El mecanismo cede: {hechos}/3" },
            { "seal.mechanism.done", "El sello se agrieta. Falta su carcelero." },
            { "seal.forja.broken", "La forja respira. Vespera recuerda el fuego." },
            { "seal.archivo.broken", "Los nombres vuelven. Tollan ya no puede borrarlos." },
            { "seal.jardin.broken", "Algo crece entre la ceniza. No es un monstruo." },
            { "seal.all_broken", "Tres sellos rotos. La Cámara está abierta." },
            { "miniboss.bestia.intro", "La Bestia de Escoria huele tu miedo. Y tu Rat Coin." },
            { "miniboss.bestia.phase2", "La escoria se abre. Dentro hay fuego viejo." },
            { "miniboss.bestia.down", "La Bestia duerme. La Forja, no." },
            { "miniboss.capataz.intro", "El Capataz cuenta tus manos. Le faltan dos." },
            { "miniboss.capataz.phase2", "Cuatro manos, cuatro herramientas, cero paciencia." },
            { "miniboss.capataz.down", "Turno terminado, Capataz." },
            { "miniboss.escriba.intro", "El Escriba Sin Ojos ya escribió tu final. Táchalo." },
            { "miniboss.escriba.phase2", "Las alas se abren. La tinta arde." },
            { "miniboss.escriba.down", "Punto final. Esta vez lo pones tú." },
            { "miniboss.madre.intro", "La Madre de Espinas protege su jardín. Tú eres la plaga." },
            { "miniboss.madre.phase2", "El capullo se abre. No es una flor." },
            { "miniboss.madre.down", "Las espinas bajan. Odilia respira." },
            { "miniboss.sierpe.intro", "La Sierpe de los Nichos cierra el cerco." },
            { "miniboss.sierpe.phase2", "Los nichos se abren. Salen los que esperaban." },
            { "miniboss.sierpe.down", "Los nichos quedan en silencio. Por fin." },
            { "miniboss.carcelero.intro", "El Carcelero Hundido tiene todas las llaves. Menos una." },
            { "miniboss.carcelero.phase2", "Las almas orbitan. Quieren salir." },
            { "miniboss.carcelero.down", "La Cripta Baja ya no tiene dueño." },
            { "death.1", "La campana te cobró la mitad. Lo demás es tuyo." },
            { "death.2", "Otra vez la rata. Otra vez la grieta." },
            { "death.3", "Tu alma sigue libre. Eso ya es ganar algo." },
            { "death.4", "Vespera esperó cien años. Puede esperar una bajada más." },
            { "death.contract_done", "Tollan cuenta tus monedas. Que cuente también esto." },
            { "death.contract_paid", "El contrato ya se pagó. Ni la muerte lo toca." },
            { "death.forja", "La Forja te devuelve chamuscado, pero entero de alma." },
            { "death.archivo", "Tu nombre sigue sin estar. Tu alma, sí." },
            { "death.jardin", "Odilia deja una flor en tu sitio. Vuelve por ella." },
            { "death.catacumbas", "Bruno te cuenta entre los que vuelven. No entre los muertos." },
            { "death.camara", "Tan cerca que la campana se enfadó." },
            { "death.tollan.1", "Tollan sonríe con la campana. Se le oye." },
            { "death.tollan.2", "Una rata menos, dice. Se equivoca otra vez." },
            { "revive.offer", "¿Una vez más? La campana acepta tratos." },
            { "revive.done", "De vuelta. Que no se acostumbre." },
            { "victory.run", "Bajada limpia. Vespera lo nota." },
            { "victory.seal", "Un sello menos. Una calle más despierta." },
            { "victory.soul", "Un alma volvió a casa. Una ventana se encendió." },
            { "victory.contract", "Contrato cumplido: +{pago} Rat Coin, guardado." },
            { "summary.permanent", "Esto ya nadie te lo quita." },
            { "contract.offer", "Tres trabajos. Elige uno. Paga al instante." },
            { "contract.accepted", "Contrato aceptado. A trabajar, mensajero." },
            { "contract.progress", "Contrato: {hechos}/{total} · {pago} Rat Coin" },
            { "contract.done", "Cumplido. +{pago} Rat Coin, guardado al instante." },
            { "contract.void", "Contrato anulado. La próxima bajada será." },
            { "contract.abandon", "¿Abandonar? El progreso se pierde." },
            { "contract.forja.flavor", "Mara paga. Tollan se enfada. Todos ganan menos Tollan." },
            { "contract.archivo.flavor", "Sabela quiere sus nombres de vuelta." },
            { "contract.jardin.flavor", "Algo crece entre la ceniza. Ayúdalo." },
            { "contract.catacumbas.flavor", "Bruno conoce cada nombre. Faltan algunos." },
            { "shop.greet.1", "Rat Coin, querido. Los muertos no dan crédito." },
            { "shop.greet.2", "Pasa, mensajero. Abajo todo se vende, menos la salida." },
            { "shop.choice", "¿Curación o arma? Una de las dos te va a faltar." },
            { "shop.buy.heal", "Curación vendida. Que dure más que la anterior." },
            { "shop.buy.weapon", "Buena elección. Tollan la va a odiar." },
            { "shop.buy.key", "Una llave. Las puertas de aquí tienen memoria." },
            { "shop.no_money", "Sin Rat Coin no hay trato. Ni para una rata simpática." },
            { "shop.leave", "Vuelve vivo. Los clientes muertos pagan peor." },
            { "shop.tollan", "Si ves a Tollan, dile que me debe cien años de alquiler." },
            { "shop.after_seal", "¿Un sello roto? Suben los precios de la esperanza." },
            { "npc.mara.arrive", "¿Una rata con mi arma? …Está bien. Dispara mejor que Tollan." },
            { "npc.mara.service", "Trae Rat Coin y te dejo el arma cantando." },
            { "npc.mara.after_seal", "La forja ya no trabaja para él. Se nota en el humo." },
            { "npc.sabela.arrive", "Tu nombre no está. Lo busqué cien años. Perdón." },
            { "npc.sabela.service", "Un secreto por aquí, otro por allá. Yo no he dicho nada." },
            { "npc.sabela.after_seal", "Cada nombre que vuelve es una puerta que Tollan pierde." },
            { "npc.ivo.unlock", "Escucha: grave, agudo, doble. Tollan siempre avisa. Yo ya no." },
            { "npc.ivo.camp", "Tocar la campana para avisar, no para encerrar. Eso era el trabajo." },
            { "npc.ivo.after_seal", "El ritmo se le rompe. Se le oye en los tañidos." },
            { "npc.odilia.arrive", "Ven, rata valiente. Hasta las almas necesitan venda." },
            { "npc.odilia.service", "Una flor para la herida, otra para el miedo." },
            { "npc.odilia.after_seal", "¿Lo hueles? La ciudad vuelve a oler a algo." },
            { "npc.bruno.arrive", "Cien años contando muertos y llegas tú, que no cuentas." },
            { "npc.bruno.service", "Este atajo lo cavé yo. Tollan ni lo huele." },
            { "npc.bruno.after_seal", "Cada nombre en la piedra es uno menos en su campana." },
            { "body.mara.unlock", "Cuerpo de Mara: la armera que vio robar la bala." },
            { "body.ivo.unlock", "Cuerpo de Ivo: se mueve a contratiempo de la campana." },
            { "body.bruno.unlock", "Cuerpo de Bruno: la cripta lo reconoce como de la casa." },
            { "body.vesperano.unlock", "Cuerpo del Vesperano: la ciudad entera, de pie." },
            { "body.rat.reminder", "La rata sigue aquí. Ya no es una prisión." },
            { "soul.minor.freed.1", "{nombre} volvió a casa. Una ventana se encendió." },
            { "soul.minor.freed.2", "{nombre} ya no trabaja para Tollan." },
            { "soul.minor.freed.3", "Vespera recuerda a {nombre}. Tollan, cada vez menos." },
            { "tollan.taunt.camp", "Una rata suelta en mi ciudad…" },
            { "tollan.taunt.weak", "¡Mis almas! ¡Mis calles! ¡Mías!" },
            { "tollan.intro", "El mensajero. Cien años y sigues entregando problemas." },
            { "tollan.phase1", "Una rata. Cien años y sigues siendo una rata." },
            { "tollan.phase2", "¡La ciudad es mía! ¡Cada alma, mía!" },
            { "tollan.voices", "¿Esas voces? ¡Silencio! ¡Yo os di eternidad!" },
            { "tollan.down", "Sin campana… ¿quién manda en Vespera?" },
            { "final.bullet.fall", "La Última Bala cayó de la campana." },
            { "final.bullet.line", "La Última Bala no mata personas. Mata pactos." },
            { "final.bullet.aim", "Apunta a la campana. Tú disparas." },
            { "final.bell.break", "La campana se rompió. Las almas suben." },
            { "final.vespera", "Vespera despierta." },
            { "final.memorial", "En el memorial hay un hueco sin nombre. Escribes: Vesperano." },
            { "final.tollan.camp", "Grave: viene tormenta. Agudo: viene gente. Doble: …vienes tú. Perdón. Costumbre." },
            { "post.contracts", "Vespera despierta, pero la cripta sigue teniendo trabajo." },
            { "post.tanido.unlock", "Tañido nuevo: la cripta se agita más. Tú eliges el riesgo." },
            { "post.eco.intro", "Un eco con dientes. No es él, pero muerde igual." },
            { "post.vera.camp", "Puesto nuevo en Vespera. Ahora sí pago alquiler. Qué disgusto." },
            { "post.vespera.full", "Todas las ventanas encendidas. La ciudad volvió." },
            { "camp.start", "Una hoguera, una rata y una ciudad encerrada." },
            { "camp.first_soul", "Ya no estás solo en el campamento." },
            { "camp.half", "Media Vespera despierta. Se oyen calles." },
            { "camp.almost", "Queda poco. Tollan lo sabe. Se le oye nervioso." },
            { "camp.after_final", "El campamento ya es un barrio. Buen trabajo, mensajero." },
            { "seal.catacumbas.broken", "Los nichos descansan. Bruno cuenta nombres, no muertos." },
            { "seal.taller.broken", "El Taller se detiene. Tollan se queda sin manos." },
            { "seal.cripta_baja.broken", "La Cripta Baja abre sus llaves. Ya no tienen dueño." },
            { "objective.seal.catacumbas", "Rompe el sello de las Catacumbas" },
            { "objective.seal.taller", "Rompe el sello del Taller" },
            { "objective.seal.cripta_baja", "Rompe el sello de la Cripta Baja" },
            // Expansión v0.6.7.
            { "objective.seal.acueducto", "Rompe el sello del Acueducto Ahogado" },
            { "objective.seal.bazar", "Rompe el sello del Bazar Sepultado" },
            { "objective.seal.salina", "Rompe el sello de la Salina de Lágrimas" },
            { "objective.seal.observatorio", "Rompe el sello del Observatorio Hundido" },
            { "objective.seal.nevera", "Rompe el sello de la Nevera de la Ciudad" },
            { "objective.seal.teatro", "Rompe el sello del Teatro Hundido" },
            { "objective.seal.termas", "Rompe el sello de las Termas de Vapor" },
            { "objective.seal.astillero", "Rompe el sello del Astillero Seco" },
            { "objective.seal.colmenar", "Rompe el sello del Colmenar de Cera" },
            { "objective.seal.mina", "Rompe el sello de la Mina de Carbón Vivo" },
            { "floor.acueducto.enter", "El agua recuerda cada cadena que la cerró." },
            { "floor.bazar.enter", "Todo tiene precio. Incluso salir." },
            { "floor.salina.enter", "La sal guarda lágrimas que no se secaron." },
            { "floor.observatorio.enter", "Aquí miraban Vespera. Ahora Vespera mira de vuelta." },
            { "floor.nevera.enter", "El frío conserva. También encierra." },
            { "floor.teatro.enter", "La función sigue aunque no quede público." },
            { "floor.termas.enter", "El vapor esconde manos que ya no están." },
            { "floor.astillero.enter", "Barcos sin mar. Tripulaciones sin puerto." },
            { "floor.colmenar.enter", "La cera huele a miel y a encierro." },
            { "floor.mina.enter", "El carbón arde solo. Alguien lo alimenta." },
            { "seal.acueducto.broken", "El agua vuelve a correr. Vespera respira." },
            { "seal.bazar.broken", "El Bazar cierra. Nadie debe nada." },
            { "seal.salina.broken", "La sal se disuelve. Las lágrimas, por fin, caen." },
            { "seal.observatorio.broken", "El lente se abre. Vespera vuelve a verse." },
            { "seal.nevera.broken", "El hielo cede. La ciudad recuerda el verano." },
            { "seal.teatro.broken", "Telón. La última función terminó." },
            { "seal.termas.broken", "El vapor se levanta. Debajo había una calle." },
            { "seal.astillero.broken", "Un barco menos varado. Una tripulación libre." },
            { "seal.colmenar.broken", "La cera se ablanda. Las alas vuelven." },
            { "seal.mina.broken", "La veta se apaga. El carbón descansa." },
            { "death.acueducto", "El agua te devuelve a la orilla. Otra vez." },
            { "death.bazar", "El Bazar cobra. Tú pagas con la vuelta." },
            { "death.salina", "La sal escuece. Vuelve cuando seque." },
            { "death.observatorio", "Las estrellas no parpadean. Tú sí." },
            { "death.nevera", "El frío te guarda un sitio. No lo aceptes." },
            { "death.teatro", "Aplausos vacíos. Repite la escena." },
            { "death.termas", "El vapor te suelta. Respira y vuelve." },
            { "death.astillero", "La marea no llega. Tú sí volverás." },
            { "death.colmenar", "La cera te suelta despacio." },
            { "death.mina", "El carbón guarda tu calor un rato." },
            { "miniboss.compuerta.intro", "La Compuerta Viviente decide quién pasa. Hoy no tú." },
            { "miniboss.compuerta.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.compuerta.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.tasador.intro", "El Tasador ya puso precio a tu alma." },
            { "miniboss.tasador.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.tasador.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.viuda.intro", "La Viuda cuenta lágrimas. Le falta una." },
            { "miniboss.viuda.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.viuda.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.vigia.intro", "El Vigía de Cristal te vio venir hace cien años." },
            { "miniboss.vigia.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.vigia.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.carnicero.intro", "El Carnicero afila el frío." },
            { "miniboss.carnicero.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.carnicero.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.apuntador.intro", "El Apuntador susurra tu final. No lo sigas." },
            { "miniboss.apuntador.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.apuntador.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.matrona.intro", "La Matrona de Vapor cobra en respiraciones." },
            { "miniboss.matrona.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.matrona.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.capitan.intro", "El Capitán no abandona su barco seco." },
            { "miniboss.capitan.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.capitan.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.reina.intro", "La Reina zumba. El colmenar obedece." },
            { "miniboss.reina.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.reina.down", "Cayó. El sello queda sin carcelero." },
            { "miniboss.veta.intro", "La Veta Madre arde por dentro." },
            { "miniboss.veta.phase2", "Su segunda fase se abre. La campana lo nota." },
            { "miniboss.veta.down", "Cayó. El sello queda sin carcelero." },
        };

        private static readonly ReadOnlyCollection<string>
            KeysView = new ReadOnlyCollection<string>(
                new List<string>(Phrases.Keys));

        public static IReadOnlyList<string> AllKeys => KeysView;

        /// <summary>Texto de la clave, o null si no existe
        /// (toda clave usada en código debe existir: test).</summary>
        public static string Get(string key)
        {
            string text;
            return key != null &&
                   Phrases.TryGetValue(key, out text)
                ? text : null;
        }

        /// <summary>Claves variantes de un grupo: la clave
        /// exacta si existe, o las numeradas grupo.1, grupo.2…
        /// en orden.</summary>
        public static List<string> VariantKeys(string group)
        {
            var keys = new List<string>();
            if (string.IsNullOrEmpty(group))
                return keys;
            if (Phrases.ContainsKey(group))
                keys.Add(group);
            for (int i = 1; i <= 12; i++)
            {
                string key = group + "." + i;
                if (Phrases.ContainsKey(key))
                    keys.Add(key);
            }
            return keys;
        }

        /// <summary>
        /// Elige la siguiente variante del grupo sin repetir
        /// la última mostrada (perfil): rota en orden desde
        /// la última, determinista y sin reloj. El llamante
        /// marca con ProfileProgress.MarkPhraseSeen y guarda.
        /// Null si el grupo no existe.
        /// </summary>
        public static string PickVariantKey(
            ProfileData profile, string group)
        {
            List<string> keys = VariantKeys(group);
            if (keys.Count == 0)
                return null;
            if (keys.Count == 1)
                return keys[0];
            string last = null;
            if (profile != null &&
                profile.lastPhraseGroupIds != null)
            {
                int index = System.Array.IndexOf(
                    profile.lastPhraseGroupIds, group);
                if (index >= 0 &&
                    profile.lastPhraseKeys != null &&
                    index < profile.lastPhraseKeys.Length)
                    last = profile.lastPhraseKeys[index];
            }
            int lastIndex = last != null
                ? keys.IndexOf(last) : -1;
            return keys[(lastIndex + 1) % keys.Count];
        }

        /// <summary>Frase lista para mostrar: variante sin
        /// repetir + huecos {pago}/{piso}/{sala}/{nombre}
        /// rellenos por el llamante.</summary>
        public static string PickVariant(
            ProfileData profile, string group)
        {
            string key = PickVariantKey(profile, group);
            return key != null ? Phrases[key] : null;
        }
    }
}
