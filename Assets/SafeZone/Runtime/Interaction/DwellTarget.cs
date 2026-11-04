using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SafeZone.Interaction
{
    /// <summary>
    /// Permite activar un botón manteniendo la mirada sobre él (sin mandos ni movimientos de manos).
    /// Útil para pacientes con vendajes o dolor al mover las manos.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DwellTarget : MonoBehaviour
    {
        public static readonly List<DwellTarget> Active = new List<DwellTarget>();

        public Button button;
        [Tooltip("Imagen de tipo Filled que muestra el progreso de la mirada.")]
        public Image fillImage;

        RectTransform rect;

        void Awake()
        {
            rect = (RectTransform)transform;
            if (button == null) button = GetComponent<Button>();
            SetProgress(0f);
        }

        void OnEnable() { Active.Add(this); }

        void OnDisable()
        {
            Active.Remove(this);
            SetProgress(0f);
        }

        public bool CanActivate
        {
            get { return button != null && button.IsInteractable() && button.gameObject.activeInHierarchy; }
        }

        public bool Raycast(Ray ray, float maxDistance, out float distance)
        {
            var plane = new Plane(rect.forward, rect.position);
            if (!plane.Raycast(ray, out distance) || distance > maxDistance) return false;
            Vector3 local = rect.InverseTransformPoint(ray.GetPoint(distance));
            return rect.rect.Contains(new Vector2(local.x, local.y));
        }

        public void SetProgress(float progress)
        {
            if (fillImage == null) return;
            fillImage.fillAmount = Mathf.Clamp01(progress);
            fillImage.enabled = progress > 0.001f;
        }

        public void Activate()
        {
            if (CanActivate) button.onClick.Invoke();
        }
    }
}
