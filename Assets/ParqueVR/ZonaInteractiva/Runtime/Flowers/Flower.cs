using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    public enum FlowerState { Hidden, Appearing, Idle, Held, Returning, Collected, Disappearing }

    /// <summary>
    /// Flor de 5 pétalos del tamaño de una mano. Aparece y se va con un fundido de escala, vuelve
    /// sola a su lugar si se suelta fuera del canasto correcto y brilla suave al acertar.
    /// </summary>
    public class Flower : MonoBehaviour
    {
        public FlowerColor color;
        public FlowerState State { get; private set; } = FlowerState.Hidden;
        public Vector3 Home { get; private set; }
        public bool Paused { get; set; }

        const float AppearSeconds = 0.6f, ReturnSeconds = 1f, CollectSeconds = 0.8f;
        float t;
        Vector3 returnFrom;
        Vector3 collectTarget;
        Material petalMaterial;
        Color baseColor;

        public static Flower Create(FlowerColor color, Transform parent, Material petal, Material center, Material stem)
        {
            var go = new GameObject($"Flower_{color}");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Flower>();
            f.color = color;
            f.petalMaterial = new Material(petal);
            f.baseColor = FlowerRules.ColorOf(color);
            f.petalMaterial.SetColor("_BaseColor", f.baseColor);

            Part(go.transform, "Stem", FlowerMeshes.Stem, stem, Vector3.zero);
            Part(go.transform, "Petals", FlowerMeshes.Petals, f.petalMaterial, Vector3.up * 0.10f);
            Part(go.transform, "Center", FlowerMeshes.Center, center, Vector3.up * 0.10f);
            go.transform.localScale = Vector3.zero;
            go.SetActive(false);
            return f;
        }

        static void Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Punto que se agarra: el centro de la flor.</summary>
        public Vector3 GrabPoint => transform.TransformPoint(Vector3.up * 0.10f);

        public bool CanGrab => State == FlowerState.Idle || State == FlowerState.Returning;

        public void Appear(Vector3 home, float yaw)
        {
            Home = home;
            transform.SetPositionAndRotation(home, Quaternion.Euler(0f, yaw, 0f));
            gameObject.SetActive(true);
            Begin(FlowerState.Appearing);
        }

        public void Disappear()
        {
            if (State == FlowerState.Hidden) return;
            Begin(FlowerState.Disappearing);
        }

        public void Grab() => Begin(FlowerState.Held);

        /// <summary>Se mueve con la mano mientras se sostiene.</summary>
        public void FollowGrab(Vector3 grabPoint) => transform.position = grabPoint - (GrabPoint - transform.position);

        public void ReturnHome()
        {
            returnFrom = transform.position;
            Begin(FlowerState.Returning);
        }

        public void Collect(Vector3 basketCenter)
        {
            returnFrom = transform.position;
            collectTarget = basketCenter;
            Begin(FlowerState.Collected);
        }

        void Begin(FlowerState s)
        {
            State = s;
            t = 0f;
        }

        void Update()
        {
            if (Paused || State == FlowerState.Hidden || State == FlowerState.Idle || State == FlowerState.Held) return;
            t += Time.unscaledDeltaTime;
            switch (State)
            {
                case FlowerState.Appearing:
                    transform.localScale = Vector3.one * Smooth(t / AppearSeconds);
                    if (t >= AppearSeconds) Begin(FlowerState.Idle);
                    break;
                case FlowerState.Disappearing:
                    transform.localScale = Vector3.one * (1f - Smooth(t / AppearSeconds));
                    if (t >= AppearSeconds) Hide();
                    break;
                case FlowerState.Returning:
                    transform.position = Vector3.Lerp(returnFrom, Home, Smooth(t / ReturnSeconds));
                    if (t >= ReturnSeconds) Begin(FlowerState.Idle);
                    break;
                case FlowerState.Collected:
                    float k = Smooth(t / CollectSeconds);
                    transform.position = Vector3.Lerp(returnFrom, collectTarget, k);
                    transform.localScale = Vector3.one * (1f - k);
                    // Brillo suave: los pétalos se aclaran al entrar al canasto.
                    petalMaterial.SetColor("_BaseColor", Color.Lerp(baseColor, Color.white, Mathf.Sin(k * Mathf.PI) * 0.6f));
                    if (t >= CollectSeconds) Hide();
                    break;
            }
        }

        void Hide()
        {
            petalMaterial.SetColor("_BaseColor", baseColor);
            transform.localScale = Vector3.zero;
            gameObject.SetActive(false);
            State = FlowerState.Hidden;
        }

        static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        void OnDestroy()
        {
            if (petalMaterial != null) Destroy(petalMaterial);
        }
    }
}
