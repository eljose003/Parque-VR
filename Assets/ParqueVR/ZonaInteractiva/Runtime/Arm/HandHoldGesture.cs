using System;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>
    /// Gesto que se mantiene unos segundos con una mano: puño (pedir la zona segura) o pulgar
    /// arriba (dar por hecha la calibración). Una figura sobre la mano crece mientras se mantiene,
    /// como aviso; cada gesto tiene su figura y su color para distinguirlos. Sin vibración.
    /// Quien lo usa lo activa solo cuando corresponde.
    /// </summary>
    public class HandHoldGesture : MonoBehaviour
    {
        public OVRHand hand;
        public OVRSkeleton skeleton;
        public ArmSide side;
        public HandShape shape = HandShape.Fist;
        public float holdSeconds = 3f;
        [Tooltip("La mano debe estar al menos así de adelante de los ojos (m), a la vista de las cámaras.")]
        public float minForward = 0.15f;
        public float maxDistance = 0.7f;
        [Tooltip("Material de la figura de aviso (su color distingue el gesto).")]
        public Material ringMaterial;
        [Tooltip("Cuadrado en vez de círculo.")]
        public bool square;

        public float Progress { get; private set; }
        public event Action<HandHoldGesture> Requested;

        Transform ring;

        void Start()
        {
            var go = GameObject.CreatePrimitive(square ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            go.name = $"{name}_Ring";
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = ringMaterial;
            ring = go.transform;
            ring.SetParent(transform, false);
            go.SetActive(false);
        }

        // Al desactivarse se corta el conteo y se oculta el círculo.
        void OnDisable()
        {
            Progress = 0f;
            if (ring != null) ring.gameObject.SetActive(false);
        }

        void Update()
        {
            var cam = Camera.main;
            HandPoints p = default;
            bool pose = cam != null && hand != null && hand.IsTracked && hand.IsDataHighConfidence &&
                        HandShapes.TryRead(skeleton, out p) && HandShapes.Classify(p, Vector3.up) == shape &&
                        HandShapes.InFront(cam.transform.position, cam.transform.forward, p.wrist, minForward, maxDistance);

            Progress = pose ? Progress + Time.unscaledDeltaTime / holdSeconds : 0f;
            if (ring != null)
            {
                ring.gameObject.SetActive(pose);
                if (pose)
                {
                    // Figura plana que crece hasta 6 cm junto a la mano, mirando a la cara.
                    Vector3 at = (p.wrist + p.Fingers) * 0.5f;
                    Vector3 toFace = cam.transform.position - at;
                    ring.position = at + toFace.normalized * 0.06f;
                    ring.rotation = Quaternion.FromToRotation(Vector3.up, toFace);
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
