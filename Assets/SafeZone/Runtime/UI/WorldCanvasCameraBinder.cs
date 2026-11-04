using UnityEngine;

namespace SafeZone.UI
{
    /// <summary>Asigna la cámara activa al Canvas en espacio mundo (necesario para clics de ratón en el editor).</summary>
    [RequireComponent(typeof(Canvas))]
    public class WorldCanvasCameraBinder : MonoBehaviour
    {
        Canvas canvas;

        void Awake() { canvas = GetComponent<Canvas>(); }

        void Update()
        {
            if (canvas.worldCamera != null && canvas.worldCamera.isActiveAndEnabled) return;
            Camera cam = Camera.main;
            if (cam != null) canvas.worldCamera = cam;
        }
    }
}
