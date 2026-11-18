using System;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Tiempos y niveles de la sesión del Modo 1 (diseno-sesion.md). Son propuestas sin
    /// respaldo clínico todavía: viven en un asset para ajustarlas sin tocar código.
    /// </summary>
    [CreateAssetMenu(menuName = "Parque VR/Configuración de sesión", fileName = "SessionConfig")]
    public class SessionConfig : ScriptableObject
    {
        [Header("Duraciones (segundos)")]
        [Tooltip("0 = la preparación termina cuando se completa la calibración (decisión abierta 1 del diseño).")]
        [Min(0f)] public float preparationSeconds = 0f;
        [Min(1f)] public float entrySeconds = 45f;
        [Min(1f)] public float activePhaseSeconds = 75f;
        [Min(1f)] public float calmPhaseSeconds = 75f;
        [Min(1f)] public float closingSeconds = 45f;

        [Header("Escalera de estímulos")]
        [Tooltip("Nivel con que parte la fase tranquila de cada etapa; sube uno a la mitad.")]
        public StageLevels[] calmPhaseLevels =
        {
            new StageLevels { min = 1, max = 2 },
            new StageLevels { min = 2, max = 3 },
            new StageLevels { min = 3, max = 4 },
        };
        [Range(0.1f, 0.9f)] public float levelUpAtFraction = 0.5f;
        [Tooltip("Decisión abierta 3: descartar el nivel 4 en la etapa 3 si el paciente volvió de la zona segura en esa etapa.")]
        public bool skipLevel4AfterSafeZoneInStage3;

        [Header("Etapas del brazo")]
        [Tooltip("Etapa 3: fracción del movimiento real que recorre el brazo virtual.")]
        [Range(0.3f, 1f)] public float attenuationFactor = 0.7f;
        [Tooltip("Segundos en que el brazo se desliza a la pose de la nueva etapa.")]
        [Min(0f)] public float stageBlendSeconds = 1f;

        [Header("Vuelta de la zona segura")]
        [Tooltip("Segundos de calma, sin estímulos y con el reloj detenido, al volver. Propuesta por validar.")]
        [Min(0f)] public float calmAfterSafeZoneSeconds = 5f;

        public const int StageCount = 3;

        public StageLevels LevelsForStage(int stage) =>
            calmPhaseLevels[Mathf.Clamp(stage - 1, 0, calmPhaseLevels.Length - 1)];

        /// <summary>Duración de una fase, sin contar la preparación manual (0).</summary>
        public float Duration(SessionStep step)
        {
            switch (step.kind)
            {
                case StepKind.Preparation: return preparationSeconds;
                case StepKind.Entry: return entrySeconds;
                case StepKind.ActivePhase: return activePhaseSeconds;
                case StepKind.CalmPhase: return calmPhaseSeconds;
                case StepKind.Closing: return closingSeconds;
                default: return 0f;
            }
        }

        public static SessionConfig CreateDefault() => CreateInstance<SessionConfig>();
    }

    [Serializable]
    public struct StageLevels
    {
        [Range(0, 4)] public int min;
        [Range(0, 4)] public int max;
    }
}
