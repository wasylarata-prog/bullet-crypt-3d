using System;
using System.Collections.Generic;
using BulletCrypt.Core;
using UnityEngine;

namespace BulletCrypt.Gameplay
{
    /// <summary>
    /// Fase 4 v0.4 «Vida mínima»: reglas puras y pools del juice
    /// (botín físico con imán, números de daño, sacudida,
    /// hit-stop, techos de voces y parpadeo de braseros), en la
    /// línea de RingFeedback: arrays preasignados, determinismo
    /// por ángulo áureo/serial (sin Random ni asignaciones en
    /// caliente) y techos fijos pensados para el Tecno. El
    /// render lo sincroniza RoomController con objetos precreados
    /// en Init; aquí no se instancia ni se destruye nada.
    /// </summary>
    public enum DamageNumberKind
    {
        Normal = 0,
        Empowered = 1, // golpe potenciado post-esquiva (filo-velo)
        Elite = 2,
        Boss = 3,
        PlayerHurt = 4,
    }

    /// <summary>
    /// Reparto de un drop de Rat Coin en monedas físicas que
    /// suman EXACTAMENTE el total (fase 4): denominaciones 5/1
    /// con techo de monedas por drop; si el techo obliga, el
    /// resto se funde en la última moneda. El total pagado es el
    /// mismo que con el crédito inmediato de las fases 1-3: no
    /// hay farmeo nuevo ni redondeo.
    /// </summary>
    public static class CoinSplit
    {
        public const int MaxCoinsPerDrop = 8;

        /// <summary>Escribe las monedas en <paramref name="buffer"/>
        /// y devuelve cuántas son (0 si amount &lt;= 0).</summary>
        public static int SplitInto(int amount, int maxCoins,
            int[] buffer)
        {
            if (amount <= 0 || maxCoins < 1 || buffer == null ||
                buffer.Length == 0)
                return 0;
            int cap = Math.Min(maxCoins, buffer.Length);
            int count = 0;
            int remaining = amount;
            while (remaining > 0 && count < cap)
            {
                int coin;
                if (count == cap - 1)
                {
                    coin = remaining; // última: funde el resto
                }
                else if (remaining > (cap - count) * 5)
                {
                    // No caben en monedas de 5: la primera funde
                    // el exceso y el resto sale en 5/1.
                    coin = remaining - (cap - count - 1) * 5;
                }
                else if (remaining >= 5)
                {
                    coin = 5;
                }
                else
                {
                    coin = 1;
                }
                buffer[count++] = coin;
                remaining -= coin;
            }
            return count;
        }
    }

    /// <summary>Moneda física en el pool (sin GameObject).</summary>
    public struct CoinPickup
    {
        public bool Active;
        public int Value;
        public Float2 Position;
        public Float2 Velocity;
        /// <summary>Altura del saltito sobre el suelo (visual).</summary>
        public float Height;
        public float HeightVelocity;
        public float Age;
        public bool Magnetized;
    }

    /// <summary>
    /// Pool de monedas físicas con imán (fase 4): al soltar,
    /// saltan y caen con rebote amortiguado; al acercarse el
    /// jugador vuelan hacia él y al tocarlo suman a la bolsa
    /// (el crédito lo hace el llamante con lo devuelto por
    /// Update, una sola vez por moneda: se desactiva antes de
    /// contar). Con el pool lleno, SpawnDrop devuelve el
    /// desborde para acreditarlo directo: el total nunca se
    /// pierde ni se duplica. Con el jugador muerto no hay imán
    /// ni recogida: las monedas esperan en el suelo (revivir las
    /// deja recogibles; al cerrar la partida el llamante usa
    /// CollectAll antes de liquidar, así lo no recogido entra en
    /// la bolsa y pierde la mitad como todo lo recogido).
    /// </summary>
    public sealed class CoinPickupPool
    {
        public const float MagnetRadius = 3.6f;
        public const float CollectRadius = 0.62f;
        // Respiro inicial: la moneda salta y se ve antes de que
        // el imán la recoja aunque caiga sobre el jugador.
        public const float CollectDelaySeconds = 0.22f;

        private const float Gravity = 16f;
        private const float GroundFriction = 6.5f;
        private const float MagnetMaxSpeed = 15f;

        private readonly CoinPickup[] _coins;
        private readonly int[] _splitBuffer =
            new int[CoinSplit.MaxCoinsPerDrop];
        private int _dropSerial;

        public CoinPickupPool(int capacity)
        {
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(capacity), "La capacidad debe ser positiva.");
            _coins = new CoinPickup[capacity];
        }

