using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    public enum ArmSide { Left, Right }

    /// <summary>
    /// Cálculos del brazo virtual, sin estado, para probarlos sin visor.
    /// </summary>
    public static class ArmMath
    {
        /// <summary>
        /// Hombro estimado desde la cabeza de una persona sentada. El cuerpo se considera fijo
        /// desde la calibración, así que se usa su orientación (yaw) y no la de la cabeza.
        /// </summary>
        public static Vector3 EstimateShoulder(Vector3 head, float bodyYawDegrees, ArmSide side, float down, float lateral)
        {
            Quaternion body = Quaternion.Euler(0f, bodyYawDegrees, 0f);
            Vector3 right = body * Vector3.right;
            return head + Vector3.down * down + right * (side == ArmSide.Right ? lateral : -lateral);
        }

        /// <summary>
        /// Codo por cinemática inversa de dos segmentos. El codo se empuja hacia <paramref name="pole"/>
        /// (abajo y afuera). Si la muñeca queda fuera de alcance, el brazo se estira hacia ella.
        /// </summary>
        public static Vector3 SolveElbow(Vector3 shoulder, Vector3 wrist, float upperLength, float forearmLength, Vector3 pole)
        {
            Vector3 toWrist = wrist - shoulder;
            float reach = toWrist.magnitude;
            if (reach < 1e-4f) return shoulder + Vector3.down * upperLength;

            Vector3 dir = toWrist / reach;
            float maxReach = upperLength + forearmLength - 1e-4f;
            float minReach = Mathf.Abs(upperLength - forearmLength) + 1e-4f;
            float d = Mathf.Clamp(reach, minReach, maxReach);

            // Ley de cosenos: distancia del hombro al pie de la perpendicular del codo, y su altura.
            float a = (upperLength * upperLength - forearmLength * forearmLength + d * d) / (2f * d);
            float h = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - a * a));

            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.down, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            bend.Normalize();

            return shoulder + dir * a + bend * h;
        }

        /// <summary>Dirección hacia la que dobla el codo: abajo y hacia afuera del cuerpo.</summary>
        public static Vector3 ElbowPole(float bodyYawDegrees, ArmSide side)
        {
            Vector3 right = Quaternion.Euler(0f, bodyYawDegrees, 0f) * Vector3.right;
            return (Vector3.down + right * (side == ArmSide.Right ? 0.5f : -0.5f)).normalized;
        }
    }
}
