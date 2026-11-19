using System;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.SafeZoneBridge
{
    /// <summary>
    /// Gesto para pedir la zona segura (#31): la mano sana abierta frente a la cara durante 2 s.
    /// Un círculo crema sobre la mano se llena mientras se mantiene, como aviso. Sin vibración.
    /// </summary>
    public class SafeZoneGesture : MonoBehaviour
    {
        public OVRHand hand;
        public float holdSeconds = 2f;
        public float maxDistance = 0.35f;
        public float minForward = 0.12f;
        public Material ringMaterial;

        public float Progress { get; private set; }
        public event Action<SafeZoneGesture> Requested;

        Transform ring;

        /// <summary>La mano está frente a la cara, cerca y sin pellizcar.</summary>
        public static bool IsRequestPose(Vector3 head, Vector3 headForward, Vector3 hand, float pinch, float maxDistance, float minForward)
        {
            Vector3 d = hand - head;
            return d.magnitude <= maxDistance && Vector3.Dot(d, headForward.normalized) >= minForward && pinch < 0.3f;
        }

        void Start()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SafeZoneRing";
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = ringMaterial;
            ring = go.transform;
            ring.SetParent(transform, false);
            go.SetActive(false);
        }

        // Al desactivarse (fuera de las fases del parque) se corta el conteo y se oculta el círculo.
        void OnDisable()
        {
            Progress = 0f;
            if (ring != null) ring.gameObject.SetActive(false);
        }

        void Update()
        {
            var cam = Camera.main;
            bool pose = cam != null && hand != null && hand.IsTracked && hand.IsDataHighConfidence &&
                        IsRequestPose(cam.transform.position, cam.transform.forward, hand.transform.position,
                            hand.GetFingerPinchStrength(OVRHand.HandFinger.Index), maxDistance, minForward);

            Progress = pose ? Progress + Time.unscaledDeltaTime / holdSeconds : 0f;
            if (ring != null)
            {
                ring.gameObject.SetActive(pose);
                if (pose)
                {
                    // Disco que crece hasta 6 cm sobre la mano, mirando a la cara.
                    ring.position = hand.transform.position + (cam.transform.position - hand.transform.position).normalized * 0.05f;
                    ring.rotation = Quaternion.FromToRotation(Vector3.up, cam.transform.position - hand.transform.position);
                    float s = 0.06f * Mathf.Clamp01(Progress);
                    ring.localScale = new Vector3(s, 0.002f, s);
                }
            }
            if (Progress >= 1f)
            {
                Progress = 0f;
                Requested?.Invoke(this);
            }
        }
    }
}
