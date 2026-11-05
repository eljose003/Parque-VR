using SafeZone.Interaction;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ParqueVR.ZonaSegura
{
    /// <summary>
    /// Permite pulsar los botones de la zona segura con la mano o con un control de Meta,
    /// sin modificar la zona segura.
    ///
    /// Apunta con el rayo de la mano (o del control) y pulsa con un pellizco del índice
    /// (o con el gatillo). Usa los mismos botones que la selección por mirada de la zona segura,
    /// así que las dos formas conviven. No usa vibración.
    /// </summary>
    public class MetaDwellPointer : MonoBehaviour
    {
        [Header("Fuentes (se usa la mano si está siguiéndose, si no el control)")]
        public OVRHand hand;
        public Transform controllerAnchor;
        public OVRInput.Controller controller = OVRInput.Controller.RTouch;

        [Header("Rayo")]
        public float maxDistance = 6f;
        [Tooltip("Largo del rayo cuando no apunta a ningún botón.")]
        public float idleLength = 0.3f;
        public LineRenderer line;
        public Color idleColor = new Color(0.96f, 0.94f, 0.88f, 0.25f);
        public Color hoverColor = new Color(0.55f, 0.84f, 0.82f, 0.85f);

        [Header("Pellizco")]
        [Range(0.5f, 1f)] public float pinchPressStrength = 0.85f;
        [Range(0f, 0.9f)] public float pinchReleaseStrength = 0.5f;

        DwellTarget hovered;
        bool pinching;
        PointerEventData eventData;

        void OnDisable()
        {
            SetHovered(null);
            if (line != null) line.enabled = false;
        }

        void Update()
        {
            bool hasRay = TryGetRay(out Ray ray, out bool pressedThisFrame);

            DwellTarget best = null;
            float bestDistance = float.MaxValue;
            if (hasRay)
            {
                var targets = DwellTarget.Active;
                for (int i = 0; i < targets.Count; i++)
                {
                    var t = targets[i];
                    if (t != null && t.CanActivate && t.Raycast(ray, maxDistance, out float d) && d < bestDistance)
                    {
                        best = t;
                        bestDistance = d;
                    }
                }
            }

            SetHovered(best);
            UpdateLine(hasRay, ray, best != null ? bestDistance : idleLength, best != null);

            // Se activa después del recorrido: activar un botón puede cambiar la lista de botones.
            if (best != null && pressedThisFrame) best.Activate();
        }

        bool TryGetRay(out Ray ray, out bool pressedThisFrame)
        {
            pressedThisFrame = false;

            if (hand != null && hand.IsTracked && hand.IsPointerPoseValid)
            {
                Transform pose = hand.PointerPose;
                ray = new Ray(pose.position, pose.forward);

                float strength = hand.GetFingerPinchStrength(OVRHand.HandFinger.Index);
                if (!pinching && strength >= pinchPressStrength && hand.IsDataHighConfidence)
                {
                    pinching = true;
                    pressedThisFrame = true;
                }
                else if (pinching && strength <= pinchReleaseStrength)
                {
                    pinching = false;
                }
                return true;
            }

            pinching = false;

            if (controllerAnchor != null && OVRInput.IsControllerConnected(controller))
            {
                ray = new Ray(controllerAnchor.position, controllerAnchor.forward);
                pressedThisFrame = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, controller);
                return true;
            }

            ray = default;
            return false;
        }

        void SetHovered(DwellTarget target)
        {
            if (target == hovered) return;

            if (eventData == null) eventData = new PointerEventData(EventSystem.current);
            if (hovered != null && hovered.button != null)
                ExecuteEvents.Execute(hovered.button.gameObject, eventData, ExecuteEvents.pointerExitHandler);
            if (target != null && target.button != null)
                ExecuteEvents.Execute(target.button.gameObject, eventData, ExecuteEvents.pointerEnterHandler);

            hovered = target;
        }

        void UpdateLine(bool visible, Ray ray, float length, bool onTarget)
        {
            if (line == null) return;
            line.enabled = visible;
            if (!visible) return;

            line.positionCount = 2;
            line.SetPosition(0, ray.origin);
            line.SetPosition(1, ray.GetPoint(length));
            Color c = onTarget ? hoverColor : idleColor;
            line.startColor = c;
            line.endColor = new Color(c.r, c.g, c.b, c.a * 0.4f);
        }
    }
}
