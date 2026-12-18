using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BulletCrypt.Core
{
    /// <summary>Patrón exótico (spec armas-distancia-30-v2).
    /// Gameplay lo ejecuta con primitivas existentes.</summary>
    public enum ExoticPattern { Chain, ChargedPierce, ChannelCone,
        Pierce, Homing, Fan, Guided, ConeChannel, BurstFan, Hail,
        ReturnFan, HomingCone, ReturnPierce, Boomerang, ConeBurst,
        HomingReturn, RootFan, ChannelHoming, ChargedFan,
        SplitChain, DelayedExplode, GroundReturn, RecoilBurst,
        ReturnDisc, ConePush, EchoShot, HomingMark }

    /// <summary>Elemento/estado sin resonancia propia
    /// (canon RENOMBRES-ETIQUETAS): solo estado.</summary>
    public enum ElementKind { None, Sobrecarga, Toxina, Frio,
        Salitre, Tension, Eco }

    /// <summary>30 armas exóticas aprobadas por Alvaro
    /// (2026-12-15). Oficio = resonancia; elemento = estado.
    /// DPS ~32 según ExoticDps; energía compartida.</summary>
    public static class ExoticWeapons
    {
        public static readonly ReadOnlyCollection<WeaponDef> All =
            new List<WeaponDef>
            {
                new WeaponDef("anguila-cobre", "Anguila de Cobre Viva", WeaponMode.Rapid, SoulTag.Aguja, 15f, 0.667f, 11f, 1, 7f, FloorStyle.Archivo, exotic: new ExoticInfo("rayo", ElementKind.Sobrecarga, ExoticPattern.Chain, 0f, 14f, 0.16f)),
                new WeaponDef("ojo-tormenta", "Ojo de la Tormenta Cautivo", WeaponMode.Charged, SoulTag.Aguja, 48f, 1.5f, 16f, 1, 9f, FloorStyle.Archivo, exotic: new ExoticInfo("rayo", ElementKind.Sobrecarga, ExoticPattern.ChargedPierce, 0f, 18f, 0.18f)),
                new WeaponDef("mano-tejedora-arcos", "Mano Tejedora de Arcos", WeaponMode.Beam, SoulTag.Campana, 1.375f, 0.125f, 1.625f, 3, 5.5f, FloorStyle.Taller, exotic: new ExoticInfo("rayo", ElementKind.Sobrecarga, ExoticPattern.ChannelCone, 50f, 0f, 0.16f)),
                new WeaponDef("serpiente-joya", "Serpiente-joya de la cripta", WeaponMode.Rapid, SoulTag.Aguja, 9f, 0.455f, 6f, 1, 7f, FloorStyle.Archivo, exotic: new ExoticInfo("veneno", ElementKind.Toxina, ExoticPattern.Pierce, 2f, 15f, 0.13f)),
                new WeaponDef("flor-carnivora", "Flor carnívora del brazo-raíz", WeaponMode.Burst, SoulTag.Raiz, 5f, 0.55f, 8f, 3, 6f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("veneno", ElementKind.Toxina, ExoticPattern.Homing, 24f, 9f, 0.15f)),
                new WeaponDef("escorpion-bronce", "Escorpión de bronce vivo", WeaponMode.Spread, SoulTag.Hueso, 6f, 0.7f, 9f, 3, 5f, FloorStyle.Catacumbas, exotic: new ExoticInfo("veneno", ElementKind.Toxina, ExoticPattern.Fan, 36f, 12f, 0.13f)),
                new WeaponDef("corazon-fragua-viva", "Corazón de la Fragua Viva", WeaponMode.Rapid, SoulTag.Brasa, 16f, 0.5f, 6f, 1, 6.5f, FloorStyle.Forja, exotic: new ExoticInfo("brasa", ElementKind.None, ExoticPattern.Guided, 0f, 10f, 0.18f)),
                new WeaponDef("salamandra-escoria", "Salamandra de Escoria", WeaponMode.Beam, SoulTag.Brasa, 3.75f, 0.125f, 1.75f, 1, 3.2f, FloorStyle.Forja, exotic: new ExoticInfo("brasa", ElementKind.None, ExoticPattern.ConeChannel, 35f, 0f, 0.2f)),
                new WeaponDef("corona-sol-cautivo", "Corona del Sol Cautivo", WeaponMode.Spread, SoulTag.Brasa, 12f, 1.1f, 14f, 3, 8f, FloorStyle.Forja, exotic: new ExoticInfo("brasa", ElementKind.None, ExoticPattern.BurstFan, 14f, 16f, 0.14f)),
                new WeaponDef("ciervo-primera-escarcha", "Ciervo de la Primera Escarcha", WeaponMode.Spread, SoulTag.Raiz, 5f, 0.77f, 10f, 5, 5.5f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("escarcha", ElementKind.Frio, ExoticPattern.Fan, 35f, 12f, 0.12f)),
                new WeaponDef("ojo-glacial", "Ojo Glacial del Nicho", WeaponMode.Charged, SoulTag.Sombra, 30f, 0.95f, 14f, 1, 8f, FloorStyle.CriptaBaja, exotic: new ExoticInfo("escarcha", ElementKind.Frio, ExoticPattern.ChargedPierce, 0f, 16f, 0.18f)),
                new WeaponDef("medusa-nevera", "Medusa de la Nevera Hundida", WeaponMode.Spread, SoulTag.Raiz, 4f, 0.5f, 8f, 4, 4.5f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("escarcha", ElementKind.Frio, ExoticPattern.Hail, 40f, 9f, 0.14f)),
                new WeaponDef("cuervo-tinta", "Cuervo de Tinta Viva", WeaponMode.Spread, SoulTag.Sombra, 5f, 0.85f, 9f, 3, 6f, FloorStyle.CriptaBaja, exotic: new ExoticInfo("tinta-sombra", ElementKind.None, ExoticPattern.ReturnFan, 22f, 11f, 0.14f)),
                new WeaponDef("libro-mastica-nombres", "Libro que Mastica Nombres", WeaponMode.Burst, SoulTag.Sombra, 4f, 0.62f, 8f, 5, 6f, FloorStyle.Archivo, exotic: new ExoticInfo("tinta-sombra", ElementKind.None, ExoticPattern.HomingCone, 30f, 10f, 0.13f)),
                new WeaponDef("espejo-otro-yo", "Espejo del Otro Yo", WeaponMode.Rapid, SoulTag.Sombra, 18f, 0.95f, 11f, 1, 7f, FloorStyle.CriptaBaja, exotic: new ExoticInfo("tinta-sombra", ElementKind.None, ExoticPattern.ReturnPierce, 0f, 11f, 0.2f)),
                new WeaponDef("columna-sierpe", "Columna de la Sierpe Muerta", WeaponMode.Rapid, SoulTag.Hueso, 7f, 0.8f, 6f, 2, 6f, FloorStyle.Catacumbas, exotic: new ExoticInfo("hueso", ElementKind.None, ExoticPattern.Boomerang, 26f, 11f, 0.16f)),
                new WeaponDef("craneo-bestia", "Cráneo Cámara de la Bestia", WeaponMode.Spread, SoulTag.Hueso, 5f, 0.95f, 11f, 6, 4.5f, FloorStyle.Catacumbas, exotic: new ExoticInfo("hueso", ElementKind.None, ExoticPattern.ConeBurst, 26f, 12f, 0.12f)),
                new WeaponDef("mano-sepulturero-gigante", "Mano del Sepulturero Gigante", WeaponMode.Spread, SoulTag.Hueso, 6f, 0.85f, 8f, 3, 6f, FloorStyle.Catacumbas, exotic: new ExoticInfo("hueso", ElementKind.None, ExoticPattern.HomingReturn, 34f, 10f, 0.15f)),
                new WeaponDef("bonsai-guante", "Bonsái del Guante", WeaponMode.Spread, SoulTag.Raiz, 8f, 0.75f, 7f, 3, 6f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("raiz", ElementKind.None, ExoticPattern.RootFan, 20f, 12f, 0.13f)),
                new WeaponDef("orquidea-calavera", "Orquídea Calavera", WeaponMode.Beam, SoulTag.Raiz, 4f, 0.125f, 1.5f, 1, 5.5f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("raiz", ElementKind.None, ExoticPattern.ChannelHoming, 40f, 0f, 0.16f)),
                new WeaponDef("bestia-raiz", "Bestia-Raíz de Cuernos", WeaponMode.Charged, SoulTag.Raiz, 16f, 1.45f, 14f, 3, 7f, FloorStyle.JardinDeCeniza, exotic: new ExoticInfo("raiz", ElementKind.None, ExoticPattern.ChargedFan, 26f, 14f, 0.15f)),
                new WeaponDef("pez-abismo-sal", "Pez del Abismo de Sal", WeaponMode.Rapid, SoulTag.Aguja, 10f, 0.55f, 7f, 1, 7f, FloorStyle.Archivo, exotic: new ExoticInfo("sal-cristal", ElementKind.Salitre, ExoticPattern.SplitChain, 0f, 14f, 0.15f)),
                new WeaponDef("geoda-corazon-viuda", "Geoda-Corazón de la Viuda", WeaponMode.Rapid, SoulTag.Hueso, 5f, 0.62f, 9f, 1, 6.5f, FloorStyle.Catacumbas, exotic: new ExoticInfo("sal-cristal", ElementKind.Salitre, ExoticPattern.DelayedExplode, 0f, 11f, 0.16f)),
                new WeaponDef("ojo-sal-anillos", "Ojo de Sal de los Anillos", WeaponMode.Charged, SoulTag.Campana, 40f, 1.35f, 12f, 1, 8f, FloorStyle.Taller, exotic: new ExoticInfo("sal-cristal", ElementKind.Salitre, ExoticPattern.ChargedPierce, 0f, 16f, 0.18f)),
                new WeaponDef("arana-relojera", "Araña Relojera del Taller", WeaponMode.Rapid, SoulTag.Hueso, 9f, 1f, 12f, 2, 6f, FloorStyle.Taller, exotic: new ExoticInfo("bronce", ElementKind.Tension, ExoticPattern.GroundReturn, 24f, 8f, 0.17f)),
                new WeaponDef("corazon-relojeria-muerta", "Corazón de Relojería Muerta", WeaponMode.Burst, SoulTag.Brasa, 16f, 1f, 10f, 2, 6.5f, FloorStyle.Forja, exotic: new ExoticInfo("bronce", ElementKind.Tension, ExoticPattern.RecoilBurst, 4f, 13f, 0.16f)),
                new WeaponDef("anillos-eje-muerto", "Anillos del Eje Muerto", WeaponMode.Rapid, SoulTag.Hueso, 11f, 0.69f, 9f, 1, 6.5f, FloorStyle.Taller, exotic: new ExoticInfo("bronce", ElementKind.Tension, ExoticPattern.ReturnDisc, 0f, 12f, 0.17f)),
                new WeaponDef("caracola-abismo", "Caracola del Abismo que Grita", WeaponMode.Spread, SoulTag.Campana, 16f, 0.5f, 9f, 1, 3.5f, FloorStyle.Taller, exotic: new ExoticInfo("eco-alma", ElementKind.Eco, ExoticPattern.ConePush, 70f, 0f, 0.22f)),
                new WeaponDef("gemelo-dispara-dos-veces", "Gemelo que Dispara Dos Veces", WeaponMode.Rapid, SoulTag.Aguja, 20f, 1f, 10f, 1, 8f, FloorStyle.Archivo, exotic: new ExoticInfo("eco-alma", ElementKind.Eco, ExoticPattern.EchoShot, 0f, 15f, 0.14f)),
                new WeaponDef("enjambre-almas", "Enjambre de Almas en Jaula de Costillas", WeaponMode.Rapid, SoulTag.Sombra, 14f, 0.435f, 7f, 1, 7f, FloorStyle.CriptaBaja, exotic: new ExoticInfo("eco-alma", ElementKind.Eco, ExoticPattern.HomingMark, 0f, 9f, 0.17f)),
            }.AsReadOnly();

        public static WeaponDef Find(string id)
        {
            foreach (WeaponDef def in All)
                if (def.Id == id) return def;
            return null;
        }

        // ---- Constantes de patrón compartidas código/DPS ----
        // Gameplay ejecuta estos números y ExoticDps los mide:
        // una sola fuente, sin fórmula inventada aparte.

        /// <summary>Caída de la cadena Anguila por salto.</summary>
        public static readonly float[] ChainFalloff =
            { 1f, 0.7f, 0.5f, 0.35f, 0.25f };
        /// <summary>Daño de cada refractado del Pez.</summary>
        public const float SplitBranchDamage = 5f;
        /// <summary>Detonación de la Geoda clavada.</summary>
        public const float GeodeDetonationDamage = 15f;
        /// <summary>Eco del Gemelo a 0,6 s.</summary>
        public const float TwinEchoDamage = 12f;
        /// <summary>Raíz del Bonsái cada 4.º disparo.</summary>
        public const float BonsaiRootDamage = 10f;

        /// <summary>Factor de daño de la vuelta por arma
        /// (spec: Cuervo 4/7, Columna 5/7, Mano 3/6,
        /// Araña 7/9, Espejo 12/18, Anillos 11/11).</summary>
        public static float ReturnDamageFactor(WeaponDef def)
        {
            switch (def != null ? def.Id : null)
            {
                case "cuervo-tinta": return 0.65f;
                case "columna-sierpe": return 0.71f;
                case "mano-sepulturero-gigante": return 0.5f;
                case "arana-relojera": return 0.78f;
                case "espejo-otro-yo": return 0.67f;
                case "anillos-eje-muerto": return 1f;
                default: return 0.65f;
            }
        }

        /// <summary>Épica multipellet: daño por pellet
        /// reducido para que el total no duplique gratis
        /// (B4). Escorpión paga energía doble (spec) y
        /// conserva daño: factor 1 con coste ×2.</summary>
        public static float EpicPelletDamageFactor(
            WeaponDef def)
        {
            switch (def != null ? def.Id : null)
            {
                case "escorpion-bronce": return 1f;
                case "cuervo-tinta": return 0.65f;
                case "columna-sierpe": return 0.65f;
                case "craneo-bestia": return 0.62f;
                case "medusa-nevera": return 0.65f;
                case "anillos-eje-muerto": return 0.55f;
                case "espejo-otro-yo": return 0.7f;
                case "corazon-fragua-viva": return 0.65f;
                case "mano-sepulturero-gigante": return 0.72f;
                case "ojo-tormenta": return 0.7f;
                default: return 1f;
            }
        }

        public static float EpicEnergyFactor(WeaponDef def) =>
            def != null && def.Id == "escorpion-bronce"
                ? 2f : 1f;

        // ---- Cargadas: toque y carga según spec ----
        public static float ChargeSeconds(WeaponDef def) =>
            def != null && def.Id == "bestia-raiz" ? 1f : 0.9f;

        public static float TapDamage(WeaponDef def)
        {
            switch (def != null ? def.Id : null)
            {
                case "ojo-sal-anillos": return 7f;
                case "bestia-raiz": return 16f;
                default: return 10f;
            }
        }

        public static float TapEnergy(WeaponDef def)
        {
            switch (def != null ? def.Id : null)
            {
                case "ojo-sal-anillos": return 4f;
                default: return 6f;
            }
        }

        public static float TapCooldown(WeaponDef def)
        {
            switch (def != null ? def.Id : null)
            {
                case "ojo-sal-anillos": return 0.4f;
                case "ojo-glacial": return 1f;
                case "bestia-raiz": return 0.65f;
                default: return 0.5f;
            }
        }

        /// <summary>Ciclo real de una cargada: carga +
        /// cooldown tras soltar, con el suelo de cooldown
        /// 0,25 s que aplica ReleaseChargedShot. Ojo Glacial:
        /// 0,9 + máx(0,25; 0,95−0,9) = 1,15 s, no su Interval
        /// 0,95; el resto, carga + (Interval−carga).</summary>
        public static float ChargedCycleSeconds(WeaponDef def)
        {
            float charge = ChargeSeconds(def);
            float cooldown = def.Interval - charge;
            if (cooldown < 0.25f) cooldown = 0.25f;
            return charge + cooldown;
        }

        /// <summary>DPS del patrón en su situación de diseño,
        /// medido con el ciclo real: en cargadas, carga +
        /// cooldown real (ChargedCycleSeconds); en
        /// canalizadas, tick real. Cadena/fila cuentan el
        /// grupo que la spec premia (flojas contra uno, a
        /// propósito); retorno ida+vuelta con su factor;
        /// Mano total con 3 objetivos (11/s por objetivo).
        /// No incluye DoT de estado ni límite de energía
        /// compartida (regen 12/s), que recorta el sostenido
        /// de todas por igual.</summary>
        public static float ExoticDps(WeaponDef def)
        {
            if (def == null || def.Exotic == null) return 0f;
            float perShot = def.Damage * def.Pellets;
            switch (def.Exotic.Pattern)
            {
                case ExoticPattern.Chain:
                    float chain = 0f;
                    for (int i = 0; i <= 3; i++)
                        chain += ChainFalloff[i];
                    return def.Damage * chain / def.Interval;
                case ExoticPattern.SplitChain:
                    return (def.Damage +
                        2f * SplitBranchDamage) / def.Interval;
                case ExoticPattern.Pierce:
                    // Fila de 2 perforados (spec Serpiente).
                    return def.Damage * 2f / def.Interval;
                case ExoticPattern.DelayedExplode:
                    // Geoda: la esquirla aplica Salitre al
                    // clavarse y su detonación cobra el +20%
                    // de su propio Salitre (15 → 18).
                    return (def.Damage +
                        GeodeDetonationDamage * 1.2f) /
                        def.Interval;
                case ExoticPattern.ChargedPierce:
                case ExoticPattern.ChargedFan:
                    // Cargadas por su ciclo real, no por
                    // Interval (Ojo Glacial 1,15 s).
                    return perShot /
                        ChargedCycleSeconds(def);
                case ExoticPattern.ReturnFan:
                case ExoticPattern.Boomerang:
                case ExoticPattern.HomingReturn:
                case ExoticPattern.GroundReturn:
                case ExoticPattern.ReturnPierce:
                case ExoticPattern.ReturnDisc:
                    return perShot *
                        (1f + ReturnDamageFactor(def)) /
                        def.Interval;
                case ExoticPattern.EchoShot:
                    return (def.Damage + TwinEchoDamage) /
                        def.Interval;
                case ExoticPattern.RootFan:
                    return perShot / def.Interval +
                        BonsaiRootDamage / (def.Interval * 4f);
                case ExoticPattern.ConeChannel:
                    // Salamandra: rampa a calor máximo y
                    // ventilación 1,2 s tras 3 s (spec):
                    // media del ciclo completo.
                    float rampAvg = 1f + 0.3f;
                    return def.Damage / def.Interval *
                        rampAvg * 3f / 4.2f;
                default:
                    // Canalizadas por tick (Mano: total 3) y
                    // patrones directos por Interval.
                    // Veneno: DoT medio de Toxina (~3 pilas
                    // sostenidas × 2/s) sobre el daño directo,
                    // que la spec deja por debajo de 32.
                    float dps = perShot / def.Interval;
                    if (def.Exotic.Element == ElementKind.Toxina)
                        dps += 6f;
                    return dps;
            }
        }
    }
}
