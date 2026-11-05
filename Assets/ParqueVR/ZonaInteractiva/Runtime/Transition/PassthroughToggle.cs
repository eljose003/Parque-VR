using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Transition
{
    /// <summary>
    /// F0: alterna entre la sala real (passthrough) y el parque, para probar que el passthrough
    /// funciona en el visor. La apertura gradual del parque llega en F6.
    /// Tecla P en el editor o botón B del control derecho.
    /// </summary>
    public class PassthroughToggle : MonoBehaviour
    {
        public OVRPassthroughLayer layer;
        public Camera rigCamera;
        [Tooltip("Raíz del parque: se oculta mientras se ve la sala real.")]
        public GameObject environment;
        public bool startInPassthrough;

        public bool IsOn { get; private set; }

        CameraClearFlags parkClearFlags;
        Color parkBackground;
        bool cached;

        void Start()
        {
            Cache();
            Set(startInPassthrough);
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool pressed = keyboard != null && keyboard.pKey.wasPressedThisFrame;
            if (pressed || OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch)) Set(!IsOn);
        }

        public void Set(bool on)
        {
            Cache();
            IsOn = on;
            if (layer != null) layer.hidden = !on;
            if (environment != null) environment.SetActive(!on);
            if (rigCamera == null) return;

            // El passthrough se ve donde la cámara deja el fondo transparente.
            rigCamera.clearFlags = on ? CameraClearFlags.SolidColor : parkClearFlags;
            rigCamera.backgroundColor = on ? new Color(0f, 0f, 0f, 0f) : parkBackground;
        }

        void Cache()
        {
            if (cached || rigCamera == null) return;
            parkClearFlags = rigCamera.clearFlags;
            parkBackground = rigCamera.backgroundColor;
            cached = true;
        }
    }
}
