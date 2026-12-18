using System;
using System.Collections.Generic;
using BulletCrypt.Gameplay;
using UnityEngine;

namespace BulletCrypt.Presentation
{
    /// <summary>
    /// Sonidos generados por código (sin assets externos): senos con
    /// envolvente, barridos de frecuencia, ruido filtrado y un arpegio.
    /// Pool de AudioSources para solapar cues, con techos de voces
    /// por cue y global (fase 4 v0.4, VoiceGate): impactos,
    /// muertes y monedas no se solapan hasta chillar y el tañido
    /// nunca queda tapado.
    /// </summary>
    public sealed class AudioSynth : MonoBehaviour, ISoundPlayer
    {
        private const int SampleRate = 44100;
        private const int PoolSize = 12;

        private readonly Dictionary<string, AudioClip> _clips =
            new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _volumes =
            new Dictionary<string, float>();
        private AudioSource[] _pool;
        private int _nextSource;
        private float _sfxVolume = 1f;
        private float _musicVolume = 1f;
        private readonly VoiceGate _voiceGate = new VoiceGate();

        private void Awake()
        {
            _pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var sourceObject = new GameObject("AudioSource_" + i);
                sourceObject.transform.SetParent(transform, false);
                _pool[i] = sourceObject.AddComponent<AudioSource>();
                _pool[i].playOnAwake = false;
            }
            BuildClips();
        }

        public void Play(string cue)
        {
            if (string.IsNullOrEmpty(cue) || _pool == null)
                return;
            if (!_clips.TryGetValue(cue, out AudioClip clip) || clip == null)
                return;
            // Techos de voces (fase 4) con reloj no escalado: el
            // hit-stop no alarga ni acorta los cues.
            if (!_voiceGate.TryPlay(cue, Time.unscaledTime,
                    clip.length))
                return;

            AudioSource source = NextFreeSource();
            source.clip = clip;
            source.volume = (_volumes.TryGetValue(cue, out float volume) ? volume : 0.7f) * _sfxVolume;
            // Variación leve de tono en disparos/golpes para que no suene a metralleta idéntica.
            // La moneda sube de tono al azar dentro de un margen
            // corto: tintineo vivo sin estridencia.
            source.pitch = cue == "shoot" || cue == "hit" || cue == "shotgun"
                ? UnityEngine.Random.Range(0.94f, 1.06f)
                : cue == "coin"
                    ? UnityEngine.Random.Range(0.96f, 1.14f)
                    : 1f;
            source.Play();
        }

        public void SetVolumes(int musicPercent, int sfxPercent)
        {
            _musicVolume = Mathf.Clamp(musicPercent, 10, 100) / 100f;
            _sfxVolume = Mathf.Clamp(sfxPercent, 10, 100) / 100f;
        }

