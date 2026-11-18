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

        [Tooltip("Distancia máxima entre los dedos y la flor para agarrarla (m). Generosa, por si la mano duele.")]
        public float grabRadius = 0.08f;
        [Range(0.5f, 1f)] public float pinchPress = 0.8f;
        [Range(0f, 0.9f)] public float pinchRelease = 0.5f;

        public Flower Held { get; private set; }
        bool pressed;
        Transform indexTip, thumbTip;

        void Update()
        {
            if (collection == null) return;
            if (collection.Paused) return; // con la sesión en pausa todo queda donde está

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

        bool TryReadInput(out Vector3 point, out bool down)
        {
            if (hand != null && hand.IsTracked)
            {
                point = PinchPoint();
                float strength = hand.GetFingerPinchStrength(OVRHand.HandFinger.Index);
                down = pressed ? strength > pinchRelease : strength >= pinchPress && hand.IsDataHighConfidence;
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

        /// <summary>Punto medio entre las yemas del pulgar y el índice.</summary>
        Vector3 PinchPoint()
        {
            if ((indexTip == null || thumbTip == null) && handSkeleton != null && handSkeleton.IsInitialized)
            {
                foreach (var bone in handSkeleton.Bones)
                {
                    string id = bone.Id.ToString();
                    if (id.EndsWith("IndexTip")) indexTip = bone.Transform;
                    else if (id.EndsWith("ThumbTip")) thumbTip = bone.Transform;
                }
            }
            if (indexTip != null && thumbTip != null) return (indexTip.position + thumbTip.position) * 0.5f;
            return hand.transform.position;
        }
    }
}
