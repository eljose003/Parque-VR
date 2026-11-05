using UnityEngine;

namespace ParqueVR.Core
{
    /// <summary>
    /// Vista previa sin visor (Play en el editor). Sin visor, el rig de Meta deja la cámara
    /// a la altura del suelo y quieta. Este componente la sube a la altura de una persona
    /// sentada y permite mirar con el ratón (mantener el botón derecho).
    ///
    /// Con el visor puesto no hace nada: la cabeza la mueve el seguimiento del visor.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class NoHeadsetPreview : MonoBehaviour
    {
        [Tooltip("Altura de los ojos de una persona sentada, en metros (la misma de la zona segura).")]
        public float seatedEyeHeight = 1.15f;
        public float mouseSensitivity = 0.12f;
        public float maxPitch = 60f;

        float yaw, pitch;
        bool logged;

        static bool HeadsetPresent => OVRNodeStateProperties.IsHmdPresent();

        void Start() => Apply();

        // Después del rig de Meta, para que nada sobrescriba la pose de vista previa.
        void LateUpdate()
        {
            if (HeadsetPresent) return;

            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
            }
            Apply();
        }

        void Apply()
        {
            if (HeadsetPresent) return;

            if (OVRManager.OVRManagerinitialized && OVRManager.instance != null)
            {
                // El SDK de Meta está activo: se usa su emulación de cabeza (ejes X e Y invertidos).
                OVRManager.instance.headPoseRelativeOffsetTranslation = new Vector3(0f, seatedEyeHeight, 0f);
                OVRManager.instance.headPoseRelativeOffsetRotation = new Vector3(-pitch, -yaw, 0f);
            }
            else
            {
                // Sin visor el SDK de Meta no arranca y no mueve la cámara: se mueve directamente.
                Camera cam = Camera.main;
                if (cam == null) return;
                cam.transform.localPosition = new Vector3(0f, seatedEyeHeight, 0f);
                cam.transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (!logged)
            {
                logged = true;
                Debug.Log("[Parque VR] Sin visor: vista previa a altura de persona sentada. Botón derecho + ratón para mirar.");
            }
        }
    }
}
