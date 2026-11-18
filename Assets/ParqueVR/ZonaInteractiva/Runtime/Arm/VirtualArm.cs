using System.Collections.Generic;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    public enum ElbowSource { Auto, BodyTracking, Estimated }

    /// <summary>
    /// Antebrazo virtual del lado afectado, unido a la mano que dibuja el SDK de Meta.
    ///
    /// El codo sale del seguimiento de cuerpo (Movement SDK) cuando hay datos confiables, y si
    /// no, se estima con dos segmentos desde el hombro calibrado. Se actualiza justo después de
    /// que el rig lee las poses, para reducir el desfase. Si se pierde la mano, el brazo queda
    /// en su última pose y se desvanece; al volver, reaparece con un fundido.
    /// </summary>
    public class VirtualArm : MonoBehaviour
    {
        public OVRCameraRig rig;
        public OVRHand leftHand;
        public OVRHand rightHand;
        [Tooltip("Esqueleto de cuerpo (OVRBody + OVRSkeleton tipo Body). Opcional.")]
        public OVRSkeleton bodySkeleton;
        public ElbowSource elbowSource = ElbowSource.Auto;
        [Tooltip("Etapas del brazo (F5). Sin él, el brazo copia siempre a la mano afectada.")]
        public ArmStageController stages;

        public ArmProfile profile = new ArmProfile();
        public Material skinMaterial;

        [Header("Pérdida de seguimiento")]
        public float hideAfterSeconds = 0.5f;
        public float fadeSeconds = 0.3f;

        [Tooltip("Puntos donde se posan hojas, semillas y la mariposa (F7).")]
        public List<Transform> supportPoints = new List<Transform>();

        public bool UsingBodyTracking { get; private set; }
        public Vector3 Elbow { get; private set; }
        public Vector3 Wrist { get; private set; }
        public float Visibility { get; private set; }
        /// <summary>Velocidad de la muñeca virtual (m/s): si es alta, lo posado sobre el brazo se suelta.</summary>
        public float WristSpeed { get; private set; }

        Transform forearm;
        MeshRenderer forearmRenderer;
        Material runtimeMaterial;
        float untrackedFor;
        const int SupportPointCount = 8;

        public OVRHand AffectedHand => profile.side == ArmSide.Left ? leftHand : rightHand;

        void Awake() => BuildForearm();

        void OnEnable()
        {
            if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
            if (rig != null) rig.UpdatedAnchors += OnAnchorsUpdated;
        }

        void OnDisable()
        {
            if (rig != null) rig.UpdatedAnchors -= OnAnchorsUpdated;
        }

        void OnAnchorsUpdated(OVRCameraRig _) => UpdateArm(Time.unscaledDeltaTime);

        // Sin visor el rig no publica anclas; igual se actualiza para que el brazo se oculte.
        void LateUpdate()
        {
            if (rig == null || !OVRManager.OVRManagerinitialized) UpdateArm(Time.unscaledDeltaTime);
        }

        public void UpdateArm(float dt)
        {
            var hand = stages != null ? stages.SourceHand : AffectedHand;
            Matrix4x4 toVirtual = Matrix4x4.identity;
            bool tracked = profile.calibrated && hand != null && hand.IsTracked
                           && (stages == null || stages.Evaluate(dt, out toVirtual));
            bool direct = stages == null || (stages.Mode == ArmStageMode.Direct && stages.Blend >= 1f);

            if (tracked)
            {
                untrackedFor = 0f;
                Vector3 wrist = toVirtual.MultiplyPoint3x4(hand.transform.position);
                WristSpeed = dt > 0f && Wrist != Vector3.zero ? Vector3.Distance(wrist, Wrist) / dt : 0f;
                Wrist = wrist;
                // El seguimiento de cuerpo describe el brazo real: solo sirve cuando el virtual lo copia.
                Elbow = direct ? ComputeElbow(Wrist) : EstimatedElbow(Wrist);
                PlaceForearm(Elbow, Wrist);
            }
            else
            {
                untrackedFor += dt;
            }

            float target = tracked || untrackedFor < hideAfterSeconds ? 1f : 0f;
            if (!profile.calibrated) target = 0f;
            Visibility = Mathf.MoveTowards(Visibility, target, fadeSeconds > 0f ? dt / fadeSeconds : 1f);
            ApplyVisibility();
            if (stages != null && profile.calibrated) stages.DrawVirtualHand(toVirtual, Visibility);
        }

        Vector3 ComputeElbow(Vector3 wrist)
        {
            UsingBodyTracking = false;
            if (elbowSource != ElbowSource.Estimated && TryBodyElbow(out Vector3 tracked))
            {
                UsingBodyTracking = true;
                return tracked;
            }

            return EstimatedElbow(wrist);
        }

        Vector3 EstimatedElbow(Vector3 wrist)
        {
            UsingBodyTracking = false;
            Camera cam = rig != null && rig.centerEyeAnchor != null ? rig.centerEyeAnchor.GetComponent<Camera>() : Camera.main;
            Vector3 head = cam != null ? cam.transform.position : Vector3.up * 1.15f;
            Vector3 shoulder = ArmMath.EstimateShoulder(head, profile.bodyYaw, profile.side, profile.shoulderDown, profile.shoulderLateral);
            return ArmMath.SolveElbow(shoulder, wrist, profile.upperArmLength, profile.forearmLength,
                ArmMath.ElbowPole(profile.bodyYaw, profile.side));
        }

        bool TryBodyElbow(out Vector3 elbow)
        {
            elbow = default;
            if (bodySkeleton == null || !bodySkeleton.IsInitialized || !bodySkeleton.IsDataValid || !bodySkeleton.IsDataHighConfidence)
                return false;
            var wanted = profile.side == ArmSide.Left ? OVRSkeleton.BoneId.Body_LeftArmLower : OVRSkeleton.BoneId.Body_RightArmLower;
            foreach (var bone in bodySkeleton.Bones)
            {
                if (bone.Id != wanted || bone.Transform == null) continue;
                elbow = bone.Transform.position;
                return true;
            }
            return false;
        }

        void PlaceForearm(Vector3 elbow, Vector3 wrist)
        {
            Vector3 axis = wrist - elbow;
            float length = axis.magnitude;
            if (length < 1e-4f) return;
            forearm.position = elbow;
            forearm.rotation = Quaternion.LookRotation(axis / length, Vector3.up);
            forearm.localScale = new Vector3(1f, 1f, length);
        }

        void ApplyVisibility()
        {
            if (forearmRenderer == null) return;
            forearmRenderer.enabled = Visibility > 0.001f;
            if (runtimeMaterial == null) return;
            Color c = runtimeMaterial.GetColor("_BaseColor");
            c.a = Visibility;
            runtimeMaterial.SetColor("_BaseColor", c);
        }

        void BuildForearm()
        {
            if (forearm != null) return;
            forearm = new GameObject("Forearm").transform;
            forearm.SetParent(transform, false);
            forearm.gameObject.AddComponent<MeshFilter>().sharedMesh =
                TaperedCylinder(profile.elbowRadius, profile.wristRadius, 10);
            forearmRenderer = forearm.gameObject.AddComponent<MeshRenderer>();
            forearmRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (skinMaterial != null)
            {
                runtimeMaterial = new Material(skinMaterial);
                forearmRenderer.sharedMaterial = runtimeMaterial;
            }

            // Puntos de apoyo sobre el dorso del antebrazo, del codo a la muñeca (z = 0 a 1).
            if (supportPoints.Count == 0)
            {
                for (int i = 0; i < SupportPointCount; i++)
                {
                    float t = (i + 0.5f) / SupportPointCount;
                    float r = Mathf.Lerp(profile.elbowRadius, profile.wristRadius, t);
                    var p = new GameObject($"SupportPoint_{i}").transform;
                    p.SetParent(forearm, false);
                    p.localPosition = new Vector3(0f, r, t);
                    supportPoints.Add(p);
                }
            }
            Visibility = 0f;
            ApplyVisibility();
        }

        void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        /// <summary>Tronco de cono low-poly de largo 1 sobre +Z, de radio r0 (codo) a r1 (muñeca).</summary>
        public static Mesh TaperedCylinder(float r0, float r1, int sides)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f);
                int b = verts.Count; // caras planas: vértices propios por cara
                verts.Add(d0 * r0); verts.Add(d1 * r0); verts.Add(d0 * r1 + Vector3.forward); verts.Add(d1 * r1 + Vector3.forward);
                tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "Forearm" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
