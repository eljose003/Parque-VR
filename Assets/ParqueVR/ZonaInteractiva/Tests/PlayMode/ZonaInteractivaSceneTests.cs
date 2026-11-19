using System.Collections;
using System.Linq;
using NUnit.Framework;
using ParqueVR.ZonaInteractiva.Transition;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ParqueVR.ZonaInteractiva.Tests
{
    /// <summary>F0: la escena base de la zona interactiva, en el editor y sin visor.</summary>
    public class ZonaInteractivaSceneTests
    {
        [UnitySetUp]
        public IEnumerator Load()
        {
            LogAssert.ignoreFailingMessages = true; // sin visor, el SDK de Meta avisa que no hay dispositivo
            yield return SceneManager.LoadSceneAsync("ZonaInteractiva_Modo1", LoadSceneMode.Single);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        [Test]
        public void RigIsAtRootWithSeatedEyeHeight()
        {
            var rig = Object.FindAnyObjectByType<OVRCameraRig>();
            Assert.IsNotNull(rig);
            Assert.AreSame(rig.transform, rig.transform.root, "El rig debe estar en la raíz de la escena.");
            Assert.AreEqual(1.15f, Camera.main.transform.position.y, 0.05f, "Sin visor, ojos a la altura de una persona sentada.");
        }

        [Test]
        public void BasketsAreInARowInFrontOfThePatient()
        {
            var baskets = Object.FindObjectsByType<ParqueVR.ZonaInteractiva.Flowers.Basket>(FindObjectsInactive.Include, FindObjectsSortMode.None); // ocultos hasta que se abre el parque;
            Assert.AreEqual(3, baskets.Length);
            foreach (var b in baskets)
            {
                Vector3 p = b.transform.position;
                float angle = Mathf.Abs(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg);
                Assert.LessOrEqual(angle, 35f, $"{b.name} debe quedar al frente, donde el brazo sigue a la vista.");
            }
            var collection = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Flowers.FlowerCollection>(FindObjectsInactive.Include);
            Assert.Greater(collection.basketClearance, baskets[0].dropRadius, "Una flor nunca aparece dentro de la zona de soltar.");
            foreach (var b in baskets)
                Assert.GreaterOrEqual(new Vector2(b.transform.position.x, b.transform.position.z).magnitude - collection.maxRadius,
                    0.18f, $"{b.name}: las flores más lejanas quedan antes del borde del canasto.");
            Assert.IsNotNull(Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Arm.HealthyArm>(), "Se dibuja también el brazo sano.");
            Assert.IsNotNull(Object.FindAnyObjectByType<ParqueVR.Core.SeatedEyeHeight>(), "La altura de la vista se corrige con visor.");
        }

        [Test]
        public void SessionStartsAndDebugPanelShowsIt()
        {
            var orchestrator = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Session.SessionOrchestrator>();
            Assert.IsNotNull(orchestrator, "Falta el orquestador en Session.");
            Assert.IsNotNull(orchestrator.config, "Falta el asset de configuración.");
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Session.StepKind.Preparation, orchestrator.Machine.Step.kind,
                "La sesión espera la calibración del brazo en la preparación.");

            var label = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.DebugTools.SessionDebugPanel>()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true).FirstOrDefault(t => t.name == "Label" && t.GetComponentInParent<Canvas>().name == "SessionDebugCanvas");
            Assert.IsNotNull(label, "Falta el panel de pruebas.");
            StringAssert.Contains("Preparación", label.text);
            var patient = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Session.PatientInstructions>();
            Assert.IsNotNull(patient, "Faltan las instrucciones para el paciente.");
            StringAssert.Contains("Extiende tu mano", patient.Current, "El paciente ve una frase simple.");

            string dir = System.Environment.GetEnvironmentVariable("PVR_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) return;
            Object.FindAnyObjectByType<ParkReveal>().SetProgress(1f, 5f); // captura del parque completo
            Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.SafeZoneBridge.CreamFader>()?.SetAlpha(0f); // sin el fundido de arranque
            var cam = Camera.main;
            var rt = new RenderTexture(960, 540, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            cam.targetTexture = null;
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "ZonaInteractiva_Parque.png"), tex.EncodeToPNG());
        }

        [Test]
        public void CalibrationEndsPreparationAndArmHidesWithoutHandTracking()
        {
            var calibrator = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Arm.ArmCalibrator>();
            var orchestrator = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Session.SessionOrchestrator>();
            Assert.IsNotNull(calibrator, "Falta el calibrador en ArmRig.");
            Assert.IsTrue(calibrator.Calibrating);
            Assert.IsNotNull(calibrator.arm.bodySkeleton, "Falta el esqueleto de cuerpo.");
            Assert.AreEqual(8, calibrator.arm.supportPoints.Count, "Faltan los puntos de apoyo.");

            calibrator.CalibrateWithDefaults();
            Assert.IsTrue(calibrator.arm.profile.calibrated);
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Session.StepKind.Entry, orchestrator.Machine.Step.kind);
            Assert.AreEqual(0.55f * 1.03f, calibrator.arm.profile.upperArmLength + calibrator.arm.profile.forearmLength, 0.01f);

            calibrator.arm.UpdateArm(1f);
            Assert.AreEqual(0f, calibrator.arm.Visibility, 0.001f, "Sin seguimiento de manos el brazo no se muestra.");
        }

        [Test]
        public void ArmStageFollowsTheSessionStage()
        {
            var stages = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Arm.ArmStageController>();
            var m = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Session.SessionOrchestrator>().Machine;
            Assert.IsNotNull(stages, "Falta el controlador de etapas en ArmRig.");
            Assert.AreSame(stages, stages.arm.stages);

            Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Arm.ArmCalibrator>().CalibrateWithDefaults();
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Arm.ArmStageMode.Direct, stages.Mode, "La entrada usa el brazo directo.");

            m.SkipStep(); // etapa 1, activa
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Arm.ArmStageMode.Mirror, stages.Mode);
            Assert.IsFalse(stages.HealthyGrabEnabled, "En espejo agarra la mano virtual, no la sana.");
            Assert.AreSame(stages.arm.profile.side == ParqueVR.ZonaInteractiva.Arm.ArmSide.Right ? stages.arm.leftHand : stages.arm.rightHand,
                stages.SourceHand, "En espejo la fuente es la mano sana.");

            m.SkipStep(); m.SkipStep(); // etapa 2, activa
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Arm.ArmStageMode.Direct, stages.Mode);
            Assert.IsTrue(stages.HealthyGrabEnabled);

            m.SkipStep(); m.SkipStep(); // etapa 3, activa
            Assert.AreEqual(ParqueVR.ZonaInteractiva.Arm.ArmStageMode.Attenuated, stages.Mode);
            Assert.AreEqual(0.7f, stages.attenuationFactor, 1e-4f, "El factor sale de la configuración.");
        }

        [Test]
        public void NoLocomotionComponents()
        {
            var names = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .Select(m => m.GetType().Name)
                .Where(n => n.Contains("Locomot") || n.Contains("Teleport") || n.Contains("Turner"));
            Assert.IsEmpty(names, "El paciente no se desplaza: no debe haber locomoción, giro ni teletransporte.");
        }

        [Test]
        public void SessionStartsInTheRoomAndTheParkOpensFromThePatient()
        {
            var reveal = Object.FindAnyObjectByType<ParkReveal>();
            var m = Object.FindAnyObjectByType<ParqueVR.ZonaInteractiva.Session.SessionOrchestrator>().Machine;
            Assert.IsNotNull(reveal, "Falta la apertura del parque.");
            Assert.IsNotNull(reveal.passthrough, "Falta la capa de passthrough.");
            var planter = GameObject.Find("Interactive").transform.Find("Planter"); // oculto: Find no lo ve directo
            var farTree = GameObject.Find("Neighborhood").transform.GetChild(0); // casas a 42 m o más

            reveal.Apply(2f); // preparación: la sala real
            Assert.IsTrue(reveal.ShowingRoom);
            Assert.IsFalse(reveal.passthrough.hidden);
            Assert.AreEqual(0f, reveal.rigCamera.backgroundColor.a, "Fondo transparente para ver la sala.");
            Assert.AreEqual(0f, reveal.ItemVisibility(planter), 1e-3f);
            foreach (Transform decor in GameObject.Find("Nearby").transform)
                Assert.AreEqual(0f, reveal.ItemVisibility(decor), 1e-3f, $"{decor.name} no debe verse en la sala real.");

            reveal.SetProgress(0.3f, 2f); // a un tercio de la entrada: lo cercano ya está, lo lejano no
            Assert.AreEqual(1f, reveal.ItemVisibility(planter), 1e-3f);
            Assert.AreEqual(0f, reveal.ItemVisibility(farTree), 1e-3f, "Lo lejano (el barrio) aparece después.");

            reveal.SetProgress(1f, 2f); // parque completo
            Assert.IsFalse(reveal.ShowingRoom);
            Assert.IsTrue(reveal.passthrough.hidden);
            Assert.AreEqual(CameraClearFlags.Skybox, reveal.rigCamera.clearFlags);
            Assert.AreEqual(1f, reveal.ItemVisibility(farTree), 1e-3f);
            Assert.IsFalse(reveal.skyDome.gameObject.activeSelf, "Con el parque completo se usa el skybox.");

            Assert.AreEqual(0f, RevealMath.Progress(new ParqueVR.ZonaInteractiva.Session.SessionStep(
                ParqueVR.ZonaInteractiva.Session.StepKind.Closing), 45f, 45f), 1e-4f, "El cierre termina en la sala.");
        }
    }
}
