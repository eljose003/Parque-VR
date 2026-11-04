using UnityEngine;

namespace SafeZone.Ambience
{
    /// <summary>Nubes que se desplazan muy lentamente y reaparecen al otro lado (fuera de la vista, entre la niebla).</summary>
    public class CloudDrift : MonoBehaviour
    {
        public Vector3 direction = Vector3.right;
        [Range(0f, 2f)] public float speed = 0.25f;
        public float wrapDistance = 140f;

        Vector3 origin;

        void Awake() { origin = transform.position; }

        void Update()
        {
            transform.position += direction.normalized * (speed * Time.deltaTime);
            Vector3 offset = transform.position - origin;
            float along = Vector3.Dot(offset, direction.normalized);
            if (along > wrapDistance) transform.position -= direction.normalized * (wrapDistance * 2f);
        }
    }
}
