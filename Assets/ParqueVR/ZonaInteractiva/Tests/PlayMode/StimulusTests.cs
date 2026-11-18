using System.Collections;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using ParqueVR.ZonaInteractiva.Stimuli;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F7: estímulos según la fase y el nivel de la escalera, sin visor.</summary>
    public class StimulusTests
    {
        SessionStateMachine m;
        StimulusDirector director;

        [UnitySetUp]
        public IEnumerator Load()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("ZonaInteractiva_Modo1", LoadSceneMode.Single);
            yield return null;
            m = Object.FindAnyObjectByType<SessionOrchestrator>().Machine;
            director = Object.FindAnyObjectByType<StimulusDirector>();
            Object.FindAnyObjectByType<ArmCalibrator>().CalibrateWithDefaults();
            director.nearEvery = 0.3f; // acelera el ritmo para la prueba
            director.landStay = 1f;
        }

        [UnityTest]
        public IEnumerator NoStimuliInTheActivePhase()
        {
            m.SkipStep(); // etapa 1, activa
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0, director.ActiveElements);
        }

        [UnityTest]
        public IEnumerator CalmPhaseDropsLeavesAroundThePatient()
        {
            m.SkipStep(); m.SkipStep(); // etapa 1, tranquila (nivel 1)
            Assert.AreEqual(1, m.Level);
            yield return new WaitForSecondsRealtime(1f);
            Assert.Greater(director.ActiveElements, 0, "Caen hojas o semillas cerca del paciente.");
            Assert.AreEqual(0, director.RestingOnArm, "En el nivel 1 nada toca el brazo.");
        }

        [UnityTest]
        public IEnumerator LeavesLandOnTheArmAndFallWhenItMovesFast()
        {
            m.SkipStep(); m.SkipStep();
            director.ForceLand(3);
            Assert.AreEqual(3, director.RestingOnArm);
            yield return new WaitForSecondsRealtime(2.8f); // llegan al brazo
            director.ReleaseFromArm(); // lo que hace un movimiento brusco del brazo
            Assert.AreEqual(0, director.RestingOnArm);
        }

        [UnityTest]
        public IEnumerator BirdArrivesAtLevelThree()
        {
            m.SkipStep(); m.SkipStep();
            m.ForceLevel(3);
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(Bird.Phase.Arriving, director.Bird.State);
            director.Bird.Leave();
            Assert.AreEqual(Bird.Phase.Leaving, director.Bird.State, "Al irse, la rama suelta hojas.");
        }

        [UnityTest]
        public IEnumerator ButterflyVisitsOnceAtLevelFour()
        {
            m.SkipStep(); m.SkipStep();
            m.ForceLevel(4);
            yield return new WaitForSecondsRealtime(6.5f);
            Assert.AreNotEqual(Butterfly.Phase.Away, director.Butterfly.State);
            Assert.IsNotNull(director.Butterfly.Anchor, "Va hacia un punto de apoyo del brazo.");
        }

        [UnityTest]
        public IEnumerator PauseFreezesEverything()
        {
            m.SkipStep(); m.SkipStep();
            yield return new WaitForSecondsRealtime(0.8f);
            m.SetPaused(true);
            int count = director.ActiveElements;
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(director.Paused);
            Assert.AreEqual(count, director.ActiveElements, "En pausa no aparecen ni desaparecen elementos.");
        }
    }
}
