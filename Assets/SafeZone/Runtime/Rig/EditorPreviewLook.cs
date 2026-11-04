using UnityEngine;

namespace SafeZone.Rig
{
    /// <summary>
    /// Solo para probar sin visor: mantener el botón derecho del ratón y moverlo para mirar.
    /// Se añade automáticamente a la cámara de vista previa.
    /// </summary>
    public class EditorPreviewLook : MonoBehaviour
    {
        public float sensitivity = 0.12f;
        public float maxPitch = 60f;
        float yaw, pitch;

        void Start()
        {
            Vector3 e = transform.localEulerAngles;
            yaw = e.y;
            pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void Update()
        {
            Vector2 delta = Vector2.zero;
#if SAFEZONE_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) delta = mouse.delta.ReadValue() * sensitivity;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButton(1))
                delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * (sensitivity * 20f);
#endif
            if (delta == Vector2.zero) return;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
