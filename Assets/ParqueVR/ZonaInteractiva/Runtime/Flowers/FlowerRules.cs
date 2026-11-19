using System.Collections.Generic;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>Colores del diseño (diseno-sesion.md, «Colores de flores y canastos»).</summary>
    public enum FlowerColor { Amarillo, Azul, Lila }

    /// <summary>Reglas de la recolección, sin dependencias de escena para probarlas sin visor.</summary>
    public static class FlowerRules
    {
        public static readonly Color[] Colors =
        {
            new Color32(0xF2, 0xC9, 0x4C, 0xFF), // amarillo, símbolo círculo
            new Color32(0x5B, 0x8D, 0xEF, 0xFF), // azul, símbolo triángulo
            new Color32(0xB3, 0x9D, 0xDB, 0xFF), // lila, símbolo cuadrado
        };

        public static Color ColorOf(FlowerColor c) => Colors[(int)c];

        public static bool IsCorrect(FlowerColor flower, FlowerColor basket) => flower == basket;

        /// <summary>
        /// Puntos para flores nuevas en un arco frente al paciente, dentro del alcance, separados
        /// entre sí y de las flores que ya están.
        /// </summary>
        /// <param name="blocked">Centros de los canastos: ninguna flor queda a menos de <paramref name="blockedRadius"/>.</param>
        public static List<Vector3> SpawnPoints(Vector3 center, float yawDegrees, float minRadius, float maxRadius,
            float arcDegrees, float minSpacing, int count, IList<Vector3> occupied, System.Random rng,
            IList<Vector3> blocked = null, float blockedRadius = 0f)
        {
            var result = new List<Vector3>();
            Quaternion yaw = Quaternion.Euler(0f, yawDegrees, 0f);
            for (int attempt = 0; attempt < count * 40 && result.Count < count; attempt++)
            {
                float angle = ((float)rng.NextDouble() - 0.5f) * arcDegrees;
                float radius = Mathf.Lerp(minRadius, maxRadius, (float)rng.NextDouble());
                Vector3 p = center + yaw * (Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius);
                if (TooClose(p, result, minSpacing) || (occupied != null && TooClose(p, occupied, minSpacing))) continue;
                if (blocked != null && TooClose(p, blocked, blockedRadius)) continue; // no se cruza con un canasto
                result.Add(p);
            }
            return result;
        }

        static bool TooClose(Vector3 p, IList<Vector3> others, float spacing)
        {
            foreach (var o in others)
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(o.x, o.z)) < spacing) return true;
            return false;
        }
    }
}
