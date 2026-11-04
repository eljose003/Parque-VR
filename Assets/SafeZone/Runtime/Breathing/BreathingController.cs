using System;
using UnityEngine;
using UnityEngine.Events;

namespace SafeZone.Breathing
{
    /// <summary>
    /// Núcleo del ejercicio de respiración. Lleva el tiempo, las fases y el estado de la sesión,
    /// y publica un valor suavizado <see cref="Breath01"/> (0 = pulmones vacíos, 1 = llenos)
    /// que siguen la esfera, las flores y la interfaz.
    ///
    /// No usa Time.timeScale ni corrutinas: la pausa congela el reloj interno y todo
    /// se reanuda exactamente donde quedó.
    /// </summary>
    [DisallowMultipleComponent]
    public class BreathingController : MonoBehaviour
    {
        [Header("Patrón de respiración (segundos)")]
        public BreathingPattern pattern = new BreathingPattern();

        [Tooltip("Opcional. Si se asigna, su patrón reemplaza al de arriba cada vez que se inicia el ejercicio.")]
        public BreathingPatternPreset preset;

        [Header("Sesión")]
        [Tooltip("Ciclos por sesión. 0 = sin límite (el terapeuta finaliza manualmente).")]
        [Min(0)] public int totalCycles = 6;

        [Tooltip("Segundos de preparación antes del primer ciclo («Prepárate»).")]
        [Min(0f)] public float preparationSeconds = 3f;

        [Tooltip("Segundos de transición al usar «Reiniciar ciclo».")]
        [Min(0f)] public float restartPreparationSeconds = 1.5f;

        [Tooltip("Modalidad visual: esfera (Ejercicio 1), entorno (Ejercicio 2) o ambos.")]
        public BreathingMode mode = BreathingMode.VisualElement;

        public bool autoStart = false;

        [Header("Suavizado (evita cambios bruscos)")]
        [Tooltip("Suavizado durante el ejercicio. Valores pequeños = sigue la curva con fidelidad.")]
        [Range(0.01f, 0.5f)] public float runningSmoothTime = 0.12f;

        [Tooltip("Suavizado al volver al reposo (al finalizar o reiniciar).")]
        [Range(0.2f, 3f)] public float restSmoothTime = 0.9f;

        [Header("Eventos (opcional, para audio, registro clínico, etc.)")]
        public UnityEvent onExerciseStarted = new UnityEvent();
        public UnityEvent onExercisePaused = new UnityEvent();
        public UnityEvent onExerciseResumed = new UnityEvent();
        public UnityEvent onExerciseStopped = new UnityEvent();
        public UnityEvent onExerciseCompleted = new UnityEvent();
        public PhaseEvent onPhaseChanged = new PhaseEvent();

        [Serializable] public class PhaseEvent : UnityEvent<BreathPhase> { }

        public event Action<ExerciseState> StateChanged;
        public event Action<BreathPhase> PhaseChanged;
        public event Action<BreathingMode> ModeChanged;
        public event Action<int> CycleCompleted;

        public ExerciseState State { get; private set; }
        public BreathPhase Phase { get; private set; }
        public float PhaseElapsed { get; private set; }
        public int CurrentCycle { get; private set; }
        public int CompletedCycles { get; private set; }
        public float PreparationRemaining { get; private set; }

        /// <summary>Valor de respiración suavizado: 0 = exhalado, 1 = inhalado.</summary>
        public float Breath01 { get; private set; }

        public float PhaseDuration { get { return pattern.Duration(Phase); } }

        public float PhaseProgress
        {
            get { return PhaseDuration > 0f ? Mathf.Clamp01(PhaseElapsed / PhaseDuration) : 1f; }
        }

        public float PhaseRemaining { get { return Mathf.Max(0f, PhaseDuration - PhaseElapsed); } }

        /// <summary>Posición 0..1 dentro del ciclo completo (para la barra de progreso).</summary>
        public float CycleProgress
        {
            get
            {
                if (State == ExerciseState.Preparing) return 0f;
                float cycle = pattern.CycleSeconds;
                return cycle > 0f ? Mathf.Clamp01((pattern.PhaseStart(Phase) + PhaseElapsed) / cycle) : 0f;
            }
        }

        public bool IsActive
        {
            get
            {
                return State == ExerciseState.Preparing || State == ExerciseState.Running
                    || State == ExerciseState.Paused;
            }
        }

        public bool ShowsVisualElement { get { return mode != BreathingMode.Environment; } }
        public bool ShowsEnvironment { get { return mode != BreathingMode.VisualElement; } }

        ExerciseState stateBeforePause;
        float breathVelocity;

        void OnValidate()
        {
            if (pattern != null) pattern.Validate();
        }

        void Start()
        {
            if (autoStart) StartExercise();
        }

        // ------------------------------------------------------------------ API pública

