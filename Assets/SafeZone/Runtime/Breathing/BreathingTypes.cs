using System;
using UnityEngine;

namespace SafeZone.Breathing
{
    public enum BreathPhase { Inhale, HoldIn, Exhale, HoldOut }

    public enum ExerciseState { Idle, Preparing, Running, Paused, Completed }

    /// <summary>
    /// VisualElement = Ejercicio 1 (esfera flotante).
    /// Environment   = Ejercicio 2 (las flores del parque acompañan la respiración).
    /// Both          = ambos a la vez.
    /// </summary>
    public enum BreathingMode { VisualElement, Environment, Both }

    [Serializable]
    public class BreathingPattern
    {
        [Tooltip("Segundos para inhalar (la esfera se expande / las flores se abren).")]
        [Min(0.5f)] public float inhaleSeconds = 4f;

        [Tooltip("Segundos de pausa con los pulmones llenos.")]
        [Min(0f)] public float holdInSeconds = 2f;

        [Tooltip("Segundos para exhalar (la esfera se contrae / las flores se cierran).")]
        [Min(0.5f)] public float exhaleSeconds = 6f;

        [Tooltip("Pausa opcional tras exhalar. 0 = sin pausa (patrón 4-2-6).")]
        [Min(0f)] public float holdOutSeconds = 0f;

        public float CycleSeconds
        {
            get { return inhaleSeconds + holdInSeconds + exhaleSeconds + holdOutSeconds; }
        }

        public float Duration(BreathPhase phase)
        {
            switch (phase)
            {
                case BreathPhase.Inhale: return inhaleSeconds;
                case BreathPhase.HoldIn: return holdInSeconds;
                case BreathPhase.Exhale: return exhaleSeconds;
                default: return holdOutSeconds;
            }
        }

        /// <summary>Segundos transcurridos en el ciclo cuando empieza la fase indicada.</summary>
        public float PhaseStart(BreathPhase phase)
        {
            float t = 0f;
            for (int i = 0; i < (int)phase; i++) t += Duration((BreathPhase)i);
            return t;
        }

        public void Validate()
        {
            inhaleSeconds = Mathf.Max(0.5f, inhaleSeconds);
            exhaleSeconds = Mathf.Max(0.5f, exhaleSeconds);
            holdInSeconds = Mathf.Max(0f, holdInSeconds);
            holdOutSeconds = Mathf.Max(0f, holdOutSeconds);
        }

        public BreathingPattern Clone()
        {
            return (BreathingPattern)MemberwiseClone();
        }

        public bool SameAs(BreathingPattern other)
        {
            return other != null
                && Mathf.Approximately(inhaleSeconds, other.inhaleSeconds)
                && Mathf.Approximately(holdInSeconds, other.holdInSeconds)
                && Mathf.Approximately(exhaleSeconds, other.exhaleSeconds)
                && Mathf.Approximately(holdOutSeconds, other.holdOutSeconds);
        }
    }
}
