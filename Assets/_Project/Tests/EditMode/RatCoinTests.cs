using System;
using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    /// <summary>
    /// Fase 1 v0.4: Rat Coin único. Bolsa en riesgo durante la
    /// bajada, guardado en campamento; al morir se pierde la mitad
    /// de la bolsa (redondeo a favor del jugador: se pierde
    /// floor(bolsa/2) y se guarda el resto), al ganar se guarda la
    /// bolsa entera. Drops enemigos pequeños y revivir simulado
    /// una sola vez por partida.
    /// </summary>
    public sealed class RatCoinTests
    {
        // ---------- Liquidación de la bolsa ----------

        [Test]
        public void SettleBag_MuerteBolsaPar_PierdeLaMitadExacta()
        {
            RatCoinSettlement s = Economy.SettleBag(40, won: false);
            Assert.AreEqual(40, s.Bag);
            Assert.AreEqual(20, s.Lost);
            Assert.AreEqual(20, s.Banked);
        }

        [Test]
        public void SettleBag_MuerteBolsaImpar_RedondeoAFavorDelJugador()
        {
            // Se pierde floor(5/2) = 2 y se guardan 3: la moneda
            // impar se queda con el jugador.
            RatCoinSettlement s = Economy.SettleBag(5, won: false);
            Assert.AreEqual(2, s.Lost);
            Assert.AreEqual(3, s.Banked);
            Assert.AreEqual(s.Bag, s.Lost + s.Banked);
        }

        [Test]
        public void SettleBag_MuerteConUnaMoneda_NoPierdeNada()
        {
            RatCoinSettlement s = Economy.SettleBag(1, won: false);
            Assert.AreEqual(0, s.Lost);
            Assert.AreEqual(1, s.Banked);
        }

        [Test]
        public void SettleBag_MuerteSinBolsa_NadaQuePerderNiGuardar()
        {
            RatCoinSettlement s = Economy.SettleBag(0, won: false);
            Assert.AreEqual(0, s.Lost);
            Assert.AreEqual(0, s.Banked);
        }

        [Test]
        public void SettleBag_Victoria_GuardaLaBolsaEntera()
        {
            RatCoinSettlement s = Economy.SettleBag(37, won: true);
            Assert.AreEqual(0, s.Lost);
            Assert.AreEqual(37, s.Banked);
        }

        [Test]
        public void SettleBag_BolsaNegativa_Lanza()
        {
            Assert.Catch<ArgumentOutOfRangeException>(
                () => Economy.SettleBag(-1, won: false));
        }

        // ---------- Drops enemigos ----------

        [Test]
        public void EnemyDropRange_NormalEliteYSinRecompensa()
        {
            Economy.EnemyDropRange(isElite: false, grantsReward: true,
                out int min, out int max);
            Assert.AreEqual(1, min);
            Assert.AreEqual(3, max);

            Economy.EnemyDropRange(isElite: true, grantsReward: true,
                out min, out max);
            Assert.AreEqual(15, min);
            Assert.AreEqual(25, max);

            // Invocados del jefe e híbridos de tañido: sin drop,
            // sean élite o no (sin farmeo).
            Economy.EnemyDropRange(isElite: false, grantsReward: false,
                out min, out max);
            Assert.AreEqual(0, min);
            Assert.AreEqual(0, max);
            Economy.EnemyDropRange(isElite: true, grantsReward: false,
                out min, out max);
            Assert.AreEqual(0, min);
            Assert.AreEqual(0, max);
        }

        [Test]
        public void RollEnemyDrop_DentroDeRangoYDeterminista()
        {
            var rng = new SplitMix64(12345UL);
            for (int i = 0; i < 200; i++)
            {
                int drop = Economy.RollEnemyDrop(
                    isElite: false, grantsReward: true, ref rng);
                Assert.GreaterOrEqual(drop, 1);
                Assert.LessOrEqual(drop, 3);
            }
            rng = new SplitMix64(999UL);
            for (int i = 0; i < 200; i++)
            {
                int drop = Economy.RollEnemyDrop(
                    isElite: true, grantsReward: true, ref rng);
                Assert.GreaterOrEqual(drop, 15);
                Assert.LessOrEqual(drop, 25);
            }

            var a = new SplitMix64(7UL);
            var b = new SplitMix64(7UL);
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(
                    Economy.RollEnemyDrop(false, true, ref a),
                    Economy.RollEnemyDrop(false, true, ref b));
        }

        [Test]
        public void BossDrop_Es50Exactos()
        {
            Assert.AreEqual(50, Economy.BossRatCoinDrop);
        }

        // ---------- Bolsa / recogido / gastado ----------

        [Test]
        public void Bolsa_RecogidoYGastadoSeCuentanAparte()
        {
            RingState state = RingState.NewRun(42UL);
            state.GainRatCoin(30);
            state.GainRatCoin(12);
            Assert.AreEqual(42, state.Economy.RatCoinBag);
            Assert.AreEqual(42, state.Economy.RatCoinCollected);
            Assert.AreEqual(0, state.Economy.RatCoinSpent);

            Assert.IsTrue(state.SpendRatCoin(12));
            Assert.AreEqual(30, state.Economy.RatCoinBag);
            Assert.AreEqual(42, state.Economy.RatCoinCollected,
                "Gastar no borra lo recogido en la partida.");
            Assert.AreEqual(12, state.Economy.RatCoinSpent);

            Assert.IsFalse(state.SpendRatCoin(31));
            Assert.AreEqual(30, state.Economy.RatCoinBag);
            Assert.AreEqual(12, state.Economy.RatCoinSpent,
                "Un gasto fallido no cuenta como gastado.");
        }

        [Test]
        public void Bolsa_SinIngresosTrasMorir()
        {
            RingState state = RingState.NewRun(42UL);
            state.GainRatCoin(10);
            state.Die();
            state.GainRatCoin(50);
            Assert.AreEqual(10, state.Economy.RatCoinBag);
            Assert.AreEqual(10, state.Economy.RatCoinCollected);
            Assert.IsFalse(state.SpendRatCoin(1));
        }

        [Test]
        public void BossReward_SoloTrasVictoriaUnaVezYSuma200ALaBolsa()
        {
            RingState state = RingState.NewRun(42UL);
            Assert.IsFalse(state.TryClaimBossReward(),
                "Sin victoria no hay drop del jefe.");
            CollectAllSeals(state);
            Assert.IsTrue(state.TryOpenCenterDoor());
            Assert.IsTrue(state.TryBeginBossEncounter());
            state.GainRatCoin(10);
            Assert.IsFalse(state.TryClaimBossReward(),
                "Durante el jefe tampoco: la muerte puede ganar aún.");
            Assert.IsTrue(state.Win());

            Assert.IsTrue(state.TryClaimBossReward());
            Assert.AreEqual(210, state.Economy.RatCoinBag);
            Assert.AreEqual(210, state.Economy.RatCoinCollected);
            Assert.IsFalse(state.TryClaimBossReward(),
                "El drop del jefe paga una sola vez.");
            Assert.AreEqual(210, state.Economy.RatCoinBag);
        }

        // ---------- Revivir simulado (1 vez por partida) ----------

        [Test]
        public void Revive_OfertaUnaSolaVezYAceptarLaConsume()
        {
            RingState state = RingState.NewRun(42UL);
            Assert.IsFalse(state.ReviveOfferPending);
            Assert.IsFalse(state.ReviveUsed);

            Assert.IsTrue(state.TryBeginReviveOffer());
            Assert.IsTrue(state.ReviveOfferPending);
            Assert.AreEqual(ReviveOffer.OfferSeconds,
                state.ReviveSecondsRemaining, 0.0001f);
            Assert.IsFalse(state.TryBeginReviveOffer(),
                "No hay dos ofertas a la vez.");

            Assert.IsTrue(state.AcceptReviveOffer());
            Assert.IsFalse(state.ReviveOfferPending);
            Assert.IsTrue(state.ReviveUsed);
            Assert.IsFalse(state.AcceptReviveOffer(),
                "Aceptar dos veces no revive dos veces.");
            Assert.IsFalse(state.TryBeginReviveOffer(),
                "Segunda muerte en la misma partida: sin oferta.");
        }

        [Test]
        public void Revive_RechazarCierraLaOfertaSinRevivir()
        {
            RingState state = RingState.NewRun(42UL);
            Assert.IsTrue(state.TryBeginReviveOffer());
            Assert.IsTrue(state.DeclineReviveOffer());
            Assert.IsFalse(state.ReviveOfferPending);
            Assert.IsFalse(state.ReviveUsed);
            Assert.IsFalse(state.DeclineReviveOffer());
            Assert.IsFalse(state.TryBeginReviveOffer(),
                "La oferta rechazada no se vuelve a ofrecer.");
        }

        [Test]
        public void Revive_CuentaAtrasExpiraYNoRevivie()
        {
            RingState state = RingState.NewRun(42UL);
            Assert.IsTrue(state.TryBeginReviveOffer());

            Assert.IsFalse(state.TickReviveOffer(4f),
                "Aún quedan segundos: no expira.");
            Assert.AreEqual(ReviveOffer.OfferSeconds - 4f,
                state.ReviveSecondsRemaining, 0.0001f);
            Assert.IsTrue(state.ReviveOfferPending);

            Assert.IsTrue(state.TickReviveOffer(
                ReviveOffer.OfferSeconds),
                "Al agotarse la cuenta atrás expira.");
            Assert.IsFalse(state.ReviveOfferPending);
            Assert.IsFalse(state.ReviveUsed);
            Assert.AreEqual(0f, state.ReviveSecondsRemaining, 0.0001f);
            Assert.IsFalse(state.TickReviveOffer(1f),
                "Sin oferta pendiente el tick no expira nada.");
        }

        [Test]
        public void Revive_SinOfertaTrasMorirDelTodoOGanar()
        {
            RingState dead = RingState.NewRun(42UL);
            dead.Die();
            Assert.IsFalse(dead.TryBeginReviveOffer(),
                "La oferta se abre antes de cerrar la muerte; " +
                "una vez muerta la partida no hay oferta.");

            RingState won = RingState.NewRun(42UL);
            CollectAllSeals(won);
            Assert.IsTrue(won.TryOpenCenterDoor());
            Assert.IsTrue(won.TryBeginBossEncounter());
            Assert.IsTrue(won.Win());
            Assert.IsFalse(won.TryBeginReviveOffer());
        }

        [Test]
        public void Revive_ConstantesDocumentadas()
        {
            Assert.AreEqual(10f, ReviveOffer.OfferSeconds, 0.0001f);
            Assert.AreEqual(0.5f, ReviveOffer.HealthFraction, 0.0001f,
                "Revivir deja la vida al 50% del máximo.");
        }

        private static void CollectAllSeals(RingState state)
        {
            foreach (RingChamber chamber in state.Map.Chambers)
            {
                if (chamber.Role != RingRole.Seal)
                    continue;
                Assert.IsTrue(state.TryBeginEncounter(chamber.Id));
                Assert.IsTrue(state.CompleteEncounter(chamber.Id));
                Assert.IsTrue(state.TryClaimSeal(chamber.Id));
            }
            Assert.AreEqual(3, state.SealsObtained);
        }
    }
}
