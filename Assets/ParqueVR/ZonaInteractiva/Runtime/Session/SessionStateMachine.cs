using System;
using System.Collections.Generic;

namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Flujo de la sesión (diagrama de diseno-sesion.md) con su propio reloj: avanza solo con
    /// <see cref="Tick"/> y solo cuando la sesión corre. Pausar o estar en la zona segura congela
    /// todo, y al reanudar sigue en el segundo exacto. Sin dependencias de Unity.
    /// </summary>
    public class SessionStateMachine
    {
        readonly SessionConfig config;
        readonly ISessionMode mode;
        readonly IReadOnlyList<SessionStep> steps;
        readonly StimulusLadder ladder = new StimulusLadder();

        public int StepIndex { get; private set; } = -1;
        public float StepElapsed { get; private set; }
        public float SessionElapsed { get; private set; }
        public bool Paused { get; private set; }
        public bool InSafeZone { get; private set; }
        public float CalmRemaining { get; private set; }

        public SessionStep Step => StepIndex >= 0 ? steps[StepIndex] : new SessionStep(StepKind.Preparation);
        public bool Started => StepIndex >= 0;
        public bool Finished => Started && Step.kind == StepKind.Finished;
        public bool Running => Started && !Finished && !Paused && !InSafeZone && CalmRemaining <= 0f;
        public int Level => ladder.Level;
        public bool StimuliActive => Running && Step.kind == StepKind.CalmPhase;
        public float StepDuration => config.Duration(Step);
        public float StepRemaining => StepDuration > 0f ? Math.Max(0f, StepDuration - StepElapsed) : 0f;
        public IReadOnlyList<SessionStep> Steps => steps;

        public event Action<SessionStep> StepChanged;
        public event Action<int> LevelChanged;
        public event Action<bool> PausedChanged;
        public event Action<bool> SafeZoneChanged;

        public SessionStateMachine(SessionConfig config, ISessionMode mode)
        {
            this.config = config;
            this.mode = mode;
            steps = mode.BuildSteps(config);
        }

        public void Start()
        {
            if (Started) return;
            SessionElapsed = 0f;
            EnterStep(0);
        }

        /// <summary>Avanza el reloj de la sesión. Llamar una vez por cuadro con el tiempo real transcurrido.</summary>
        public void Tick(float dt)
        {
            if (!Started || Finished || Paused || InSafeZone || dt <= 0f) return;

            if (CalmRemaining > 0f)
            {
                CalmRemaining -= dt;
                if (CalmRemaining <= 1e-4f) CalmRemaining = 0f; // evita restos por redondeo
                return; // la calma tras la zona segura no cuenta en la sesión
            }

            StepElapsed += dt;
            SessionElapsed += dt;

            if (Step.kind == StepKind.CalmPhase && ladder.UpdateCalmPhase(StepElapsed / StepDuration, config.levelUpAtFraction))
                LevelChanged?.Invoke(ladder.Level);

            // Una preparación de duración 0 espera a CompletePreparation().
            if (StepDuration > 0f && StepElapsed >= StepDuration)
            {
                float overflow = StepElapsed - StepDuration;
                SessionElapsed -= overflow; // el sobrante se cuenta en el paso siguiente
                EnterStep(StepIndex + 1);
                if (overflow > 0f) Tick(overflow);
            }
        }

        /// <summary>Termina la preparación cuando la calibración del brazo está lista.</summary>
        public void CompletePreparation()
        {
            if (Started && Step.kind == StepKind.Preparation) EnterStep(StepIndex + 1);
        }

        public void SetPaused(bool paused)
        {
            if (Paused == paused || !Started) return;
            Paused = paused;
            PausedChanged?.Invoke(paused);
        }

        public void EnterSafeZone()
        {
            if (!Started || Finished || InSafeZone) return;
            InSafeZone = true;
            SafeZoneChanged?.Invoke(true);
        }

        /// <summary>Vuelve a la misma fase con el tiempo que le quedaba; la escalera baja un nivel.</summary>
        public void ExitSafeZone()
        {
            if (!InSafeZone) return;
            InSafeZone = false;
            ladder.OnReturnFromSafeZone(Step.stage);
            CalmRemaining = config.calmAfterSafeZoneSeconds;
            SafeZoneChanged?.Invoke(false);
            LevelChanged?.Invoke(ladder.Level);
        }

        /// <summary>El terapeuta termina la sesión desde la zona segura: pasa directo al cierre.</summary>
        public void EndFromSafeZone()
        {
            if (!InSafeZone) return;
            InSafeZone = false;
            CalmRemaining = 0f;
            SafeZoneChanged?.Invoke(false);
            JumpTo(StepKind.Closing);
        }

        /// <summary>
        /// El paciente pulsa Terminar en la zona segura: termina la experiencia sin volver al parque.
        /// La escena muestra la sala real (passthrough).
        /// </summary>
        public void FinishFromSafeZone()
        {
            if (!InSafeZone) return;
            InSafeZone = false;
            CalmRemaining = 0f;
            SafeZoneChanged?.Invoke(false);
            JumpTo(StepKind.Finished);
        }

        // ------------------------------------------------------------ atajos de pruebas

        public void SkipStep()
        {
            if (Started && !Finished) EnterStep(StepIndex + 1);
        }

        public void ForceLevel(int level)
        {
            ladder.ForceLevel(level);
            LevelChanged?.Invoke(ladder.Level);
        }

        public SessionSnapshot Snapshot() => new SessionSnapshot
        {
            mode = mode.Name,
            step = Step,
            stepIndex = StepIndex,
            stepElapsed = StepElapsed,
            stepRemaining = StepRemaining,
            sessionElapsed = SessionElapsed,
            level = Level,
            stimuliActive = StimuliActive,
            paused = Paused,
            inSafeZone = InSafeZone,
            calmRemaining = CalmRemaining,
        };

        void JumpTo(StepKind kind)
        {
            for (int i = 0; i < steps.Count; i++)
                if (steps[i].kind == kind) { EnterStep(i); return; }
        }

        void EnterStep(int index)
        {
            StepIndex = Math.Min(index, steps.Count - 1);
            StepElapsed = 0f;
            if (Step.kind == StepKind.CalmPhase)
            {
                ladder.EnterCalmPhase(Step.stage, config.LevelsForStage(Step.stage), config.skipLevel4AfterSafeZoneInStage3);
                LevelChanged?.Invoke(ladder.Level);
            }
            StepChanged?.Invoke(Step);
        }
    }
}
