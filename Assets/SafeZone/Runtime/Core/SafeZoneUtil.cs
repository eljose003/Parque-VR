using UnityEngine;

namespace SafeZone
{
    /// <summary>Utilidades compartidas, compatibles con Unity 2021.3 a Unity 6.</summary>
    public static class SafeZoneUtil
    {
        public static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>();
#else
            return Object.FindObjectOfType<T>();
#endif
        }

        public static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        /// <summary>Curva seno de entrada/salida: arranca y termina sin brusquedad.</summary>
        public static float EaseInOutSine(float t)
        {
            t = Mathf.Clamp01(t);
            return 0.5f - 0.5f * Mathf.Cos(Mathf.PI * t);
        }

        public static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Asigna color en URP (_BaseColor) y Built-in (_Color) a la vez.</summary>
        public static void SetColor(MaterialPropertyBlock block, Color color)
        {
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
        }

        public static void SetEmission(MaterialPropertyBlock block, Color emission)
        {
            block.SetColor(EmissionId, emission);
        }
    }

    /// <summary>Paleta del proyecto: naturaleza calmada con acentos turquesa y lavanda.</summary>
    public static class SafeZonePalette
    {
        public static readonly Color Sage = new Color(0.62f, 0.71f, 0.58f);
        public static readonly Color Mint = new Color(0.66f, 0.86f, 0.74f);
        public static readonly Color SoftOlive = new Color(0.58f, 0.63f, 0.42f);
        public static readonly Color Grass = new Color(0.60f, 0.73f, 0.52f);
        public static readonly Color GrassDeep = new Color(0.49f, 0.63f, 0.45f);
        public static readonly Color Sand = new Color(0.87f, 0.80f, 0.66f);
        public static readonly Color PathDirt = new Color(0.80f, 0.72f, 0.58f);
        public static readonly Color Cream = new Color(0.96f, 0.93f, 0.85f);
        public static readonly Color PastelSky = new Color(0.74f, 0.87f, 0.94f);
        public static readonly Color SoftTurquoise = new Color(0.50f, 0.82f, 0.82f);
        public static readonly Color Lavender = new Color(0.74f, 0.69f, 0.88f);
        public static readonly Color Lilac = new Color(0.82f, 0.71f, 0.87f);
        public static readonly Color Trunk = new Color(0.56f, 0.47f, 0.39f);
        public static readonly Color Wood = new Color(0.80f, 0.66f, 0.50f);
        public static readonly Color MetalSage = new Color(0.38f, 0.47f, 0.44f);
        public static readonly Color TextDark = new Color(0.20f, 0.29f, 0.29f);
    }
}
