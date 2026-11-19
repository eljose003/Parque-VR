using System.Collections;
using System.Linq;
using NUnit.Framework;
using ParqueVR.Core;
using ParqueVR.ZonaSegura;
using SafeZone.Breathing;
using SafeZone.Interaction;
using SafeZone.Rig;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParqueVR.ZonaSegura.Tests
{
    /// <summary>
    /// Abre la escena ZonaSegura_Prueba y comprueba que la zona segura funcione con el rig de Meta
    /// sin haber modificado sus archivos. Corre en el editor, sin visor.
    /// </summary>
    public class SafeZoneTestSceneTests
    {
        const string LauncherScene = "ZonaSegura_Prueba";
        const string SafeZoneScene = "ZonaSegura_Parque";

        [UnitySetUp]
        public IEnumerator LoadLauncher()
        {
            // Sin visor, el SDK de Meta avisa por consola que no hay dispositivo.
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(LauncherScene, LoadSceneMode.Single);

            var loader = Object.FindAnyObjectByType<SafeZoneSceneLoader>();
            Assert.IsNotNull(loader, "Falta el cargador de la zona segura en la escena de Meta.");

            float timeout = 20f;
            while (!loader.IsLoaded && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(loader.IsLoaded, "La zona segura no terminó de cargar.");

            // El rig se recentra a los 0,7 s; se espera un poco más.
            yield return new WaitForSecondsRealtime(1.5f);
        }

        [Test]
        public void SafeZoneIsLoadedAndActive()
        {
            Assert.AreEqual(SafeZoneScene, SceneManager.GetActiveScene().name,
                "La zona segura debe ser la escena activa para usar su cielo y su luz.");
        }

        [Test]
        public void SafeZonePlacesTheMetaRigOnTheBench()
        {
            var rig = Object.FindAnyObjectByType<OVRCameraRig>();
            var placer = Object.FindAnyObjectByType<SeatedRigPlacer>();
            Assert.IsNotNull(rig, "Falta el rig de Meta.");
            Assert.IsNotNull(placer, "Falta el ubicador de la zona segura.");

            Assert.AreSame(rig.transform, rig.transform.root, "El rig de Meta debe estar en la raíz de la escena.");
            Assert.AreSame(Camera.main, placer.ActiveCamera, "La zona segura debe usar la cámara del rig de Meta.");

            Vector3 eye = Camera.main.transform.position;
            Vector3 anchor = placer.transform.position;
            Assert.Less(Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(anchor.x, anchor.z)), 0.05f,
                "La cabeza del paciente debe quedar sobre la banca.");
        }

        [Test]
        public void WithoutHeadsetTheCameraIsAtSeatedEyeHeight()
        {
            var preview = Object.FindAnyObjectByType<NoHeadsetPreview>();
            Assert.IsNotNull(preview, "Falta la vista previa sin visor.");
            float eyeY = Camera.main.transform.position.y;
            float benchY = Object.FindAnyObjectByType<SeatedRigPlacer>().transform.position.y;
            Assert.AreEqual(preview.seatedEyeHeight, eyeY - benchY, 0.05f,
                "Sin visor, la cámara debe quedar a la altura de los ojos de una persona sentada.");
        }

        [Test]
        public void SafeZoneAddsItsFadeAndGazeToTheMetaCamera()
        {
            var cam = Camera.main;
            Assert.IsNotNull(cam.GetComponent<ScreenFader>(), "Falta el fundido de la zona segura en la cámara.");
            Assert.IsNotNull(cam.GetComponent<GazeDwellPointer>(), "Falta la selección por mirada en la cámara.");
        }

        [Test]
        public void HandAndControllerPointersAreReady()
        {
            var pointers = Object.FindObjectsByType<MetaDwellPointer>();
            Assert.AreEqual(2, pointers.Length, "Debe haber un puntero por mano.");
            foreach (var p in pointers)
            {
                Assert.IsNotNull(p.hand, $"{p.name} no tiene mano asignada.");
                Assert.IsNotNull(p.controllerAnchor, $"{p.name} no tiene control asignado.");
                Assert.IsNotNull(p.line, $"{p.name} no tiene rayo.");
            }
            Assert.AreNotEqual(pointers[0].controller, pointers[1].controller, "Cada puntero debe usar un control distinto.");
        }

        [UnityTest]
        public IEnumerator PatientSeesOnlyPauseAndFinish()
        {
            var controller = Object.FindAnyObjectByType<BreathingController>();
            Assert.AreNotEqual(ExerciseState.Idle, controller.State, "La respiración empieza sola.");

            var patient = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).First(c => c.name == "ControlCanvas_Paciente");
            Assert.AreEqual(RenderMode.WorldSpace, patient.renderMode, "El panel del paciente está en el visor.");
            var visible = patient.GetComponentsInChildren<UnityEngine.UI.Button>().Select(b => b.name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "Button_Finish", "Button_StartPause" }, visible, "Solo Pausar/Continuar y Terminar.");

            // El paciente pausa con el rayo de la mano (o la mirada) sobre el botón.
            var start = DwellTarget.Active.First(t => t.button != null && t.button.transform.parent == patient.transform && t.button.name == "Button_StartPause");
            Vector3 origin = Camera.main.transform.position;
            Assert.IsTrue(start.Raycast(new Ray(origin, (start.transform.position - origin).normalized), 6f, out _), "El rayo alcanza el botón.");
            start.Activate();
            yield return null;
            Assert.AreEqual(ExerciseState.Paused, controller.State);

            if (SafeZoneUiAdapter.ControlsOnDesktop)
            {
                var therapist = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).First(c => c.name == "ControlCanvas_Terapeuta");
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, therapist.renderMode, "La copia completa va en la pantalla del PC.");
                var modes = therapist.GetComponentsInChildren<UnityEngine.UI.Button>().Count(b => b.name.StartsWith("Mode_"));
                Assert.AreEqual(3, modes, "El terapeuta tiene los tres modos.");
                therapist.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Button_StartPause").onClick.Invoke();
                yield return null;
                Assert.AreNotEqual(ExerciseState.Paused, controller.State, "La copia controla la misma respiración.");
            }
        }
    }
}
