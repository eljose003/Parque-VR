using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR;

namespace ParqueVR.ZonaSegura.Tests
{
    /// <summary>
    /// Sin visor, cada escena debe tener al menos una cámara que dibuje en la pantalla del editor.
    /// Registra el estado de las cámaras para diagnosticar «No cameras rendering».
    /// </summary>
    public class CameraDiagnosticsTests
    {
        [UnityTest]
        public IEnumerator SafeZoneAloneRendersToDisplay() => CheckScene("ZonaSegura_Parque");

        [UnityTest]
        public IEnumerator SafeZoneTestSceneRendersToDisplay() => CheckScene("ZonaSegura_Prueba");

        [UnityTest]
        public IEnumerator InteractiveZoneRendersToDisplay() => CheckScene("ZonaInteractiva_Modo1");

        static IEnumerator CheckScene(string scene)
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return new WaitForSecondsRealtime(4f);

            Debug.Log($"[Diagnóstico] {scene}: XR activo={XRSettings.enabled}, dispositivo={XRSettings.isDeviceActive}, " +
                      $"loaded={XRSettings.loadedDeviceName}");
            var all = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            foreach (var c in all)
            {
                Debug.Log($"[Diagnóstico] cámara {c.name}: activa={c.gameObject.activeInHierarchy} habilitada={c.enabled} " +
                          $"display={c.targetDisplay} ojo={c.stereoTargetEye} textura={(c.targetTexture != null)} " +
                          $"pos={c.transform.position} clear={c.clearFlags} tag={c.tag}");
            }

            var rendering = all.Where(c => c.isActiveAndEnabled && c.targetTexture == null && c.targetDisplay == 0).ToArray();
            Assert.IsNotEmpty(rendering, $"{scene}: ninguna cámara dibuja en la pantalla.");

            // Captura opcional de lo que ve la cámara, para revisar la escena sin abrir el editor.
            string dir = System.Environment.GetEnvironmentVariable("PVR_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) yield break;
            Capture(rendering[0], System.IO.Path.Combine(dir, scene + ".png"));

            // Pantalla del PC: los paneles superpuestos (que el visor no dibuja) se dibujan sobre la cámara
            // solo para la captura, porque sin ventana Unity no puede capturar la pantalla.
            foreach (var f in Object.FindObjectsByType<MonoBehaviour>().Where(b => b.GetType().Name == "CreamFader"))
                f.SendMessage("SetAlpha", 0f);
            yield return null;
            var overlays = Object.FindObjectsByType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            foreach (var c in overlays) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = rendering[0]; c.planeDistance = rendering[0].nearClipPlane + 0.05f; }
            Capture(rendering[0], System.IO.Path.Combine(dir, scene + "_pantalla.png"), 1600, 900);
            foreach (var c in overlays) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        static void Capture(Camera cam, string path, int width = 960, int height = 540)
        {
            var rt = new RenderTexture(width, height, 24);
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            cam.targetTexture = previous;
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
            rt.Release();
            Debug.Log($"[Diagnóstico] captura guardada en {path}");
        }
    }
}
