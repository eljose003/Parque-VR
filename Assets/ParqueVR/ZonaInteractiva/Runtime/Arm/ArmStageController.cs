using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>
    /// Etapas del brazo (#9). Según la etapa de la sesión, el brazo virtual del lado afectado sale de:
    /// - Etapa 1, espejo: la mano sana reflejada respecto del plano medio del cuerpo.
    /// - Etapa 2, directo: la mano afectada real.
    /// - Etapa 3, atenuado: la mano afectada, recorriendo una fracción de su movimiento desde el reposo.
    ///
    /// En espejo y atenuado se oculta la mano real afectada y se dibuja una copia de la mano fuente
    /// con la transformación de la etapa. Al cambiar de etapa, el brazo se desliza 1 s hacia la nueva
    /// pose para que no salte. El SDK de Meta sigue dibujando la mano sana.
    /// </summary>
    public class ArmStageController : MonoBehaviour
    {
        public VirtualArm arm;
        public SessionOrchestrator orchestrator;
        [Tooltip("Fracción del movimiento real en la etapa 3 (1 = igual al real).")]
        [Range(0.3f, 1f)] public float attenuationFactor = 0.7f;
        public float blendSeconds = 1f;

        public ArmStageMode Mode { get; private set; } = ArmStageMode.Direct;
        public float Blend { get; private set; } = 1f;
        /// <summary>En espejo, la mano sana es la que mueve al brazo afectado: su agarre se apaga.</summary>
        public bool HealthyGrabEnabled => Mode != ArmStageMode.Mirror;

        Matrix4x4 current = Matrix4x4.identity;
        Matrix4x4 previous = Matrix4x4.identity;
        Pose rest;
        bool restSet;
        Mesh baked;
        SkinnedMeshRenderer affectedRenderer, healthyRenderer;

        void Start()
        {
            if (orchestrator != null)
            {
                if (orchestrator.config != null)
                {
                    attenuationFactor = orchestrator.config.attenuationFactor;
                    blendSeconds = orchestrator.config.stageBlendSeconds;
                }
                orchestrator.Machine.StepChanged += OnStep;
                OnStep(orchestrator.Machine.Step);
            }
        }

        void OnDestroy()
        {
            if (orchestrator != null && orchestrator.Machine != null) orchestrator.Machine.StepChanged -= OnStep;
            if (baked != null) Destroy(baked);
        }

        void OnStep(SessionStep step)
        {
            // Entrada, cierre y preparación usan el brazo directo; cada etapa mantiene su modo en ambas fases.
            var mode = step.stage > 0 ? ArmStageMath.ModeForStage(step.stage) : ArmStageMode.Direct;
            SetMode(mode);
        }

        public void SetMode(ArmStageMode mode)
        {
            if (mode == Mode) return;
            previous = current;
            Mode = mode;
            Blend = 0f;
            restSet = false;
        }

        public OVRHand SourceHand => Mode == ArmStageMode.Mirror ? HealthyHand : arm.AffectedHand;
        OVRHand HealthyHand => arm.profile.side == ArmSide.Left ? arm.rightHand : arm.leftHand;

        /// <summary>
        /// Calcula la transformación de la etapa (de la pose real de la mano fuente a la virtual).
        /// La llama <see cref="VirtualArm"/> cada vez que el rig actualiza las poses.
        /// </summary>
        public bool Evaluate(float dt, out Matrix4x4 toVirtual)
        {
            toVirtual = current;
            var source = SourceHand;
            if (source == null || !source.IsTracked) return false;

            Matrix4x4 target = Matrix4x4.identity;
            var cam = Camera.main;
            switch (Mode)
            {
                case ArmStageMode.Mirror:
                    Vector3 head = cam != null ? cam.transform.position : Vector3.up * 1.15f;
                    target = ArmStageMath.MirrorMatrix(head, arm.profile.bodyYaw);
                    break;
                case ArmStageMode.Attenuated:
                    var real = new Pose(source.transform.position, source.transform.rotation);
                    if (!restSet) { rest = real; restSet = true; } // reposo = pose al empezar la etapa
                    target = ArmStageMath.RigidDelta(real, ArmStageMath.Attenuate(rest, real, attenuationFactor));
                    break;
            }

            Blend = blendSeconds > 0f ? Mathf.Min(1f, Blend + dt / blendSeconds) : 1f;
            current = Blend >= 1f ? target : BlendMatrices(previous, target, Mathf.SmoothStep(0f, 1f, Blend));
            toVirtual = current;
            return true;
        }

        /// <summary>
        /// Mezcla dos transformaciones moviendo la mano virtual de un lugar a otro. Una reflexión no se
        /// interpola: el lado de la mano cambia a mitad de camino, mientras se desliza.
        /// </summary>
        static Matrix4x4 BlendMatrices(Matrix4x4 a, Matrix4x4 b, float t)
        {
            bool reflectA = a.determinant < 0f, reflectB = b.determinant < 0f;
            if (reflectA != reflectB) return t < 0.5f ? a : b;
            Vector3 pa = a.GetColumn(3), pb = b.GetColumn(3);
            var m = t < 0.5f ? a : b;
            m.SetColumn(3, new Vector4(Mathf.Lerp(pa.x, pb.x, t), Mathf.Lerp(pa.y, pb.y, t), Mathf.Lerp(pa.z, pb.z, t), 1f));
            return m;
        }

        /// <summary>Oculta la mano real afectada y dibuja la mano virtual cuando la etapa lo pide.</summary>
        public void DrawVirtualHand(Matrix4x4 toVirtual, float visibility)
        {
            affectedRenderer = affectedRenderer != null ? affectedRenderer : arm.AffectedHand?.GetComponentInChildren<SkinnedMeshRenderer>(true);
            healthyRenderer = healthyRenderer != null ? healthyRenderer : HealthyHand?.GetComponentInChildren<SkinnedMeshRenderer>(true);

            bool virtualHand = Mode != ArmStageMode.Direct || Blend < 1f;
            if (affectedRenderer != null) affectedRenderer.forceRenderingOff = virtualHand;
            if (!virtualHand || visibility <= 0.001f) return;

            var source = Mode == ArmStageMode.Mirror ? healthyRenderer : affectedRenderer;
            if (source == null || source.sharedMaterial == null) return;
            if (baked == null) baked = new Mesh { name = "VirtualHand" };
            source.BakeMesh(baked, true);
            Matrix4x4 world = toVirtual * Matrix4x4.TRS(source.transform.position, source.transform.rotation, Vector3.one);
            Graphics.DrawMesh(baked, world, source.sharedMaterial, source.gameObject.layer);
        }

        /// <summary>Punto de pellizco que ve el paciente (para agarrar flores con la mano virtual).</summary>
        public Vector3 ToVirtual(Vector3 realPoint) => current.MultiplyPoint3x4(realPoint);
    }
}
