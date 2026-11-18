using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Conecta la máquina de estados de la sesión con la escena: avanza su reloj con el tiempo
    /// real (no depende de Time.timeScale) y congela todo lo que implementa <see cref="IPausable"/>
    /// cuando la sesión se pausa o el paciente está en la zona segura.
    /// </summary>
    [DisallowMultipleComponent]
    public class SessionOrchestrator : MonoBehaviour
    {
        public SessionConfig config;
        public bool startOnPlay = true;

        [Tooltip("Mientras no exista la calibración del brazo (F2), la preparación se salta al empezar.")]
        public bool autoCompletePreparation = true;

        public SessionStateMachine Machine { get; private set; }
        public SessionSnapshot Snapshot => Machine.Snapshot();

        readonly List<IPausable> pausables = new List<IPausable>();
        bool frozen;

        void Awake()
        {
            if (config == null) config = SessionConfig.CreateDefault();
            Machine = new SessionStateMachine(config, new Mode1());
            Machine.PausedChanged += _ => ApplyFreeze();
            Machine.SafeZoneChanged += _ => ApplyFreeze();
        }

        void Start()
        {
            pausables.AddRange(FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IPausable>());
            if (!startOnPlay) return;
            Machine.Start();
            if (autoCompletePreparation) Machine.CompletePreparation();
        }

        void Update() => Machine.Tick(Time.unscaledDeltaTime);

        public void Register(IPausable pausable)
        {
            if (pausable == null || pausables.Contains(pausable)) return;
            pausables.Add(pausable);
            pausable.SetPaused(frozen);
        }

        public void Unregister(IPausable pausable) => pausables.Remove(pausable);

        void ApplyFreeze()
        {
            bool shouldFreeze = Machine.Paused || Machine.InSafeZone;
            if (shouldFreeze == frozen) return;
            frozen = shouldFreeze;
            foreach (var p in pausables) p?.SetPaused(frozen);
        }
    }
}
