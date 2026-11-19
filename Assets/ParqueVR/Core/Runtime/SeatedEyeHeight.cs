using UnityEngine;

namespace ParqueVR.Core
{
    /// <summary>
    /// Deja los ojos del paciente sentado a una altura fija sobre el suelo virtual, sin importar dónde
    /// el visor crea que está el piso. Con Quest Link, o si el límite del visor está mal configurado,
    /// el piso puede quedar mal y la vista parte muy abajo. Sube o baja el rig completo, así que las
    /// manos y la cabeza se mueven juntas y nada cambia para el brazo virtual.
    ///
    /// Se aplica una vez cuando el visor ya entrega la pose, y de nuevo al calibrar (en la sala real,
    /// antes de que aparezca el parque). Sin visor no hace nada (lo maneja NoHeadsetPreview).
    /// </summary>
    public class SeatedEyeHeight : MonoBehaviour
    {
        public Transform rigRoot;
        public Transform head;
        [Tooltip("Altura de los ojos sentado, en metros (la misma de la vista previa y de la zona segura).")]
        public float eyeHeight = 1.15f;
        [Tooltip("No se corrige si la diferencia es menor que esto (m).")]
        public float tolerance = 0.03f;
        [Tooltip("Segundos de pose válida antes del primer ajuste, para que el seguimiento se asiente.")]
        public float settleSeconds = 0.5f;

        public bool Applied { get; private set; }
        float validFor;

        static bool HeadsetPresent => OVRNodeStateProperties.IsHmdPresent();

        /// <summary>Cuánto hay que mover el rig para dejar los ojos a <paramref name="target"/>.</summary>
        public static float Offset(float headY, float target, float tolerance) =>
            Mathf.Abs(target - headY) < tolerance ? 0f : target - headY;

        void Update()
        {
            if (Applied || !HeadsetPresent || head == null) return;
            // Mientras el visor no entrega pose, la cabeza queda en el origen del rig.
            if ((head.localPosition).sqrMagnitude < 1e-6f) { validFor = 0f; return; }
            validFor += Time.unscaledDeltaTime;
            if (validFor >= settleSeconds) Apply();
        }

        public void Apply()
        {
            if (!HeadsetPresent || rigRoot == null || head == null) return;
            float d = Offset(head.position.y, eyeHeight, tolerance);
            if (d != 0f) rigRoot.position += Vector3.up * d;
            Applied = true;
        }
    }
}
