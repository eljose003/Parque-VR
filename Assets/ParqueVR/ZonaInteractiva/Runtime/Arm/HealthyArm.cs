using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>
    /// Antebrazo del lado sano, para que el paciente vea sus dos brazos en el parque. Sigue a la mano
    /// sana real tal cual (sin espejo ni atenuación). El codo sale del seguimiento de cuerpo si hay
    /// datos confiables, y si no se estima con las medidas del brazo calibrado, reflejadas.
    /// Se puede apagar (tecla B en el PC) si el terapeuta prefiere ver solo el brazo afectado.
    /// </summary>
    public class HealthyArm : MonoBehaviour
    {
        public VirtualArm arm;
        public bool show = true;
        public float hideAfterSeconds = 0.5f;
        public float fadeSeconds = 0.3f;

        public float Visibility { get; private set; }
        public OVRHand HealthyHand => arm == null ? null : arm.profile.side == ArmSide.Left ? arm.rightHand : arm.leftHand;
        public ArmSide Side => arm != null && arm.profile.side == ArmSide.Left ? ArmSide.Right : ArmSide.Left;

        Transform forearm;
        MeshRenderer forearmRenderer;
        Material runtimeMaterial;
        float untrackedFor;

        void Start()
        {
            forearm = new GameObject("HealthyForearm").transform;
            forearm.SetParent(transform, false);
            forearm.gameObject.AddComponent<MeshFilter>().sharedMesh =
                VirtualArm.TaperedCylinder(arm.profile.elbowRadius, arm.profile.wristRadius, 10);
            forearmRenderer = forearm.gameObject.AddComponent<MeshRenderer>();
            forearmRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (arm.skinMaterial != null)
            {
                runtimeMaterial = new Material(arm.skinMaterial);
                forearmRenderer.sharedMaterial = runtimeMaterial;
            }
            Apply(0f);
        }

        void LateUpdate()
        {
            if (arm == null || forearm == null) return;
            float dt = Time.unscaledDeltaTime;
            var hand = HealthyHand;
            bool tracked = show && arm.profile.calibrated && hand != null && hand.IsTracked;
            if (tracked)
            {
                untrackedFor = 0f;
                Vector3 wrist = hand.transform.position;
                Vector3 elbow = TryBodyElbow(out var body) ? body : EstimatedElbow(wrist);
                Vector3 axis = wrist - elbow;
                if (axis.sqrMagnitude > 1e-8f)
                {
                    forearm.position = elbow;
                    forearm.rotation = Quaternion.LookRotation(axis.normalized, Vector3.up);
                    forearm.localScale = new Vector3(1f, 1f, axis.magnitude);
                }
            }
            else untrackedFor += dt;

            float target = show && arm.profile.calibrated && (tracked || untrackedFor < hideAfterSeconds) ? 1f : 0f;
            Apply(Mathf.MoveTowards(Visibility, target, fadeSeconds > 0f ? dt / fadeSeconds : 1f));
        }

        void Apply(float v)
        {
            Visibility = v;
            if (forearmRenderer != null) forearmRenderer.enabled = v > 0.001f;
            if (runtimeMaterial == null) return;
            Color c = runtimeMaterial.GetColor("_BaseColor");
            c.a = v;
            runtimeMaterial.SetColor("_BaseColor", c);
        }

        Vector3 EstimatedElbow(Vector3 wrist)
        {
            var p = arm.profile;
            Camera cam = arm.rig != null && arm.rig.centerEyeAnchor != null ? arm.rig.centerEyeAnchor.GetComponent<Camera>() : Camera.main;
            Vector3 head = cam != null ? cam.transform.position : Vector3.up * 1.15f;
            Vector3 shoulder = ArmMath.EstimateShoulder(head, p.bodyYaw, Side, p.shoulderDown, p.shoulderLateral);
            return ArmMath.SolveElbow(shoulder, wrist, p.upperArmLength, p.forearmLength, ArmMath.ElbowPole(p.bodyYaw, Side));
        }

        bool TryBodyElbow(out Vector3 elbow)
        {
            elbow = default;
            var body = arm.bodySkeleton;
            if (body == null || !body.IsInitialized || !body.IsDataValid || !body.IsDataHighConfidence) return false;
            var wanted = Side == ArmSide.Left ? OVRSkeleton.BoneId.Body_LeftArmLower : OVRSkeleton.BoneId.Body_RightArmLower;
            foreach (var bone in body.Bones)
            {
                if (bone.Id != wanted || bone.Transform == null) continue;
                elbow = bone.Transform.position;
                return true;
            }
            return false;
        }

        void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
