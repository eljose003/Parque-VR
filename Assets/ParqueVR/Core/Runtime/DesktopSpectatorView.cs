using UnityEngine;

namespace ParqueVR.Core
{
    /// <summary>
    /// Vista del terapeuta en la pantalla del PC (con Quest Link o el .exe). Por defecto Unity copia
    /// al monitor la imagen de un ojo recortada al tamaño de la ventana, y se ve con mucho zoom. Esta
    /// cámara aparte sigue la cabeza del paciente con un campo de visión más amplio, parecido a lo que
    /// abarca el visor. Solo dibuja en el monitor: el visor no cambia.
    ///
    /// La tecla V alterna entre esta vista y la copia del ojo. En el Quest sin PC no hace nada.
    /// </summary>
    [DefaultExecutionOrder(1000)] // después del rig de Meta, que mueve la cabeza
    public class DesktopSpectatorView : MonoBehaviour
    {
        public Camera source;
        [Tooltip("Campo de visión vertical de la vista del PC (grados). El visor abarca unos 95°; 75° evita deformar las orillas.")]
        public float verticalFov = 75f;
        [Tooltip("Suavizado del giro (0 = sigue la cabeza tal cual). Hace la vista más cómoda de mirar.")]
        [Range(0f, 0.9f)] public float rotationSmoothing = 0.5f;
        public bool wide = true;

        public Camera View { get; private set; }

        static bool OnDesktop => !Application.isMobilePlatform;
        static bool HeadsetPresent => OVRNodeStateProperties.IsHmdPresent();

        void Start()
        {
            if (!OnDesktop || source == null) { enabled = false; return; }
            var go = new GameObject("DesktopSpectatorCamera");
            go.transform.SetParent(transform, false);
            View = go.AddComponent<Camera>();
            View.CopyFrom(source);
            View.stereoTargetEye = StereoTargetEyeMask.None; // solo el monitor
            View.targetDisplay = 0;
            View.depth = source.depth + 1;
            View.fieldOfView = verticalFov;
            go.tag = "Untagged"; // Camera.main sigue siendo la del visor
            go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            View.enabled = false;
        }

        void LateUpdate()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame) wide = !wide;
            if (View == null) return;

            // Sin visor, la vista previa del editor ya muestra la cámara del rig.
            View.enabled = wide && HeadsetPresent;
            if (!View.enabled) return;

            // El fondo cambia entre la sala (transparente) y el parque: se copia cada cuadro.
            View.clearFlags = source.clearFlags;
            View.backgroundColor = source.backgroundColor;
            View.cullingMask = source.cullingMask;
            View.fieldOfView = verticalFov;

            var t = View.transform;
            float k = 1f - Mathf.Pow(rotationSmoothing, Time.unscaledDeltaTime * 60f);
            t.position = source.transform.position;
            t.rotation = Quaternion.Slerp(t.rotation, source.transform.rotation, rotationSmoothing <= 0f ? 1f : k);
        }
    }
}
