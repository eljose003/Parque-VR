using System.Collections.Generic;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F3: flujo de la sesión del Modo 1 y reglas de la escalera, sin visor.</summary>
    public class SessionStateMachineTests
    {
        SessionConfig config;
        SessionStateMachine m;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<SessionConfig>();
            m = new SessionStateMachine(config, new Mode1());
            m.Start();
            m.CompletePreparation();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        // Avanza en pasos de 0,1 s, como cuadros.
        void Run(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += 0.1f) m.Tick(0.1f);
        }

        [Test]
        public void FullSessionFollowsTheScriptAndLastsNineMinutes()
        {
            var seen = new List<SessionStep> { m.Step };
            m.StepChanged += s => seen.Add(s);

            Run(540f + 1f);

            var expected = new[]
            {
                new SessionStep(StepKind.Entry),
                new SessionStep(StepKind.ActivePhase, 1), new SessionStep(StepKind.CalmPhase, 1),
                new SessionStep(StepKind.ActivePhase, 2), new SessionStep(StepKind.CalmPhase, 2),
                new SessionStep(StepKind.ActivePhase, 3), new SessionStep(StepKind.CalmPhase, 3),
                new SessionStep(StepKind.Closing), new SessionStep(StepKind.Finished),
            };
            CollectionAssert.AreEqual(expected, seen);
            Assert.IsTrue(m.Finished);
            Assert.AreEqual(540f, m.SessionElapsed, 0.2f, "45 s + 6 fases de 1:15 + 45 s = 9 min.");
        }

        [Test]
        public void PreparationWaitsForCalibrationWhenItHasNoDuration()
        {
            var fresh = new SessionStateMachine(config, new Mode1());
            fresh.Start();
            for (int i = 0; i < 100; i++) fresh.Tick(1f);
            Assert.AreEqual(StepKind.Preparation, fresh.Step.kind);
            fresh.CompletePreparation();
            Assert.AreEqual(StepKind.Entry, fresh.Step.kind);
        }

        [Test]
        public void PauseKeepsTheRemainingTime()
        {
            Run(45f + 30f); // 30 s dentro de la fase activa de la etapa 1
            float remaining = m.StepRemaining;

            m.SetPaused(true);
            Run(120f);
            Assert.AreEqual(remaining, m.StepRemaining, 0.01f);
            Assert.AreEqual(new SessionStep(StepKind.ActivePhase, 1), m.Step);

            m.SetPaused(false);
            Run(10f);
            Assert.AreEqual(remaining - 10f, m.StepRemaining, 0.2f);
        }

        [Test]
        public void LadderStartsAtTheLowestLevelAndRisesAtHalfTheCalmPhase()
        {
            Run(45f + 75f + 1f); // entra a la fase tranquila de la etapa 1
            Assert.AreEqual(new SessionStep(StepKind.CalmPhase, 1), m.Step);
            Assert.AreEqual(1, m.Level);
            Assert.IsTrue(m.StimuliActive);

            Run(36f); // ~37 s: todavía antes de la mitad
            Assert.AreEqual(1, m.Level);
            Run(2f);  // pasa la mitad (37,5 s)
            Assert.AreEqual(2, m.Level);

            Run(37f + 75f + 1f); // fase tranquila de la etapa 2
            Assert.AreEqual(new SessionStep(StepKind.CalmPhase, 2), m.Step);
            Assert.AreEqual(2, m.Level);
        }

        [Test]
        public void ReturningFromSafeZoneLowersOneLevelAndBlocksTheRise()
        {
            Run(45f + 75f + 40f); // fase tranquila etapa 1, ya subió a 2
            Assert.AreEqual(2, m.Level);

            m.EnterSafeZone();
            m.ExitSafeZone();
            Assert.AreEqual(1, m.Level);

            Run(config.calmAfterSafeZoneSeconds + 30f);
            Assert.AreEqual(1, m.Level, "No sube hasta la siguiente fase tranquila.");

            Run(75f + 10f); // siguiente fase tranquila (etapa 2) en su nivel normal
            Assert.AreEqual(new SessionStep(StepKind.CalmPhase, 2), m.Step);
            Assert.AreEqual(2, m.Level);
        }

        [Test]
        public void TimeInSafeZoneAndTheCalmAfterDoNotCountForTheSession()
        {
            Run(45f + 20f);
            float elapsed = m.SessionElapsed;
            float remaining = m.StepRemaining;

            m.EnterSafeZone();
            Assert.IsFalse(m.Running);
            Run(300f);
            m.ExitSafeZone();
            Assert.IsFalse(m.StimuliActive, "Calma sin estímulos al volver.");
            Run(config.calmAfterSafeZoneSeconds);

            Assert.AreEqual(elapsed, m.SessionElapsed, 0.2f);
            Assert.AreEqual(remaining, m.StepRemaining, 0.2f);
            Assert.IsTrue(m.Running);
        }

        [Test]
        public void EndingFromSafeZoneGoesStraightToClosing()
        {
            Run(45f + 20f);
            m.EnterSafeZone();
            m.EndFromSafeZone();
            Assert.AreEqual(StepKind.Closing, m.Step.kind);
            Run(45f + 1f);
            Assert.IsTrue(m.Finished);
        }

        [Test]
        public void FinishingInSafeZoneEndsTheSession()
        {
            Run(45f + 20f);
            m.EnterSafeZone();
            m.FinishFromSafeZone();
            Assert.IsTrue(m.Finished, "Terminar en la zona segura termina la experiencia sin cierre por el parque.");
            Assert.IsFalse(m.InSafeZone);
        }

        [Test]
        public void LevelZeroIsTheFloor()
        {
            m.ForceLevel(0);
            m.EnterSafeZone();
            m.ExitSafeZone();
            Assert.AreEqual(0, m.Level);
        }

        [Test]
        public void SnapshotExposesTheState()
        {
            Run(45f + 75f + 10f);
            m.SetPaused(true);
            var s = m.Snapshot();
            Assert.AreEqual("Modo 1", s.mode);
            Assert.AreEqual(new SessionStep(StepKind.CalmPhase, 1), s.step);
            Assert.AreEqual(1, s.level);
            Assert.IsTrue(s.paused);
            Assert.IsFalse(s.stimuliActive);
            Assert.AreEqual(65f, s.stepRemaining, 0.2f);
        }
    }
}
