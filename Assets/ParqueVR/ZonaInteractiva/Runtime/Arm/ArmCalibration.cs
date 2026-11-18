using System;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>Medidas del brazo del paciente. El terapeuta puede ajustarlas a mano.</summary>
    [Serializable]
    public class ArmProfile
    {
        public ArmSide side = ArmSide.Right;
        [Tooltip("Hombro estimado: metros bajo los ojos.")]
        public float shoulderDown = 0.25f;
        [Tooltip("Hombro estimado: metros hacia el lado del brazo.")]
        public float shoulderLateral = 0.18f;
        public float upperArmLength = 0.30f;
        public float forearmLength = 0.27f;
        public float wristRadius = 0.028f;
        public float elbowRadius = 0.038f;
        [Tooltip("Orientación del cuerpo (grados), fija desde la calibración porque el paciente está sentado.")]
        public float bodyYaw;
        public bool calibrated;

        public ArmProfile Clone() => (ArmProfile)MemberwiseClone();
    }

    /// <summary>
    /// Calibración sin dependencias de escena: el paciente sentado extiende la mano afectada
    /// hacia adelante y la mantiene quieta. Con eso se fijan la orientación del cuerpo y el
    /// largo del brazo, repartido entre brazo y antebrazo.
    /// </summary>
    [Serializable]
    public class ArmCalibration
    {
        public float holdSeconds = 2f;
        [Tooltip("Velocidad máxima de la muñeca para considerarla quieta (m/s).")]
        public float stillSpeed = 0.05f;
        [Tooltip("La mano debe estar al menos así de adelante de los ojos (m) para contar como brazo extendido.")]
        public float minForward = 0.35f;
        [Tooltip("Parte del largo total que corresponde al brazo superior.")]
        public float upperArmRatio = 0.53f;

        public float HeldFor { get; private set; }

        Vector3 lastWrist;
        bool hasLast;

        public void Reset()
        {
            HeldFor = 0f;
            hasLast = false;
        }

        /// <summary>Entrega una muestra por cuadro. Devuelve true cuando la calibración terminó.</summary>
        public bool AddSample(float dt, Vector3 head, Vector3 headForward, Vector3 wrist, ArmProfile profile)
        {
            if (dt <= 0f) return false;

            float speed = hasLast ? Vector3.Distance(wrist, lastWrist) / dt : float.MaxValue;
            lastWrist = wrist;
            hasLast = true;

            Vector3 flatForward = Vector3.ProjectOnPlane(headForward, Vector3.up);
            if (flatForward.sqrMagnitude < 1e-6f) { HeldFor = 0f; return false; }
            flatForward.Normalize();
            float forward = Vector3.Dot(wrist - head, flatForward);

            if (speed > stillSpeed || forward < minForward)
            {
                HeldFor = 0f;
                return false;
            }

            HeldFor += dt;
            if (HeldFor < holdSeconds) return false;

            Apply(head, flatForward, wrist, profile);
            return true;
        }

        /// <summary>Calcula las medidas desde una pose con el brazo extendido.</summary>
        public void Apply(Vector3 head, Vector3 flatForward, Vector3 wrist, ArmProfile profile)
        {
            profile.bodyYaw = Quaternion.LookRotation(flatForward, Vector3.up).eulerAngles.y;
            Vector3 shoulder = ArmMath.EstimateShoulder(head, profile.bodyYaw, profile.side,
                profile.shoulderDown, profile.shoulderLateral);
            // El brazo extendido no queda del todo recto: se suma un 3 % para que el codo pueda doblar.
            float reach = Vector3.Distance(shoulder, wrist) * 1.03f;
            profile.upperArmLength = reach * upperArmRatio;
            profile.forearmLength = reach - profile.upperArmLength;
            profile.calibrated = true;
        }
    }
}
