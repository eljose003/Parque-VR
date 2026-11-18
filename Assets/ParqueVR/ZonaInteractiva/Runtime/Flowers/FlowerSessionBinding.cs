using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>
    /// Conecta la recolección con la sesión del Modo 1: las flores aparecen en cada fase activa
    /// y se ocultan con un fundido al pasar a la tranquila.
    /// </summary>
    public class FlowerSessionBinding : MonoBehaviour
    {
        public SessionOrchestrator orchestrator;
        public FlowerCollection collection;

        void Start()
        {
            orchestrator.Machine.StepChanged += OnStep;
            OnStep(orchestrator.Machine.Step);
        }

        void OnDestroy()
        {
            if (orchestrator != null && orchestrator.Machine != null) orchestrator.Machine.StepChanged -= OnStep;
        }

        void OnStep(SessionStep step)
        {
            if (step.kind == StepKind.ActivePhase) collection.Activate();
            else if (collection.Active) collection.Deactivate();
        }
    }
}
