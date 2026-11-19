using ParqueVR.ZonaInteractiva.Arm;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>
    /// Agarre de flores con una mano: pellizco del índice con seguimiento de manos, o botón de
    /// agarre del control. Agarre propio en vez del Interaction SDK: menos piezas en la escena y
    /// sin vibración. Se puede reemplazar sin cambiar <see cref="FlowerCollection"/>.
    /// </summary>
    public class FlowerGrabber : MonoBehaviour
    {
        public FlowerCollection collection;
        public OVRHand hand;
        public OVRSkeleton handSkeleton;
        public Transform controllerAnchor;
        public OVRInput.Controller controller = OVRInput.Controller.RTouch;
        [Tooltip("Etapas del brazo (F5): la mano afectada agarra con la mano virtual que ve el paciente.")]
        public ArmStageController stages;
        public ArmSide side = ArmSide.Right;

        [Tooltip("Distancia máxima entre los dedos y la flor para agarrarla (m). Generosa, por si la mano duele.")]
        public float grabRadius = 0.08f;
        [Range(0.5f, 1f)] public float pinchPress = 0.8f;
        [Range(0f, 0.9f)] public float pinchRelease = 0.5f;

        public Flower Held { get; private set; }
        bool pressed;

        void Update()
        {
            if (collection == null) return;
            if (collection.Paused) return; // con la sesión en pausa todo queda donde está
            if (stages != null && IsHealthySide && !stages.HealthyGrabEnabled)
            {
                // En espejo la mano sana mueve al brazo afectado: agarra la mano virtual, no esta.
                if (Held != null) ReleaseHeld();
                pressed = false;
                return;
            }

            if (!TryReadInput(out Vector3 point, out bool down))
            {
                if (Held != null) ReleaseHeld(); // sin seguimiento: la flor vuelve sola
                pressed = false;
                return;
            }

            if (down && !pressed && Held == null) Held = collection.TryGrab(point, grabRadius);
            if (!down && pressed && Held != null) ReleaseHeld();
            pressed = down;

            if (Held != null)
            {
                if (Held.State != FlowerState.Held) Held = null; // la sesión la ocultó
                else Held.FollowGrab(point);
            }
        }

        void ReleaseHeld()
        {
            collection.Release(Held);
            Held = null;
        }

        bool IsHealthySide => stages != null && stages.arm != null && stages.arm.profile.side != side;
        bool IsAffectedSide => stages != null && stages.arm != null && stages.arm.profile.side == side;

        bool TryReadInput(out Vector3 point, out bool down)
        {
            // Lado afectado con etapas: lee la mano fuente (la sana en espejo) y lleva el punto a la mano virtual.
            OVRHand source = IsAffectedSide ? stages.SourceHand : hand;
            OVRSkeleton sourceSkeleton = source != null ? source.GetComponent<OVRSkeleton>() : handSkeleton;
            if (source != null && source.IsTracked)
            {
                point = PinchPoint(source, sourceSkeleton);
                if (IsAffectedSide) point = stages.ToVirtual(point);
                float strength = source.GetFingerPinchStrength(OVRHand.HandFinger.Index);
                down = pressed ? strength > pinchRelease : strength >= pinchPress && source.IsDataHighConfidence;
                return true;
            }
            if (controllerAnchor != null && OVRInput.IsControllerConnected(controller))
            {
                point = controllerAnchor.position;
                float grip = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, controller);
                down = pressed ? grip > 0.3f : grip > 0.6f;
                return true;
            }
            point = default;
            down = false;
            return false;
        }

        /// <summary>Punto medio entre las yemas del pulgar y el índice de esa mano.</summary>
        static Vector3 PinchPoint(OVRHand source, OVRSkeleton skeleton)
        {
            Transform indexTip = null, thumbTip = null;
            if (skeleton != null && skeleton.IsInitialized)
            {
                var type = skeleton.GetSkeletonType();
                foreach (var bone in skeleton.Bones)
                {
                    string id = Arm.HandShapes.BoneName(type, bone.Id);
                    if (id.EndsWith("IndexTip")) indexTip = bone.Transform;
                    else if (id.EndsWith("ThumbTip")) thumbTip = bone.Transform;
                }
            }
            if (indexTip != null && thumbTip != null) return (indexTip.position + thumbTip.position) * 0.5f;
            return source.transform.position;
        }
    }
}
