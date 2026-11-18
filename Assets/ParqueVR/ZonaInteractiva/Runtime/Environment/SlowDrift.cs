using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Scenery
{
    /// <summary>Desplaza una nube muy lento en una dirección fija y la devuelve al otro lado del cielo.</summary>
    public class SlowDrift : MonoBehaviour
    {
        public float speed = 0.2f;
        public Vector3 direction = new Vector3(1f, 0f, 0.3f);
        public float wrapDistance = 150f;

        void Update()
        {
            Vector3 p = transform.position + direction.normalized * (speed * Time.deltaTime);
            Vector2 flat = new Vector2(p.x, p.z);
            if (flat.magnitude > wrapDistance) { flat = -flat.normalized * (wrapDistance - 1f); p.x = flat.x; p.z = flat.y; }
            transform.position = p;
        }
    }
}
