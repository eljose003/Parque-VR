using System;
using System.Collections.Generic;

namespace ParqueVR.ZonaInteractiva.Session
{
    public enum StepKind { Preparation, Entry, ActivePhase, CalmPhase, Closing, Finished }

    /// <summary>Un paso del guion: qué ocurre y en qué etapa del brazo (0 si no aplica).</summary>
    [Serializable]
    public struct SessionStep
    {
        public StepKind kind;
        public int stage;

        public SessionStep(StepKind kind, int stage = 0)
        {
            this.kind = kind;
            this.stage = stage;
        }

        public override string ToString() => stage > 0 ? $"{kind} (etapa {stage})" : kind.ToString();
    }

    /// <summary>
    /// Un modo de sesión define su guion. El Modo 2 (#12) se suma implementando esta interfaz,
    /// sin tocar el orquestador.
    /// </summary>
    public interface ISessionMode
    {
        string Name { get; }
        IReadOnlyList<SessionStep> BuildSteps(SessionConfig config);
    }

    /// <summary>Modo 1: entrada, 3 etapas con fase activa y tranquila, y cierre.</summary>
    public class Mode1 : ISessionMode
    {
        public string Name => "Modo 1";

        public IReadOnlyList<SessionStep> BuildSteps(SessionConfig config)
        {
            var steps = new List<SessionStep>
            {
                new SessionStep(StepKind.Preparation),
                new SessionStep(StepKind.Entry),
            };
            for (int stage = 1; stage <= SessionConfig.StageCount; stage++)
            {
                steps.Add(new SessionStep(StepKind.ActivePhase, stage));
                steps.Add(new SessionStep(StepKind.CalmPhase, stage));
            }
            steps.Add(new SessionStep(StepKind.Closing));
            steps.Add(new SessionStep(StepKind.Finished));
            return steps;
        }
    }

    /// <summary>
    /// Todo lo que se mueve o cuenta tiempo (estímulos, flores, audio, animaciones) lo implementa,
    /// para que el orquestador lo congele y lo reanude junto con la sesión.
    /// </summary>
    public interface IPausable
    {
        void SetPaused(bool paused);
    }

    /// <summary>Foto del estado, lista para mostrarla o enviarla a la companion app.</summary>
    [Serializable]
    public struct SessionSnapshot
    {
        public string mode;
        public SessionStep step;
        public int stepIndex;
        public float stepElapsed;
        public float stepRemaining;
        public float sessionElapsed;
        public int level;
        public bool stimuliActive;
        public bool paused;
        public bool inSafeZone;
        public float calmRemaining;
    }
}
