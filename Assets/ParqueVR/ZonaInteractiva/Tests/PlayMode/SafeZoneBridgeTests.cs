using System.Collections;
using System.Linq;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Bridge = ParqueVR.ZonaInteractiva.SafeZoneBridge.SafeZoneBridge;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F8: la app arranca en Inicio, pasa a la zona interactiva y entra y vuelve de la zona segura.</summary>
    public class SafeZoneBridgeTests
    {
        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            for (float t = 0f; t < timeout && !condition(); t += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(condition(), "Se agotó el tiempo de espera.");
        }

        [UnityTest]
        public IEnumerator FinishInTheSafeZoneClosesTheParkGradually()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Inicio", LoadSceneMode.Single);
            yield return WaitUntil(() => Object.FindAnyObjectByType<Bridge>() != null, 10f);
            var bridge = Object.FindAnyObjectByType<Bridge>();
            yield return WaitUntil(() => bridge.Ready, 15f);
            var m = Object.FindAnyObjectByType<SessionOrchestrator>().Machine;
            Object.FindAnyObjectByType<ArmCalibrator>().CalibrateWithDefaults();
            m.SkipStep(); m.SkipStep(); // etapa 1, tranquila

            bridge.RequestEnter();
            yield return WaitUntil(() => bridge.InSafeZone, 15f);

            // El paciente pulsa Terminar sin haber empezado la respiración.
            var finish = bridge.SafeZone.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Button>(true)).First(b => b.name == "Button_Finish");
            finish.onClick.Invoke();
            yield return WaitUntil(() => !bridge.InSafeZone && !bridge.Busy, 20f);

            Assert.AreEqual(StepKind.Closing, m.Step.kind, "Terminar lleva al cierre, que desarma el parque de a poco.");
            var reveal = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Transition.ParkReveal>();
            var planter = GameObject.Find("Interactive").transform.Find("Planter");
            Assert.Greater(reveal.Progress, 0.8f, "Tras el crema se ve el parque, no la sala de golpe.");
            Assert.Greater(reveal.ItemVisibility(planter), 0.8f, "La jardinera sigue a la vista al empezar el cierre.");

            // Al saltar al final, el parque igual se desarma en unos segundos y no de golpe.
            m.SkipStep();
            Assert.IsTrue(m.Finished);
            yield return null;
            Assert.Greater(reveal.Progress, 0.5f, "El salto no oculta el parque en un cuadro.");
            yield return WaitUntil(() => reveal.Progress <= 0f && reveal.ItemVisibility(planter) <= 1e-3f, 10f);
            Assert.IsTrue(reveal.ShowingRoom, "Queda la sala real.");
            Assert.IsFalse(reveal.passthrough.hidden, "El passthrough está encendido.");
            Assert.AreEqual(0f, bridge.rigCamera.backgroundColor.a, "Fondo transparente para ver la sala.");
        }

        [UnityTest]
        public IEnumerator FullRoundTripToTheSafeZone()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync("Inicio", LoadSceneMode.Single);
            yield return WaitUntil(() => Object.FindAnyObjectByType<Bridge>() != null, 10f);
            var bridge = Object.FindAnyObjectByType<Bridge>();
            yield return WaitUntil(() => bridge.Ready, 15f);

            Assert.AreEqual("ZonaInteractiva_Modo1", SceneManager.GetActiveScene().name, "Inicio abre la zona interactiva.");
            Assert.IsTrue(bridge.SafeZone.isLoaded, "La zona segura queda precargada.");
            Assert.IsTrue(bridge.SafeZone.GetRootGameObjects().All(r => !r.activeSelf), "Precargada y apagada.");
            Assert.IsFalse(bridge.rigCamera.GetComponents<MonoBehaviour>().Any(c => (c.GetType().Namespace ?? "").StartsWith("SafeZone")),
                "La precarga no deja la lógica de la zona segura en la cámara (su fundido taparía la vista).");

            var m = Object.FindAnyObjectByType<SessionOrchestrator>().Machine;
            Object.FindAnyObjectByType<ArmCalibrator>().CalibrateWithDefaults();
            m.SkipStep(); // etapa 1, activa
            var step = m.Step;
            var savedRig = new Pose(bridge.rig.position, bridge.rig.rotation);

            bridge.RequestEnter();
            Assert.IsTrue(m.InSafeZone, "La sesión se congela al pedir la zona segura.");
            yield return WaitUntil(() => bridge.InSafeZone, 15f);
            Assert.AreEqual("ZonaSegura_Parque", SceneManager.GetActiveScene().name);
            Assert.IsFalse(bridge.hideInSafeZone[0].activeSelf, "El parque queda oculto."); // la zona segura tiene su propio Environment
            yield return new WaitForSecondsRealtime(1.5f); // la zona segura sienta al paciente y recentra
            Assert.IsTrue(bridge.rigCamera.GetComponents<MonoBehaviour>().Any(c => (c.GetType().Namespace ?? "").StartsWith("SafeZone")),
                "La zona segura usa la cámara del rig.");

            var breathing = bridge.SafeZone.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<global::SafeZone.Breathing.BreathingController>(true)).First();
            breathing.onExerciseCompleted.Invoke(); // la respiración terminó sola
            yield return WaitUntil(() => !bridge.InSafeZone && !bridge.Busy, 20f);

            Assert.AreEqual("ZonaInteractiva_Modo1", SceneManager.GetActiveScene().name);
            Assert.IsTrue(bridge.hideInSafeZone.All(g => g.activeSelf), "El parque, las flores y los estímulos vuelven.");
            Assert.IsFalse(bridge.rigCamera.GetComponents<MonoBehaviour>().Any(c => (c.GetType().Namespace ?? "").StartsWith("SafeZone")),
                "Se limpia lo que la zona segura agregó a la cámara.");
            Assert.Less(Vector3.Distance(savedRig.position, bridge.rig.position), 1e-3f, "El rig vuelve a su pose.");
            Assert.IsFalse(m.InSafeZone);
            Assert.AreEqual(step, m.Step, "La sesión sigue en la misma fase.");
            Assert.IsTrue(bridge.SafeZone.isLoaded && bridge.SafeZone.GetRootGameObjects().All(r => !r.activeSelf),
                "La zona segura queda precargada de nuevo para la próxima vez.");
        }
    }
}
