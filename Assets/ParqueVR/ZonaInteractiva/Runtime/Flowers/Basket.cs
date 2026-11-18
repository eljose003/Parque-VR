using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>
    /// Canasto de un color: una cinta de ese color y su símbolo (círculo, triángulo o cuadrado),
    /// para que el daltonismo no impida distinguirlos.
    /// </summary>
    public class Basket : MonoBehaviour
    {
        public FlowerColor color;
        [Tooltip("Radio horizontal de la zona donde se puede soltar la flor (m). Más amplio que el canasto, para no exigir precisión.")]
        public float dropRadius = 0.17f;
        public float dropHeight = 0.32f;

        public Vector3 CenterTop => transform.position + Vector3.up * 0.12f;

        public static Basket Create(FlowerColor color, Transform parent, Vector3 position, Material wicker, Material ribbon)
        {
            var go = new GameObject($"Basket_{color}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var b = go.AddComponent<Basket>();
            b.color = color;

            Part(go.transform, "Wicker", FlowerMeshes.Basket, wicker, Vector3.zero, Vector3.one);
            var band = new Material(ribbon);
            band.SetColor("_BaseColor", FlowerRules.ColorOf(color));
            Part(go.transform, "Ribbon", FlowerMeshes.Basket, band, Vector3.up * 0.105f, new Vector3(1.03f, 0.22f, 1.03f));
            // Símbolo sobre la cinta, del mismo color, orientado hacia el paciente en Start.
            Part(go.transform, "Symbol", FlowerMeshes.Symbol(color), band, Vector3.up * 0.2f, Vector3.one);
            return b;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Orienta el símbolo hacia el paciente, sobre el borde del canasto.</summary>
        public void FaceTowards(Vector3 patient)
        {
            Vector3 dir = Vector3.ProjectOnPlane(patient - transform.position, Vector3.up).normalized;
            var symbol = transform.Find("Symbol");
            if (symbol == null || dir.sqrMagnitude < 1e-4f) return;
            symbol.position = transform.position + dir * 0.135f + Vector3.up * 0.13f;
            symbol.rotation = Quaternion.FromToRotation(Vector3.up, dir); // la cara del símbolo mira al paciente
        }

        public bool Contains(Vector3 point)
        {
            Vector3 local = point - transform.position;
            return new Vector2(local.x, local.z).magnitude <= dropRadius && local.y >= -0.05f && local.y <= dropHeight;
        }
    }
}
