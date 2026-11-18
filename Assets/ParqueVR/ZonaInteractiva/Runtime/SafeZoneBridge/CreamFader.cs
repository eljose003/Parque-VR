using System.Collections;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.SafeZoneBridge
{
    /// <summary>
    /// Fundido al mismo crema que usa la zona segura (#F5F0E0), con una esfera pequeña alrededor
    /// de la cámara, visible en los dos ojos. Así el paso al fundido de la zona segura no se nota.
    /// El antebrazo virtual se dibuja después, por encima (cola de render mayor).
    /// </summary>
    public class CreamFader : MonoBehaviour
    {
        public static readonly Color Cream = new Color(0.96f, 0.94f, 0.88f, 1f);
        public Material material;
        public float Alpha { get; private set; }

        Renderer sphere;
        Material instance;

        public void Attach(Camera cam)
        {
            if (sphere != null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "CreamFade";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(cam.transform, false);
            go.transform.localScale = Vector3.one * 0.5f;
            sphere = go.GetComponent<Renderer>();
            sphere.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            instance = new Material(material) { renderQueue = 4000 };
            instance.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            sphere.sharedMaterial = instance;
            SetAlpha(0f);
        }

        public void SetAlpha(float a)
        {
            Alpha = Mathf.Clamp01(a);
            if (sphere == null) return;
            var c = Cream;
            c.a = Alpha;
            instance.color = c;
            sphere.enabled = Alpha > 0.001f;
        }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = Alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetAlpha(target);
        }

        void OnDestroy()
        {
            if (instance != null) Destroy(instance);
        }
    }
}
