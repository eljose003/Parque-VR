using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>Etapas del brazo (#9): qué mueve al brazo virtual.</summary>
    public enum ArmStageMode
    {
        /// <summary>Etapa 2: el brazo virtual copia al brazo afectado real.</summary>
        Direct,
        /// <summary>Etapa 1: el paciente mueve el brazo sano y ve moverse el afectado (reflejo).</summary>
        Mirror,
        /// <summary>Etapa 3: el brazo virtual recorre una fracción del movimiento real.</summary>
        Attenuated,
    }

    /// <summary>Cálculos de las etapas, sin estado, para probarlos sin visor.</summary>
    public static class ArmStageMath
    {
        public static ArmStageMode ModeForStage(int stage) =>
            stage == 1 ? ArmStageMode.Mirror : stage == 3 ? ArmStageMode.Attenuated : ArmStageMode.Direct;

        /// <summary>
        /// Reflexión respecto del plano medio del cuerpo: pasa por la cabeza en la calibración y su
        /// normal apunta a la derecha del cuerpo. Tiene determinante -1 (cambia mano izquierda por derecha).
        /// </summary>
        public static Matrix4x4 MirrorMatrix(Vector3 planePoint, float bodyYawDegrees)
        {
            Vector3 n = Quaternion.Euler(0f, bodyYawDegrees, 0f) * Vector3.right;
            var reflect = Matrix4x4.identity;
            reflect.m00 = 1f - 2f * n.x * n.x; reflect.m01 = -2f * n.x * n.y; reflect.m02 = -2f * n.x * n.z;
            reflect.m10 = -2f * n.y * n.x; reflect.m11 = 1f - 2f * n.y * n.y; reflect.m12 = -2f * n.y * n.z;
            reflect.m20 = -2f * n.z * n.x; reflect.m21 = -2f * n.z * n.y; reflect.m22 = 1f - 2f * n.z * n.z;
            return Matrix4x4.Translate(planePoint) * reflect * Matrix4x4.Translate(-planePoint);
        }

        /// <summary>
        /// Pose atenuada: desde la pose de reposo, recorre la fracción <paramref name="factor"/> del
        /// movimiento real, en posición y en rotación.
        /// </summary>
        public static Pose Attenuate(Pose rest, Pose real, float factor)
        {
            factor = Mathf.Clamp01(factor);
            return new Pose(Vector3.Lerp(rest.position, real.position, factor),
                Quaternion.Slerp(rest.rotation, real.rotation, factor));
        }

        /// <summary>Transformación rígida que lleva la pose real a la pose virtual.</summary>
        public static Matrix4x4 RigidDelta(Pose real, Pose virtualPose) =>
            Matrix4x4.TRS(virtualPose.position, virtualPose.rotation, Vector3.one) *
            Matrix4x4.TRS(real.position, real.rotation, Vector3.one).inverse;
    }
}
