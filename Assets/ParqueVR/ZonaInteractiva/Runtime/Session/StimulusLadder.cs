namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Escalera de estímulos (diseno-sesion.md, «Reglas de la escalera»). Sin dependencias de
    /// Unity para probarla sin visor.
    ///
    /// - Cada fase tranquila parte en el nivel más bajo de su rango y sube uno a la mitad.
    /// - Al volver de la zona segura baja un nivel y no sube hasta la siguiente fase tranquila.
    /// - El nivel 0 queda como vuelta atrás.
    /// </summary>
    public class StimulusLadder
    {
        public const int MinLevel = 0;
        public const int MaxLevel = 4;

        public int Level { get; private set; }
        public bool RiseBlocked { get; private set; }

        int phaseMin, phaseMax;
        int stage;
        int lastReturnStage;
        bool skipLevel4AfterReturnInStage3;

        public void EnterCalmPhase(int stageNumber, StageLevels levels, bool skipLevel4AfterReturn)
        {
            stage = stageNumber;
            phaseMin = levels.min;
            phaseMax = levels.max;
            skipLevel4AfterReturnInStage3 = skipLevel4AfterReturn;
            RiseBlocked = false;
            Level = Clamp(phaseMin);
        }

        /// <summary>Llamar durante la fase tranquila con la fracción transcurrida (0 a 1).</summary>
        /// <returns>true si el nivel cambió.</returns>
        public bool UpdateCalmPhase(float fraction, float levelUpAtFraction)
        {
            if (RiseBlocked || fraction < levelUpAtFraction) return false;

            int target = Clamp(phaseMin + 1);
            if (target > phaseMax) target = phaseMax;
            if (target >= MaxLevel && stage == 3 && lastReturnStage == 3 && skipLevel4AfterReturnInStage3)
                target = MaxLevel - 1;
            if (target <= Level) return false;

            Level = target;
            return true;
        }

        /// <summary>Al volver de la zona segura: baja un nivel y bloquea la subida hasta la próxima fase tranquila.</summary>
        public void OnReturnFromSafeZone(int currentStage)
        {
            lastReturnStage = currentStage;
            Level = Clamp(Level - 1);
            RiseBlocked = true;
        }

        /// <summary>Atajo de pruebas: fija el nivel a mano.</summary>
        public void ForceLevel(int level) => Level = Clamp(level);

        static int Clamp(int level) => level < MinLevel ? MinLevel : level > MaxLevel ? MaxLevel : level;
    }
}
