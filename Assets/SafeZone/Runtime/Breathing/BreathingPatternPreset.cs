using UnityEngine;

namespace SafeZone.Breathing
{
    /// <summary>
    /// Patrón reutilizable (p. ej. "4-2-6 inicial", "3-1-5 suave para niños").
    /// Crear con: clic derecho en Project > Create > Zona Segura VR > Patrón de respiración.
    /// </summary>
    [CreateAssetMenu(menuName = "Zona Segura VR/Patrón de respiración", fileName = "PatronRespiracion")]
    public class BreathingPatternPreset : ScriptableObject
    {
        public string displayName = "4-2-6";
        public BreathingPattern pattern = new BreathingPattern();
        [Min(0)] public int recommendedCycles = 6;

        void OnValidate()
        {
            if (pattern != null) pattern.Validate();
        }
    }
}