        public int Capacity => _coins.Length;

        public int ActiveCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < _coins.Length; i++)
                    if (_coins[i].Active)
                        active++;
                return active;
            }
        }

        /// <summary>Rat Coin en el suelo aún sin recoger.</summary>
        public int PendingTotal
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _coins.Length; i++)
                    if (_coins[i].Active)
                        total += _coins[i].Value;
                return total;
            }
        }

        /// <summary>Monedas recogidas en el último Update (para
        /// el tintineo: una voz por frame, no por moneda).</summary>
        public int LastCollectedCoins { get; private set; }

        public CoinPickup this[int index] => _coins[index];

        /// <summary>
        /// Suelta <paramref name="amount"/> en monedas físicas y
        /// devuelve el desborde que no cupo en el pool (0 en el
        /// caso normal): el llamante lo acredita directo a la
        /// bolsa para que el total siga siendo exacto.
        /// </summary>
        public int SpawnDrop(Float2 origin, int amount)
        {
            if (amount <= 0)
                return 0;
            int count = CoinSplit.SplitInto(amount,
                CoinSplit.MaxCoinsPerDrop, _splitBuffer);
            _dropSerial++;
            float baseAngle = _dropSerial * 2.399963f;
            int placedValue = 0;
            int placed = 0;
            for (int i = 0; i < _coins.Length && placed < count; i++)
            {
                if (_coins[i].Active)
                    continue;
                float angle = baseAngle + placed * 2.399963f;
                float scatter = 1.1f + 0.35f * ((placed * 37 % 5) / 4f);
                _coins[i] = new CoinPickup
                {
                    Active = true,
                    Value = _splitBuffer[placed],
                    Position = origin,
                    Velocity = new Float2(
                        Mathf.Cos(angle), Mathf.Sin(angle)) * scatter,
                    Height = 0f,
                    HeightVelocity = 3.4f +
                        0.9f * ((placed * 53 % 5) / 4f),
                    Age = 0f,
                    Magnetized = false,
                };
                placedValue += _splitBuffer[placed];
                placed++;
            }
            return amount - placedValue;
        }

        /// <summary>
        /// Avanza las monedas y devuelve el Rat Coin recogido en
        /// este paso (ya desactivado: imposible cobrarlo otra
        /// vez). Sin jugador vivo no hay imán ni recogida, pero
        /// el saltito se asienta igual.
        /// </summary>
        public int Update(float deltaSeconds, Float2 playerPosition,
            bool playerAlive)
        {
            LastCollectedCoins = 0;
            if (!(deltaSeconds > 0f) || float.IsInfinity(deltaSeconds))
                return 0;
            int collected = 0;
            for (int i = 0; i < _coins.Length; i++)
            {
                if (!_coins[i].Active)
                    continue;
                _coins[i].Age += deltaSeconds;

                // Saltito: gravedad y rebote amortiguado.
                if (_coins[i].Height > 0f ||
                    _coins[i].HeightVelocity > 0f)
                {
                    _coins[i].HeightVelocity -= Gravity * deltaSeconds;
                    _coins[i].Height +=
                        _coins[i].HeightVelocity * deltaSeconds;
                    if (_coins[i].Height <= 0f)
                    {
                        _coins[i].Height = 0f;
                        _coins[i].HeightVelocity =
                            _coins[i].HeightVelocity < -1.6f
                                ? -_coins[i].HeightVelocity * 0.42f
                                : 0f;
                    }
                }

                Float2 toPlayer = playerPosition - _coins[i].Position;
                float distance = toPlayer.Length;
                if (playerAlive && _coins[i].Age >= CollectDelaySeconds &&
                    (distance <= MagnetRadius || _coins[i].Magnetized))
                {
                    _coins[i].Magnetized = true;
                    if (distance <= CollectRadius)
                    {
                        collected += _coins[i].Value;
                        LastCollectedCoins++;
                        _coins[i].Active = false;
                        continue;
                    }
                    // Vuelo al jugador: velocidad que crece al
                    // acercarse, sin órbitas (dirección directa).
                    float speed = Mathf.Min(MagnetMaxSpeed,
                        5f + (MagnetRadius - Mathf.Min(distance,
                            MagnetRadius)) * 3.2f +
                        _coins[i].Age * 2f);
                    _coins[i].Velocity = distance > 0.0001f
                        ? toPlayer * (speed / distance)
                        : Float2.Zero;
                    _coins[i].Height = Mathf.Max(_coins[i].Height,
                        0.25f);
                    _coins[i].HeightVelocity = 0f;
                }
                else
                {
                    float friction = Mathf.Max(0f,
                        1f - GroundFriction * deltaSeconds);
                    _coins[i].Velocity *= friction;
                }
                _coins[i].Position += _coins[i].Velocity * deltaSeconds;
            }
            return collected;
        }

        /// <summary>
        /// Auto-recogida del cierre de partida: devuelve todo lo
        /// que quedaba en el suelo y lo desactiva (una segunda
        /// llamada devuelve 0). El llamante lo acredita a la
        /// bolsa antes de liquidar.
        /// </summary>
        public int CollectAll()
        {
            int total = 0;
            for (int i = 0; i < _coins.Length; i++)
            {
                if (!_coins[i].Active)
                    continue;
                total += _coins[i].Value;
                _coins[i].Active = false;
            }
            return total;
        }

        /// <summary>Vacía sin acreditar: solo al volver al
        /// campamento o empezar otra bajada, cuando el cierre ya
        /// auto-recogió y liquidó.</summary>
        public void Clear()
        {
            for (int i = 0; i < _coins.Length; i++)
                _coins[i].Active = false;
        }
    }

    /// <summary>Número de daño flotante en el pool.</summary>
    public struct DamageNumber
    {
        public bool Active;
        public int Value;
        public DamageNumberKind Kind;
        public bool Empowered;
        public Float2 Position;
        public float DriftX;
        public float Age;
        public float Life;

        public float FractionRemaining => Life > 0f
            ? Mathf.Clamp01(1f - Age / Life)
            : 0f;
    }

    /// <summary>
    /// Estilo por tipo de número: tamaño + color + forma (sufijo
    /// «!» en potenciado), nunca solo color. Sin críticos de RNG
    /// en el juego: «potenciado» es el golpe post-esquiva con
    /// filo-velo, el único bonus de daño por golpe que existe.
    /// </summary>
    public static class DamageNumberStyle
    {
        public static float ScaleFor(DamageNumberKind kind)
        {
            switch (kind)
            {
                case DamageNumberKind.Boss: return 0.62f;
                case DamageNumberKind.Elite: return 0.52f;
                case DamageNumberKind.Empowered: return 0.47f;
                case DamageNumberKind.PlayerHurt: return 0.46f;
                default: return 0.4f;
            }
        }

        public static Color ColorFor(DamageNumberKind kind)
        {
            switch (kind)
            {
                case DamageNumberKind.Boss:
                    return new Color(1f, 0.45f, 0.15f, 1f);
                case DamageNumberKind.Elite:
                    return new Color(1f, 0.82f, 0.3f, 1f);
                case DamageNumberKind.Empowered:
                    return new Color(0.55f, 0.95f, 1f, 1f);
                case DamageNumberKind.PlayerHurt:
                    return new Color(1f, 0.35f, 0.35f, 1f);
                default:
                    return new Color(1f, 0.96f, 0.88f, 1f);
            }
        }

        public static float LifeFor(DamageNumberKind kind)
        {
            switch (kind)
            {
                case DamageNumberKind.Boss: return 0.95f;
                case DamageNumberKind.Elite: return 0.85f;
                default: return 0.7f;
            }
        }

        public static string TextFor(int value, DamageNumberKind kind,
            bool empowered)
        {
            bool bang = empowered ||
                        kind == DamageNumberKind.Empowered;
            return bang ? value + "!" : value.ToString();
        }
    }

    /// <summary>
    /// Pool de números de daño con techo simultáneo: con el pool
    /// lleno, un número nuevo desplaza al normal más viejo; los
    /// de élite/jefe/potenciado solo caen si no queda ningún
    /// normal que desplazar. Deriva lateral determinista por
    /// serial para que la escopeta no apile 6 números iguales.
    /// </summary>
    public sealed class DamageNumberPool
    {
        private readonly DamageNumber[] _numbers;
        private int _serial;

        public DamageNumberPool(int capacity)
        {
            if (capacity < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(capacity), "La capacidad debe ser positiva.");
            _numbers = new DamageNumber[capacity];
        }

        public int Capacity => _numbers.Length;

        public int ActiveCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < _numbers.Length; i++)
                    if (_numbers[i].Active)
                        active++;
                return active;
            }
        }

        public int CountOfKind(DamageNumberKind kind)
        {
            int count = 0;
            for (int i = 0; i < _numbers.Length; i++)
                if (_numbers[i].Active && _numbers[i].Kind == kind)
                    count++;
            return count;
        }

        public DamageNumber this[int index] => _numbers[index];

        public void Spawn(Float2 position, int value,
            DamageNumberKind kind, bool empowered = false)
        {
            if (value <= 0)
                return;
            int slot = -1;
            int oldestNormal = -1;
            float oldestNormalAge = -1f;
            int oldestAny = -1;
            float oldestAnyAge = -1f;
            for (int i = 0; i < _numbers.Length; i++)
            {
                if (!_numbers[i].Active)
                {
                    slot = i;
                    break;
                }
                float age = _numbers[i].Age;
                if (age > oldestAnyAge)
                {
                    oldestAnyAge = age;
                    oldestAny = i;
                }
                if (_numbers[i].Kind == DamageNumberKind.Normal &&
                    age > oldestNormalAge)
                {
                    oldestNormalAge = age;
                    oldestNormal = i;
                }
            }
            if (slot < 0)
                slot = oldestNormal >= 0 ? oldestNormal : oldestAny;
            if (slot < 0)
                return;
            _serial++;
            float drift = ((_serial * 37 % 7) - 3) * 0.14f;
            _numbers[slot] = new DamageNumber
            {
                Active = true,
                Value = value,
                Kind = kind,
                Empowered = empowered,
                Position = position + new Float2(drift * 0.4f, 0.55f),
                DriftX = drift,
                Age = 0f,
                Life = DamageNumberStyle.LifeFor(kind),
            };
        }

        public void Update(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f) || float.IsInfinity(deltaSeconds))
                return;
            for (int i = 0; i < _numbers.Length; i++)
            {
                if (!_numbers[i].Active)
                    continue;
                _numbers[i].Age += deltaSeconds;
                if (_numbers[i].Age >= _numbers[i].Life)
                {
                    _numbers[i].Active = false;
                    continue;
                }
                // Sube y deriva; frena al final para leerse.
                float rise = 1.15f *
                    _numbers[i].FractionRemaining;
                _numbers[i].Position += new Float2(
                    _numbers[i].DriftX, rise) * deltaSeconds;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _numbers.Length; i++)
                _numbers[i].Active = false;
        }
    }

    /// <summary>
    /// Sacudida de pantalla por trauma (fase 4): desplazamiento
    /// acotado a MaxOffset, decae solo y se puede desactivar.
    /// Determinista por tiempo (senos de frecuencias distintas),
    /// sin Random: el minimapa es UI y no se mueve; la cámara
    /// solo se desplaza ese techo como máximo.
    /// </summary>
    public sealed class ScreenShake
    {
        public const float MaxOffset = 0.16f;
        private const float DecayPerSecond = 1.7f;

        public bool Enabled = true;
        public float Intensity = 1f;
        public float Trauma { get; private set; }

        public void Add(float amount)
        {
            if (!(amount > 0f))
                return;
            Trauma = Mathf.Clamp01(Trauma + amount);
        }

        public void Update(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f) || float.IsInfinity(deltaSeconds))
                return;
            Trauma = Mathf.Max(0f,
                Trauma - DecayPerSecond * deltaSeconds);
        }

        public Float2 Offset(float timeSeconds)
        {
            if (!Enabled || Trauma <= 0f || !(Intensity > 0f))
                return Float2.Zero;
            float magnitude = MaxOffset * Trauma * Trauma *
                              Mathf.Clamp(Intensity, 0f, 1.5f);
            // Normalizado para que la magnitud total no pase del
            // techo aunque los dos senos coincidan en el máximo.
            float x = Mathf.Sin(timeSeconds * 61f) +
                      0.6f * Mathf.Sin(timeSeconds * 97f + 1.3f);
            float y = Mathf.Cos(timeSeconds * 53f + 0.7f) +
                      0.6f * Mathf.Sin(timeSeconds * 83f);
            return new Float2(x, y) * (magnitude / 2.27f);
        }

        public void Reset()
        {
            Trauma = 0f;
        }
    }

    /// <summary>
    /// Hit-stop breve (fase 4): congela el tiempo de juego unos
    /// milisegundos al matar élite/jefe o reclamar sello. No
    /// apila (retrigger = máximo) y tiene techo duro. Lo avanza
    /// RoomController con tiempo NO escalado; la cuenta atrás de
    /// revivir ya corre en no escalado y no se entera, y el
    /// tañido (tiempo de juego) solo se dilata ese instante.
    /// </summary>
    public sealed class HitStop
    {
        public const float MaxDuration = 0.12f;
        public const float FrozenScale = 0.05f;

        public float Remaining { get; private set; }
        public bool Active => Remaining > 0f;
        public float TimeScale => Active ? FrozenScale : 1f;

        public void Trigger(float seconds)
        {
            if (!(seconds > 0f))
                return;
            Remaining = Mathf.Max(Remaining,
                Mathf.Min(seconds, MaxDuration));
        }

        public void Update(float unscaledDeltaSeconds)
        {
            if (!(unscaledDeltaSeconds > 0f) ||
                float.IsInfinity(unscaledDeltaSeconds))
                return;
            Remaining = Mathf.Max(0f,
                Remaining - unscaledDeltaSeconds);
        }

        public void Reset()
        {
            Remaining = 0f;
        }
    }

    /// <summary>
    /// Techos de voces por cue y global (fase 4): impactos,
    /// muertes y monedas no se solapan hasta chillar; cada cue
    /// tiene su máximo simultáneo y un intervalo mínimo entre
    /// arranques. Los cues de prioridad (tañido, jefe, muerte,
    /// sello, puerta) saltan el techo global, nunca el suyo.
    /// Reloj inyectado por el llamante (tiempo no escalado).
    /// </summary>
    public sealed class VoiceGate
    {
        public const int MaxGlobalVoices = 10;

        private sealed class CueState
        {
            public float LastStart = float.NegativeInfinity;
            public readonly List<float> Until = new List<float>();
        }

        private readonly Dictionary<string, CueState> _cues =
            new Dictionary<string, CueState>();

        public static int CapFor(string cue)
        {
            switch (cue)
            {
                case "coin": return 3;
                case "hit": return 4;
                case "enemyDie": return 3;
                case "shoot": return 3;
                case "hurt": return 2;
                case "toll":
                case "bossDie":
                case "death":
                    return 1;
                default: return 4;
            }
        }

        public static float MinIntervalFor(string cue)
        {
            switch (cue)
            {
                case "coin": return 0.035f;
                case "hit": return 0.03f;
                case "enemyDie": return 0.05f;
                case "shoot": return 0.04f;
                default: return 0f;
            }
        }

        public static bool IsPriority(string cue)
        {
            switch (cue)
            {
                case "toll":
                case "tollWarn":
                case "bossDie":
                case "bossPhase2":
                case "death":
                case "sealClaim":
                case "centerDoorOpen":
                    return true;
                default:
                    return false;
            }
        }

        public int ActiveVoices(float nowSeconds)
        {
            int active = 0;
            foreach (KeyValuePair<string, CueState> pair in _cues)
            {
                Prune(pair.Value, nowSeconds);
                active += pair.Value.Until.Count;
            }
            return active;
        }

        /// <summary>True si el cue puede sonar ahora; si suena,
        /// queda registrado hasta now+duration.</summary>
        public bool TryPlay(string cue, float nowSeconds,
            float durationSeconds)
        {
            if (string.IsNullOrEmpty(cue) ||
                float.IsNaN(nowSeconds))
                return false;
            if (!_cues.TryGetValue(cue, out CueState state))
            {
                state = new CueState();
                _cues[cue] = state;
            }
            Prune(state, nowSeconds);
            if (nowSeconds - state.LastStart < MinIntervalFor(cue))
                return false;
            if (state.Until.Count >= CapFor(cue))
                return false;
            if (!IsPriority(cue) &&
                ActiveVoices(nowSeconds) >= MaxGlobalVoices)
                return false;
            state.LastStart = nowSeconds;
            state.Until.Add(nowSeconds +
                Mathf.Max(0.01f, durationSeconds));
            return true;
        }

        private static void Prune(CueState state, float nowSeconds)
        {
            for (int i = state.Until.Count - 1; i >= 0; i--)
                if (state.Until[i] <= nowSeconds)
                    state.Until.RemoveAt(i);
        }

        public void Reset()
        {
            _cues.Clear();
        }
    }

    /// <summary>Ambiente (fase 4): parpadeo de llama acotado y
    /// determinista por semilla de brasero.</summary>
    public static class AmbientMath
    {
        public static float Flicker(int seed, float timeSeconds)
        {
            float phase = seed * 1.618f;
            float value = 0.62f +
                0.22f * Mathf.Sin(timeSeconds * 9.1f + phase) +
                0.16f * Mathf.Sin(timeSeconds * 23.7f + phase * 2.3f);
            return Mathf.Clamp01(value);
        }
    }
}