        private AudioSource NextFreeSource()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                int index = (_nextSource + i) % _pool.Length;
                if (!_pool[index].isPlaying)
                {
                    _nextSource = (index + 1) % _pool.Length;
                    return _pool[index];
                }
            }
            AudioSource oldest = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % _pool.Length;
            return oldest;
        }

        private void BuildClips()
        {
            AddTone("shoot", 880f, 420f, 0.09f, 0.45f, harmonic: 0.35f);
            AddNoise("shotgun", 0.20f, 0.8f, lowpass: 0.18f);
            AddNoise("melee", 0.13f, 0.5f, lowpass: 0.45f);
            AddToneNoise("hit", 240f, 95f, 0.08f, 0.52f,
                harmonic: 0.2f, noise: 0.35f, lowpass: 0.5f);
            // Golpe VFX detallado v0.6.8: distinto del aviso
            // (grave con ruido, corto; spec sfx.vfx.*.golpe).
            AddToneNoise("vfxGolpe", 160f, 60f, 0.14f, 0.55f,
                harmonic: 0.25f, noise: 0.45f, lowpass: 0.35f);
            AddTone("hurt", 170f, 70f, 0.20f, 0.75f, harmonic: 0.5f);
            AddTone("dodge", 380f, 920f, 0.16f, 0.4f, harmonic: 0f);
            AddTone("ability", 220f, 880f, 0.38f, 0.65f, harmonic: 0.4f);
            // Telegraphs ascendentes, distintos por enemigo.
            AddTone("telegraphChaser", 290f, 580f, 0.28f, 0.5f, harmonic: 0.15f);
            AddTone("telegraphShooter", 520f, 940f, 0.28f, 0.5f, harmonic: 0.15f);
            AddTwoTone("telegraphFan", 420f, 840f, 0.34f, 0.5f);
            AddToneNoise("enemyDie", 620f, 80f, 0.26f, 0.6f,
                harmonic: 0.3f, noise: 0.3f, lowpass: 0.3f);
            // Muerte de élite (fase 4): caída más grave y larga
            // con campanita de botín al final.
            AddToneNoise("eliteDie", 440f, 55f, 0.45f, 0.72f,
                harmonic: 0.45f, noise: 0.35f, lowpass: 0.22f);
            // Moneda recogida (fase 4): tintineo corto agudo, por
            // debajo de buyItem para no confundirse con comprar.
            AddTwoTone("coin", 1568f, 2093f, 0.09f, 0.34f);
            AddArpeggio("roomClear", new[] { 523.25f, 659.25f, 783.99f }, 0.13f, 0.6f);
            AddTone("death", 420f, 48f, 0.65f, 0.8f, harmonic: 0.45f);
            AddTone("swap", 700f, 1050f, 0.06f, 0.4f, harmonic: 0f);
            AddTone("empty", 190f, 150f, 0.045f, 0.35f, harmonic: 0.6f);
            // Bucle v0.2: cada peligro del jefe con aviso sonoro propio
            // (forma + sonido, nunca solo color).
            AddTone("telegraphBossCharge", 140f, 420f, 0.55f, 0.7f, harmonic: 0.4f);
            AddTwoTone("telegraphBossFan", 330f, 990f, 0.45f, 0.6f);
            AddTone("telegraphBossSummon", 196f, 147f, 0.6f, 0.65f, harmonic: 0.5f);
            AddTone("bossPhase2", 98f, 392f, 0.8f, 0.85f, harmonic: 0.6f);
            AddNoise("bossCrash", 0.35f, 0.9f, lowpass: 0.1f);
            AddArpeggio("bossDie", new[] { 392f, 523.25f, 659.25f, 783.99f }, 0.16f, 0.7f);
            AddTwoTone("hotZoneWarn", 660f, 440f, 0.4f, 0.55f);
            // Avisos del bucle con forma sonora distinta entre sí (y de
            // roomClear, tríada grave C5-E5-G5 en arpegio senoidal):
            // subida de nivel = campanitas agudas con armónico en
            // A5-D6-A6, sin ninguna nota compartida con roomClear ni
            // con el cofre, y además RunController suprime roomClear
            // cuando la limpieza abre la elección (corrección B2: un
            // solo aviso por limpieza). Cofre = campanitas lentas más
            // graves; compra = dos tintineos agudos cortos tipo
            // moneda; descanso = barrido lento descendente, sin
            // armónico, de respiro.
            AddChime("levelUp",
                new[] { 880f, 1174.7f, 1760f }, 0.14f, 0.62f);
            AddTone("upgradePick", 784f, 1174.7f, 0.14f, 0.55f, harmonic: 0.2f);
            AddChime("chestOpen",
                new[] { 392f, 523.25f, 659.25f, 783.99f }, 0.17f, 0.6f);
            AddTwoTone("buyItem", 1318.5f, 1760f, 0.13f, 0.5f);
            // Escudo de un golpe al bloquear (fase 2 v0.4): clang metálico corto.
            AddTone("shieldBlock", 1568f, 1046.5f, 0.16f, 0.6f, harmonic: 0.4f);
            AddTone("restHeal", 587.3f, 392f, 0.6f, 0.5f, harmonic: 0f);
            // UI del bucle: confirmar elección y arrancar partida.
            AddTone("uiSelect", 660f, 880f, 0.08f, 0.45f, harmonic: 0.15f);
            AddArpeggio("runStart", new[] { 392f, 523.25f, 659.25f }, 0.11f, 0.55f);
            // Anillo v0.3 (Task 5, cues pulidos): campana con
            // parciales inarmónicos (aviso suave y tañido grave
            // largo, inconfundibles con las campanitas de cofre/
            // sello), golpe hueco de muro agrietado por
            // proximidad/impacto con cooldown en RoomController,
            // sello, puerta central con arrastre grave y rotura.
            AddBell("tollWarn", 659.25f, 1.1f, 0.5f);
            AddBell("toll", 174.61f, 2.4f, 0.92f);
            // Tanidos-telegraph de Tollan (v0.5): grave=onda,
            // agudo=abanico, doble=embestida, continuo=invoca.
            AddBell("tollanGrave", 130.81f, 1.6f, 0.9f);
            AddBell("tollanAgudo", 1046.5f, 0.9f, 0.7f);
            AddBell("tollanDoble", 261.63f, 1.1f, 0.85f);
            AddBell("tollanContinuo", 392f, 1.8f, 0.75f);
            AddNoise("bellBreak", 0.9f, 0.95f, lowpass: 0.25f);
            AddChime("sealClaim",
                new[] { 659.25f, 987.77f, 1318.5f }, 0.15f, 0.65f);
            AddDoorRumble("centerDoorOpen", 1.1f, 0.85f);
            AddNoise("crackedBreak", 0.35f, 0.85f, lowpass: 0.12f);
            AddHollowKnock("hollowWall", 0.3f, 0.6f);
            // Bloque 4: disparo por arma (12+4), tañido aviso,
            // crujido/golpe Lápida y regla de élite.
            foreach (BulletCrypt.Core.WeaponDef def in
                     BulletCrypt.Core.WeaponCatalog.All)
            {
                string cue = "weapon." + def.Id + ".fire";
                switch (def.Mode)
                {
                    case BulletCrypt.Core.WeaponMode.Spread:
                        AddNoise(cue, 0.18f, 0.7f, lowpass: 0.2f);
                        break;
                    case BulletCrypt.Core.WeaponMode.Melee:
                        AddNoise(cue, 0.13f, 0.55f, lowpass: 0.5f);
                        break;
                    case BulletCrypt.Core.WeaponMode.Beam:
                        AddTone(cue, 1200f, 1600f, 0.12f, 0.35f,
                            harmonic: 0.3f);
                        break;
                    case BulletCrypt.Core.WeaponMode.Lobbed:
                        AddTone(cue, 300f, 90f, 0.22f, 0.6f,
                            harmonic: 0.3f);
                        break;
                    case BulletCrypt.Core.WeaponMode.Charged:
                        AddTone(cue, 500f, 1400f, 0.16f, 0.5f,
                            harmonic: 0.2f);
                        break;
                    default:
                        AddTone(cue, 880f, 420f, 0.09f, 0.45f,
                            harmonic: 0.35f);
                        break;
                }
            }
            // v0.6.6: disparo+impacto propios por exótica:
            // base por familia, semitono por índice en familia,
            // barrido según patrón (sin rojo sonoro enemigo).
            {
                var familyBase = new System.Collections.Generic
                    .Dictionary<string, float>
                {
                    { "rayo", 1320f }, { "veneno", 520f },
                    { "brasa", 300f }, { "escarcha", 1560f },
                    { "tinta-sombra", 660f }, { "hueso", 240f },
                    { "raiz", 440f }, { "sal-cristal", 1760f },
                    { "bronce", 392f }, { "eco-alma", 880f },
                };
                var familyIndex = new System.Collections.Generic
                    .Dictionary<string, int>();
                foreach (BulletCrypt.Core.WeaponDef def in
                         BulletCrypt.Core.WeaponCatalog.AllExotic)
                {
                    string fam = def.Exotic.Family;
                    int idx;
                    familyIndex.TryGetValue(fam, out idx);
                    familyIndex[fam] = idx + 1;
                    float baseFreq = familyBase[fam] *
                        Mathf.Pow(2f, idx * 4f / 12f);
                    bool rising = def.Mode ==
                        BulletCrypt.Core.WeaponMode.Charged ||
                        def.Mode == BulletCrypt.Core.WeaponMode.Beam;
                    AddToneNoise("weapon." + def.Id + ".fire",
                        baseFreq, baseFreq * (rising ? 1.8f : 0.55f),
                        0.14f, 0.5f, harmonic: 0.3f, noise: 0.25f,
                        lowpass: 0.35f);
                    AddToneNoise("weapon." + def.Id + ".impact",
                        baseFreq * 0.7f, baseFreq * 0.35f,
                        0.1f, 0.45f, harmonic: 0.2f, noise: 0.4f,
                        lowpass: 0.45f);
                }
            }
            AddBell("tollanCue", 261.63f, 1.2f, 0.85f);
            AddNoise("lapidaCreak", 0.4f, 0.55f, lowpass: 0.12f);
            AddNoise("lapidaSlam", 0.3f, 0.85f, lowpass: 0.08f);
            AddTwoTone("eliteRule", 740f, 1108f, 0.16f, 0.55f);
            // Piloto ataques vivos v0.6.2: aviso propio por
            // criatura, antes del daño y distinguible sin
            // mirar. Campana solo Tollan (tañidos de arriba).
            AddToneNoise("bestiaCargaAviso", 110f, 220f, 0.55f,
                0.75f, harmonic: 0.5f, noise: 0.4f,
                lowpass: 0.15f); // resoplido + raspe de horno
            AddTone("bestiaMorteroAviso", 180f, 90f, 0.5f, 0.7f,
                harmonic: 0.45f); // bocanada grave de chimenea
            AddNoise("bestiaColaAviso", 0.45f, 0.6f,
                lowpass: 0.35f); // cadena tensándose
            AddToneNoise("bestiaAnilloAviso", 140f, 560f, 0.6f,
                0.75f, harmonic: 0.4f, noise: 0.3f,
                lowpass: 0.2f); // sobrecarga que sube
            AddToneNoise("bestiaTransformacion", 82f, 330f,
                1.1f, 0.9f, harmonic: 0.6f, noise: 0.5f,
                lowpass: 0.12f); // metal abriéndose + rugido
            AddTone("fuelleConoAviso", 300f, 900f, 0.5f, 0.6f,
                harmonic: 0.1f); // inhalación que se hincha
            AddTwoTone("fuelleBombeoAviso", 520f, 780f, 0.4f,
                0.6f); // manivela bombeando
            AddNoise("tenazaCargaAviso", 0.5f, 0.65f,
                lowpass: 0.25f); // raspado de pinzas en suelo
            AddTwoTone("tenazaPinzaAviso", 980f, 1470f, 0.3f,
                0.6f); // clic-clic de pinzas
            // Lote 1 FBF: distancia Forja + Catacumbas.
            AddToneNoise("fuelleChorroAviso", 240f, 720f, 0.55f,
                0.7f, harmonic: 0.15f, noise: 0.55f,
                lowpass: 0.3f); // chorro de ceniza que sube
            AddNoise("tenazaGarraAviso", 0.45f, 0.65f,
                lowpass: 0.5f); // cadena lanzada
            AddTone("sierpeMordidaAviso", 520f, 260f, 0.4f,
                0.65f, harmonic: 0.3f); // siseo de nicho
            AddNoise("sierpeAbanicoAviso", 0.4f, 0.6f,
                lowpass: 0.45f); // huesos que se abren
            AddToneNoise("sierpeCercoAviso", 160f, 320f, 0.6f,
                0.7f, harmonic: 0.35f, noise: 0.4f,
                lowpass: 0.2f); // nichos que brotan
            AddNoise("sierpeDeslizamientoAviso", 0.5f, 0.65f,
                lowpass: 0.25f); // deslizamiento por piedra
            AddToneNoise("sierpeTransformacion", 98f, 392f,
                1.0f, 0.85f, harmonic: 0.55f, noise: 0.45f,
                lowpass: 0.15f); // segunda cabeza despierta
            AddNoise("sepultureroPaladaAviso", 0.35f, 0.6f,
                lowpass: 0.3f); // pala en tierra
            AddToneNoise("sepultureroDesenterrarAviso", 130f,
                195f, 0.6f, 0.7f, harmonic: 0.3f, noise: 0.5f,
                lowpass: 0.18f); // tierra que se abre
            AddTone("sepultureroLanzadaAviso", 660f, 440f, 0.4f,
                0.6f, harmonic: 0.25f); // palada al aire
            AddToneNoise("sepultureroExplosionAviso", 220f,
                880f, 0.45f, 0.75f, harmonic: 0.4f, noise: 0.4f,
                lowpass: 0.3f); // costillas-horno a punto
            AddTone("sabuesoSaltoAviso", 440f, 880f, 0.35f,
                0.6f, harmonic: 0.2f); // agazapado que salta
            AddNoise("sabuesoAbanicoAviso", 0.35f, 0.55f,
                lowpass: 0.5f); // costillas sacudidas
            AddTwoTone("sabuesoGiroAviso", 880f, 1320f, 0.3f,
                0.6f); // tijera de patas
            // Lote 2 FBF: Archivo + Jardín de Ceniza.
            AddNoise("escribaCopiaAviso", 0.4f, 0.6f,
                lowpass: 0.55f); // páginas que se copian
            AddTone("escribaTintaAviso", 720f, 360f, 0.45f,
                0.6f, harmonic: 0.25f); // gota de tinta
            AddNoise("escribaAbanicoAviso", 0.45f, 0.65f,
                lowpass: 0.6f); // abanico de páginas
            AddTone("escribaSaltoAviso", 520f, 1040f, 0.35f,
                0.55f, harmonic: 0.2f); // se deshace en páginas
            AddToneNoise("escribaTransformacion", 110f, 440f,
                0.9f, 0.8f, harmonic: 0.5f, noise: 0.4f,
                lowpass: 0.2f); // despliegue de páginas
            AddNoise("copistaPlumasAviso", 0.35f, 0.6f,
                lowpass: 0.65f); // plumas-cuchilla
            AddTone("copistaCopiaAviso", 660f, 495f, 0.4f,
                0.55f, harmonic: 0.2f); // copia débil
            AddNoise("copistaTrepaAviso", 0.45f, 0.6f,
                lowpass: 0.35f); // patas trepando
            AddNoise("coroLluviaAviso", 0.5f, 0.6f,
                lowpass: 0.7f); // lluvia de agujas
            AddTone("coroHiloAviso", 880f, 1320f, 0.4f,
                0.5f, harmonic: 0.35f); // hilo tenso
            AddTwoTone("coroAgujasAviso", 1175f, 1568f, 0.35f,
                0.55f); // agujas cosidas
            AddTone("coroPuntadaAviso", 587f, 1175f, 0.35f,
                0.6f, harmonic: 0.3f); // puntada de escape
            AddToneNoise("madreRaicesAviso", 140f, 280f, 0.6f,
                0.7f, harmonic: 0.35f, noise: 0.45f,
                lowpass: 0.18f); // raíces bajo el suelo
            AddToneNoise("madreInvocacionAviso", 175f, 262f,
                0.55f, 0.65f, harmonic: 0.4f, noise: 0.35f,
                lowpass: 0.2f); // vainas que brotan
            AddNoise("madreSemillasAviso", 0.45f, 0.6f,
                lowpass: 0.4f); // semillas que caen
            AddNoise("madreAbanicoAviso", 0.4f, 0.65f,
                lowpass: 0.5f); // abanico de púas
            AddNoise("madreLatigosAviso", 0.4f, 0.7f,
                lowpass: 0.45f); // látigos de raíz
            AddTone("madreEsporasAviso", 392f, 587f, 0.5f,
                0.55f, harmonic: 0.3f); // esporas guiadas
            AddToneNoise("madreTransformacion", 98f, 330f,
                1.0f, 0.85f, harmonic: 0.55f, noise: 0.4f,
                lowpass: 0.15f); // la flor se abre
            AddToneNoise("raizAgarreAviso", 130f, 260f, 0.55f,
                0.65f, harmonic: 0.3f, noise: 0.5f,
                lowpass: 0.18f); // líneas de raíz
            AddToneNoise("raizInvocacionAviso", 165f, 247f,
                0.5f, 0.6f, harmonic: 0.35f, noise: 0.35f,
                lowpass: 0.2f); // vaina que brota
            AddTone("raizSemillaAviso", 494f, 370f, 0.4f,
                0.55f, harmonic: 0.25f); // semilla escupida
            AddTone("brincaSaltoAviso", 466f, 932f, 0.35f,
                0.6f, harmonic: 0.2f); // patas comprimidas
            AddNoise("brincaPuasAviso", 0.35f, 0.55f,
                lowpass: 0.6f); // púas lanzadas
            // Lote 3 FBF: Taller + Cripta Baja/Tollan.
            // Campana solo Tollan (tañidos de arriba).
            AddToneNoise("capatazMartilloAviso", 90f, 180f,
                0.5f, 0.8f, harmonic: 0.5f, noise: 0.35f,
                lowpass: 0.15f); // martillo que se alza
            AddNoise("capatazSierraAviso", 0.45f, 0.65f,
                lowpass: 0.7f); // sierra girando
            AddTwoTone("capatazTenazasAviso", 740f, 1108f,
                0.3f, 0.6f); // tenazas que se abren
            AddToneNoise("capatazBarrenaAviso", 160f, 320f,
                0.55f, 0.7f, harmonic: 0.4f, noise: 0.45f,
                lowpass: 0.25f); // barrena que gira
            AddTone("capatazLanzarAviso", 880f, 440f, 0.4f,
                0.6f, harmonic: 0.3f); // herramienta al aire
            AddTone("capatazSaltoAviso", 220f, 440f, 0.45f,
                0.65f, harmonic: 0.35f); // patas que cargan
            AddNoise("capatazComboAviso", 0.4f, 0.65f,
                lowpass: 0.5f); // cuatro herramientas
            AddToneNoise("capatazTorbellinoAviso", 180f,
                540f, 0.6f, 0.7f, harmonic: 0.3f,
                noise: 0.5f, lowpass: 0.35f); // torbellino
            AddNoise("capatazLluviaAviso", 0.5f, 0.6f,
                lowpass: 0.6f); // lluvia de herramientas
            AddToneNoise("capatazTransformacion", 82f, 330f,
                1.0f, 0.85f, harmonic: 0.55f, noise: 0.45f,
                lowpass: 0.15f); // cuarta mano fuera
            AddTone("marionetaReboteAviso", 660f, 990f,
                0.35f, 0.55f, harmonic: 0.25f); // engranaje
            AddTwoTone("marionetaTijeraAviso", 1175f, 1568f,
                0.25f, 0.55f); // tijera que se abre
            AddTone("marionetaTironAviso", 520f, 1040f,
                0.3f, 0.5f, harmonic: 0.2f); // hilos tensos
            AddNoise("bancoClavoAviso", 0.4f, 0.6f,
                lowpass: 0.65f); // cajón de clavos
            AddToneNoise("bancoMordazaAviso", 140f, 210f,
                0.35f, 0.65f, harmonic: 0.4f, noise: 0.35f,
                lowpass: 0.2f); // mordaza que se abre
            AddNoise("bancoGiroAviso", 0.35f, 0.55f,
                lowpass: 0.3f); // crujido al girar
            AddNoise("bancoTuercasAviso", 0.45f, 0.6f,
                lowpass: 0.55f); // tuercas y clavos
            AddNoise("polillaEmbestidaAviso", 0.4f, 0.6f,
                lowpass: 0.45f); // batido rápido
            AddTone("polillaEscamasAviso", 740f, 494f,
                0.45f, 0.5f, harmonic: 0.25f); // escamas
            AddNoise("carceleroGanchoAviso", 0.45f, 0.65f,
                lowpass: 0.4f); // cadena que se tensa
            AddTone("carceleroEspiralAviso", 392f, 784f,
                0.5f, 0.55f, harmonic: 0.3f); // almas
            AddToneNoise("carceleroTironAviso", 130f, 195f,
                0.55f, 0.65f, harmonic: 0.35f, noise: 0.4f,
                lowpass: 0.2f); // jaula que tira
            AddTone("carceleroAlmasAviso", 587f, 880f,
                0.45f, 0.55f, harmonic: 0.3f); // almas fuera
            AddTone("carceleroOrbitasAviso", 494f, 988f,
                0.45f, 0.55f, harmonic: 0.3f); // órbitas
            AddToneNoise("carceleroPulsoAviso", 110f, 440f,
                0.55f, 0.75f, harmonic: 0.45f, noise: 0.35f,
                lowpass: 0.18f); // núcleo que carga
            AddToneNoise("carceleroTransformacion", 73f,
                294f, 1.0f, 0.85f, harmonic: 0.55f,
                noise: 0.45f, lowpass: 0.14f); // jaula abierta
        }

        private void AddTone(string cue, float freqStart, float freqEnd,
            float duration, float volume, float harmonic)
        {
            _clips[cue] = Generate(cue, duration, t =>
            {
                float freq = Mathf.Lerp(freqStart, freqEnd, t / duration);
                float phase = 2f * Mathf.PI * freq * t;
                float sample = Mathf.Sin(phase) + harmonic * Mathf.Sin(phase * 2f);
                return sample / (1f + harmonic);
            });
            _volumes[cue] = volume;
        }

        /// <summary>Tono con barrido + capa de ruido filtrado
        /// (impacto/muerte con cuerpo, fase 4).</summary>
        private void AddToneNoise(string cue, float freqStart,
            float freqEnd, float duration, float volume,
            float harmonic, float noise, float lowpass)
        {
            uint seed = 0x2545F491u;
            float filtered = 0f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                float freq = Mathf.Lerp(freqStart, freqEnd,
                    t / duration);
                float phase = 2f * Mathf.PI * freq * t;
                float tone = (Mathf.Sin(phase) +
                    harmonic * Mathf.Sin(phase * 2f)) /
                    (1f + harmonic);
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 9) & 0x7FFFFF) /
                              4194303.5f - 1f;
                filtered += lowpass * (white - filtered);
                return tone * (1f - noise) + filtered * noise * 1.6f;
            });
            _volumes[cue] = volume;
        }

        private void AddTwoTone(string cue, float freqLow, float freqHigh,
            float duration, float volume)
        {
            _clips[cue] = Generate(cue, duration, t =>
            {
                float half = duration * 0.5f;
                float freq = t < half
                    ? Mathf.Lerp(freqLow, freqLow * 1.4f, t / half)
                    : Mathf.Lerp(freqHigh, freqHigh * 1.3f, (t - half) / half);
                return Mathf.Sin(2f * Mathf.PI * freq * t);
            });
            _volumes[cue] = volume;
        }

        private void AddArpeggio(string cue, float[] notes, float noteDuration, float volume)
        {
            float duration = noteDuration * notes.Length + 0.12f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                int index = Mathf.Min(notes.Length - 1, (int)(t / noteDuration));
                float noteTime = t - index * noteDuration;
                float decay = Mathf.Exp(-noteTime * 6f);
                return Mathf.Sin(2f * Mathf.PI * notes[index] * t) * decay;
            });
            _volumes[cue] = volume;
        }

        /// <summary>
        /// Campanitas: como el arpegio pero con armónico y caída más
        /// lenta por nota, para que el cofre no suene a sala limpia.
        /// </summary>
        private void AddChime(string cue, float[] notes, float noteDuration,
            float volume)
        {
            float duration = noteDuration * notes.Length + 0.25f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                int index = Mathf.Min(notes.Length - 1, (int)(t / noteDuration));
                float noteTime = t - index * noteDuration;
                float decay = Mathf.Exp(-noteTime * 3.5f);
                float phase = 2f * Mathf.PI * notes[index] * t;
                return (Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 2f)) /
                       1.45f * decay;
            });
            _volumes[cue] = volume;
        }

        /// <summary>
        /// Campana: parciales inarmónicos con caída propia por
        /// parcial (los agudos mueren antes), como una campana de
        /// bronce y no como un tono senoidal.
        /// </summary>
        private void AddBell(string cue, float fundamental,
            float duration, float volume)
        {
            float[] ratios = { 1f, 2.02f, 2.74f, 3.76f, 5.4f };
            float[] gains = { 1f, 0.6f, 0.42f, 0.26f, 0.14f };
            _clips[cue] = Generate(cue, duration, t =>
            {
                float sample = 0f;
                for (int i = 0; i < ratios.Length; i++)
                {
                    float decay = Mathf.Exp(-t * (1.6f + i * 1.5f));
                    sample += gains[i] * decay * Mathf.Sin(
                        2f * Mathf.PI * fundamental * ratios[i] * t);
                }
                return sample / 1.9f;
            });
            _volumes[cue] = volume;
        }

        /// <summary>Golpe hueco: golpe grave corto + ruido de
        /// piedra filtrado; suena a cavidad tras el muro.</summary>
        private void AddHollowKnock(string cue, float duration,
            float volume)
        {
            uint seed = 0x9E3779B9u;
            float filtered = 0f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 9) & 0x7FFFFF) / 4194303.5f - 1f;
                filtered += 0.22f * (white - filtered);
                float knock = Mathf.Sin(
                    2f * Mathf.PI * Mathf.Lerp(150f, 92f, t / duration) * t) *
                    Mathf.Exp(-t * 14f);
                return knock * 0.85f + filtered * 0.7f *
                    Mathf.Exp(-t * 9f);
            });
            _volumes[cue] = volume;
        }

        /// <summary>Puerta central: arrastre grave de piedra con
        /// un tono que sube al abrirse del todo.</summary>
        private void AddDoorRumble(string cue, float duration,
            float volume)
        {
            uint seed = 0x51AB3u;
            float filtered = 0f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 9) & 0x7FFFFF) / 4194303.5f - 1f;
                filtered += 0.06f * (white - filtered);
                float tone = Mathf.Sin(2f * Mathf.PI *
                    Mathf.Lerp(82f, 247f, t / duration) * t) * 0.45f;
                return filtered * 2.4f + tone;
            });
            _volumes[cue] = volume;
        }

        private void AddNoise(string cue, float duration, float volume, float lowpass)
        {
            // Ruido con LCG propio + filtro paso bajo de un polo (escopeta/melee).
            uint seed = 0x1234567u;
            float filtered = 0f;
            _clips[cue] = Generate(cue, duration, t =>
            {
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed >> 9) & 0x7FFFFF) / 4194303.5f - 1f;
                filtered += lowpass * (white - filtered);
                return filtered * 2.2f;
            });
            _volumes[cue] = volume;
        }

        /// <summary>Genera un clip mono con ataque corto y caída exponencial.</summary>
        private static AudioClip Generate(string cue, float duration, Func<float, float> sampleAt)
        {
            int sampleCount = Mathf.Max(1, (int)(duration * SampleRate));
            var samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.005f);
                float decay = Mathf.Exp(-3.2f * t / duration);
                float tail = Mathf.Clamp01((duration - t) / 0.02f);
                samples[i] = Mathf.Clamp(sampleAt(t) * attack * decay * tail, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(cue, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
