using System.Collections;
using UnityEngine;

namespace SafeZone.Rig
{
    /// <summary>
    /// Fundido suave a un color crema alrededor de la cabeza. Se usa al entrar a la escena
    /// y al recentrar la vista, para que ningún cambio de posición se perciba como un salto.
    /// Funciona en VR (es una pequeña esfera alrededor de la cámara, visible en ambos ojos).
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public Color color = new Color(0.96f, 0.94f, 0.88f, 1f);
        public Material fadeMaterial;

        MeshRenderer sphereRenderer;
        Material runtimeMaterial;
        float alpha;
        Coroutine running;

        public float Alpha { get { return alpha; } }

        void Awake() { EnsureSphere(); }

        void EnsureSphere()
        {
            if (sphereRenderer != null) return;

            var go = new GameObject("FadeSphere");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 0.6f;
            go.AddComponent<MeshFilter>().sharedMesh =
                Procedural.LowPolyMeshFactory.Icosphere("FadeSphere", 2, 0.5f, 0f, 0, Vector3.one);
            sphereRenderer = go.AddComponent<MeshRenderer>();
            sphereRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sphereRenderer.receiveShadows = false;

            Material source = fadeMaterial;
            if (source == null)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s == null) s = Shader.Find("UI/Default");
                source = new Material(s);
            }
            runtimeMaterial = new Material(source) { renderQueue = 4000 };
            sphereRenderer.sharedMaterial = runtimeMaterial;
            SetAlpha(0f);
        }

        public void SetAlpha(float a)
        {
            EnsureSphere();
            alpha = Mathf.Clamp01(a);
            Color c = color;
            c.a = alpha;
            runtimeMaterial.color = c;
            sphereRenderer.enabled = alpha > 0.001f;
        }

        public Coroutine FadeTo(float target, float seconds)
        {
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(FadeRoutine(target, seconds));
            return running;
        }

        IEnumerator FadeRoutine(float target, float seconds)
        {
            float start = alpha;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, SafeZoneUtil.EaseInOutSine(t / seconds)));
                yield return null;
            }
            SetAlpha(target);
            running = null;
        }

        void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
