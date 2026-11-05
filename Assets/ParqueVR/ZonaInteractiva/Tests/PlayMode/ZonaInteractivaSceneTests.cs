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
        public void NoLocomotionComponents()
        {
            var names = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include)
                .Select(m => m.GetType().Name)
                .Where(n => n.Contains("Locomot") || n.Contains("Teleport") || n.Contains("Turner"));
            Assert.IsEmpty(names, "El paciente no se desplaza: no debe haber locomoción, giro ni teletransporte.");
        }

        [Test]
        public void PassthroughToggleShowsRoomAndHidesPark()
        {
            var toggle = Object.FindAnyObjectByType<PassthroughToggle>();
            Assert.IsNotNull(toggle);
            Assert.IsNotNull(toggle.layer, "Falta la capa de passthrough.");

            toggle.Set(true);
            Assert.IsFalse(toggle.environment.activeSelf);
            Assert.IsFalse(toggle.layer.hidden);
            Assert.AreEqual(0f, toggle.rigCamera.backgroundColor.a, "El fondo debe ser transparente para ver la sala.");

            toggle.Set(false);
            Assert.IsTrue(toggle.environment.activeSelf);
            Assert.IsTrue(toggle.layer.hidden);
            Assert.AreEqual(CameraClearFlags.Skybox, toggle.rigCamera.clearFlags);
        }
    }
}