        /// <summary>Iniciar ejercicio (si está en pausa, reanuda).</summary>
        public void StartExercise()
        {
            if (State == ExerciseState.Paused) { Resume(); return; }
            if (State == ExerciseState.Running || State == ExerciseState.Preparing) return;

            if (preset != null && preset.pattern != null) pattern = preset.pattern.Clone();
            pattern.Validate();

            CompletedCycles = 0;
            CurrentCycle = 1;
            BeginPreparation(preparationSeconds);
            onExerciseStarted.Invoke();
        }

        public void Pause()
        {
            if (State != ExerciseState.Running && State != ExerciseState.Preparing) return;
            stateBeforePause = State;
            SetState(ExerciseState.Paused);
            onExercisePaused.Invoke();
        }

        public void Resume()
        {
            if (State != ExerciseState.Paused) return;
            SetState(stateBeforePause);
            onExerciseResumed.Invoke();
        }

        /// <summary>Un único botón: Comenzar → Pausar → Continuar.</summary>
        public void TogglePrimary()
        {
            switch (State)
            {
                case ExerciseState.Running:
                case ExerciseState.Preparing: Pause(); break;
                case ExerciseState.Paused: Resume(); break;
                default: StartExercise(); break;
            }
        }

        /// <summary>Finalizar: el paciente puede detenerse en cualquier momento.</summary>
        public void StopExercise()
        {
            if (!IsActive) return;
            SetState(ExerciseState.Idle);
            onExerciseStopped.Invoke();
        }

        /// <summary>Vuelve suavemente al inicio del ciclo actual (no cuenta como ciclo completado).</summary>
        public void RestartCycle()
        {
            if (!IsActive) { StartExercise(); return; }
            BeginPreparation(restartPreparationSeconds);
        }

        public void SetMode(BreathingMode newMode)
        {
            if (mode == newMode) return;
            mode = newMode;
            if (ModeChanged != null) ModeChanged(mode);
        }

        /// <summary>Para botones de UI: 0 = esfera, 1 = entorno, 2 = ambos.</summary>
        public void SetModeIndex(int index)
        {
            SetMode((BreathingMode)Mathf.Clamp(index, 0, 2));
        }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            float dt = Time.deltaTime;
            if (State == ExerciseState.Paused || dt <= 0f) return; // todo queda congelado

            float target = 0f;
            float smooth = restSmoothTime;

            if (State == ExerciseState.Preparing)
            {
                PreparationRemaining -= dt;
                if (PreparationRemaining <= 0f)
                {
                    PreparationRemaining = 0f;
                    SetState(ExerciseState.Running);
                    EnterPhase(BreathPhase.Inhale, 0f);
                }
            }
            else if (State == ExerciseState.Running)
            {
                PhaseElapsed += dt;
                int guard = 0;
                while (State == ExerciseState.Running && PhaseElapsed >= PhaseDuration && guard++ < 8)
                    AdvancePhase();

                if (State == ExerciseState.Running)
                {
                    target = EvaluateCurve();
                    smooth = runningSmoothTime;
                }
            }

            Breath01 = Mathf.SmoothDamp(Breath01, target, ref breathVelocity, smooth, Mathf.Infinity, dt);
        }

        float EvaluateCurve()
        {
            switch (Phase)
            {
                case BreathPhase.Inhale: return SafeZoneUtil.EaseInOutSine(PhaseProgress);
                case BreathPhase.HoldIn: return 1f;
                case BreathPhase.Exhale: return 1f - SafeZoneUtil.EaseInOutSine(PhaseProgress);
                default: return 0f;
            }
        }

        void AdvancePhase()
        {
            float overflow = PhaseElapsed - PhaseDuration;
            int current = (int)Phase;
            int next = current;
            for (int i = 0; i < 4; i++)
            {
                next = (next + 1) % 4;
                if (pattern.Duration((BreathPhase)next) > 0f) break;
            }

            if (next <= current) // se cerró un ciclo
            {
                CompletedCycles++;
                if (CycleCompleted != null) CycleCompleted(CompletedCycles);

                if (totalCycles > 0 && CompletedCycles >= totalCycles)
                {
                    SetState(ExerciseState.Completed);
                    onExerciseCompleted.Invoke();
                    return;
                }
                CurrentCycle++;
            }

            EnterPhase((BreathPhase)next, overflow);
        }

        void BeginPreparation(float seconds)
        {
            Phase = BreathPhase.Inhale;
            PhaseElapsed = 0f;
            PreparationRemaining = seconds;
            if (seconds > 0f)
            {
                SetState(ExerciseState.Preparing);
            }
            else
            {
                SetState(ExerciseState.Running);
                EnterPhase(BreathPhase.Inhale, 0f);
            }
        }

        void EnterPhase(BreathPhase phase, float startElapsed)
        {
            Phase = phase;
            PhaseElapsed = Mathf.Max(0f, startElapsed);
            if (PhaseChanged != null) PhaseChanged(phase);
            onPhaseChanged.Invoke(phase);
        }

        void SetState(ExerciseState newState)
        {
            if (State == newState) return;
            State = newState;
            if (StateChanged != null) StateChanged(newState);
        }
    }
}
