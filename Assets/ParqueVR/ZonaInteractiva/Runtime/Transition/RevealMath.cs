using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Transition
{
    /// <summary>
    /// Apertura del parque (#7), sin dependencias de escena para probarla sin visor.
    /// Progreso 0 = sala real (passthrough), 1 = parque completo.
    /// </summary>
    public static class RevealMath
    {
        /// <summary>Parte del progreso en que el círculo del parque llega a su radio máximo.</summary>
        public const float GrowthEnd = 0.78f;
        /// <summary>Parte del progreso desde la que aparece el cielo.</summary>
        public const float SkyStart = 0.67f;
        public const float MinRadius = 0.6f;

        /// <summary>
        /// Progreso según el paso de la sesión: la sala en la preparación, la apertura durante la
        /// entrada, el parque durante las etapas y el camino inverso en el cierre.
        /// </summary>
        public static float Progress(SessionStep step, float elapsed, float duration)
        {
            float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            switch (step.kind)
            {
                case StepKind.Preparation: return 0f;
                case StepKind.Entry: return t;
                case StepKind.Closing: return 1f - t;
                case StepKind.Finished: return 0f;
                default: return 1f;
            }
        }

        /// <summary>Radio del círculo visible del parque: crece suave de cerca hacia lejos.</summary>
        public static float Radius(float progress, float maxRadius)
        {
            float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / GrowthEnd));
            return Mathf.Lerp(MinRadius, maxRadius, g);
        }

        /// <summary>Opacidad del cielo: aparece al final, cuando el parque ya rodea al paciente.</summary>
        public static float SkyAlpha(float progress) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((progress - SkyStart) / (1f - SkyStart)));
    }
}
