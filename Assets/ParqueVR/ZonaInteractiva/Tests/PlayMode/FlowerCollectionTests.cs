using System.Collections;
using System.Linq;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Flowers;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F4: recolección de flores dentro de la escena, sin visor.</summary>
    public class FlowerCollectionTests
    {
        SessionStateMachine m;
        FlowerCollection collection;

        [UnitySetUp]
        public IEnumerator Load()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("ZonaInteractiva_Modo1", LoadSceneMode.Single);
            yield return null;
            m = Object.FindAnyObjectByType<SessionOrchestrator>().Machine;
            collection = Object.FindAnyObjectByType<FlowerCollection>();
            Object.FindAnyObjectByType<ArmCalibrator>().CalibrateWithDefaults();
        }

        IEnumerator ToActivePhase()
        {
            m.SkipStep(); // entrada → fase activa de la etapa 1
            Assert.AreEqual(new SessionStep(StepKind.ActivePhase, 1), m.Step);
            yield return new WaitForSecondsRealtime(0.8f); // las flores aparecen con un fundido
        }

        [UnityTest]
        public IEnumerator FlowersAppearOnlyInTheActivePhase()
        {
            Assert.AreEqual(0, collection.AvailableCount, "Sin flores fuera de la fase activa.");
            yield return ToActivePhase();
            Assert.AreEqual(5, collection.AvailableCount);
            Assert.AreEqual(3, collection.Flowers.Where(f => f.State != FlowerState.Hidden).Select(f => f.color).Distinct().Count(),
                "Hay flores de los tres colores.");

            m.SkipStep(); // fase tranquila
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.AreEqual(0, collection.AvailableCount, "Las flores se ocultan con un fundido.");
        }

        [UnityTest]
        public IEnumerator CorrectBasketCollectsAndRefills()
        {
            yield return ToActivePhase();
            var flower = collection.Flowers.First(f => f.State == FlowerState.Idle);
            var basket = collection.baskets.First(b => b.color == flower.color);

            Assert.AreSame(flower, collection.TryGrab(flower.GrabPoint, 0.05f));
            flower.FollowGrab(basket.CenterTop);
            collection.Release(flower);

            Assert.AreEqual(FlowerState.Collected, flower.State);
            Assert.AreEqual(1, collection.CollectedCount);
            yield return new WaitForSecondsRealtime(2.2f);
            Assert.AreEqual(5, collection.AvailableCount, "Aparece otra flor para que la fase dure lo mismo.");
        }

        [UnityTest]
        public IEnumerator WrongBasketReturnsTheFlowerHome()
        {
            yield return ToActivePhase();
            var flower = collection.Flowers.First(f => f.State == FlowerState.Idle);
            var wrong = collection.baskets.First(b => b.color != flower.color);
            Vector3 home = flower.Home;

            collection.TryGrab(flower.GrabPoint, 0.05f);
            flower.FollowGrab(wrong.CenterTop);
            collection.Release(flower);

            Assert.AreEqual(FlowerState.Returning, flower.State);
            Assert.AreEqual(0, collection.CollectedCount);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(FlowerState.Idle, flower.State);
            Assert.Less(Vector3.Distance(home, flower.transform.position), 0.01f);
        }

        [UnityTest]
        public IEnumerator PauseFreezesFlowers()
        {
            yield return ToActivePhase();
            m.SetPaused(true);
            Assert.IsTrue(collection.Paused);
            var flower = collection.Flowers.First(f => f.State == FlowerState.Idle);
            Assert.IsNull(collection.TryGrab(flower.GrabPoint, 0.05f), "En pausa no se agarra.");
            m.SetPaused(false);
            Assert.IsFalse(collection.Paused);
        }
    }
}
