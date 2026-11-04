using UnityEngine;

namespace SafeZone.Ambience
{
    /// <summary>
    /// Balanceo muy leve y regular (copas de árboles, como una brisa tranquila).
    /// Amplitud de menos de un grado y periodo largo: se percibe como vida, no como movimiento.
    /// </summary>
    public class GentleSway : MonoBehaviour
    {
        [Range(0f, 3f)] public float amplitudeDegrees = 0.7f;
        [Range(2f, 20f)] public float periodSeconds = 8f;

        Quaternion baseRotation;
        float phase;

        void Awake()
        {
            baseRotation = transform.localRotation;
            Vector3 p = transform.position;
            phase = Mathf.Repeat(p.x * 0.137f + p.z * 0.071f, 1f);
        }

        void Update()
        {
            float t = Time.time / periodSeconds + phase;
            float a = Mathf.Sin(t * Mathf.PI * 2f) * amplitudeDegrees;
            float b = Mathf.Sin((t * 0.73f + phase * 0.5f) * Mathf.PI * 2f) * amplitudeDegrees * 0.5f;
            transform.localRotation = baseRotation * Quaternion.Euler(b, 0f, a);
        }
    }
}
