using System;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>
    /// Calibración durante la preparación de la sesión: el paciente extiende la mano afectada y
    /// la mantiene quieta unos 2 s. Al terminar, el brazo aparece y la sesión pasa a la entrada.
    /// El lado afectado lo indica el terapeuta (en el editor, teclas I y D del panel de pruebas).
    /// </summary>
    public class ArmCalibrator : MonoBehaviour
    {
        public VirtualArm arm;
        public SessionOrchestrator orchestrator;
        public ArmCalibration calibration = new ArmCalibration();

        public bool Calibrating { get; private set; }
        public event Action<ArmProfile> Calibrated;

        void Start()
        {
            // El constructor de la escena desactiva autoCompletePreparation en el orquestador.
            if (orchestrator != null)
            {
                orchestrator.Machine.StepChanged += OnStep;
                if (orchestrator.Machine.Step.kind == StepKind.Preparation) Begin();
            }
        }

        void OnStep(SessionStep step)
        {
            if (step.kind == StepKind.Preparation && !arm.profile.calibrated) Begin();
        }

        public void SetSide(ArmSide side)
        {
            arm.profile.side = side;
            arm.profile.calibrated = false;
            Begin();
        }

        public void Begin()
        {
            calibration.Reset();
            Calibrating = true;
        }

        void Update()
        {
            if (!Calibrating || arm == null) return;
            var hand = arm.AffectedHand;
            var cam = Camera.main;
            if (hand == null || cam == null || !hand.IsTracked || !hand.IsDataHighConfidence)
            {
                calibration.Reset();
                return;
            }

            if (calibration.AddSample(Time.unscaledDeltaTime, cam.transform.position, cam.transform.forward,
                    hand.transform.position, arm.profile))
                Finish();
        }

        /// <summary>Atajo de pruebas sin visor: calibra con las medidas por defecto.</summary>
        public void CalibrateWithDefaults()
        {
            var cam = Camera.main;
            Vector3 head = cam != null ? cam.transform.position : Vector3.up * 1.15f;
            Vector3 forward = Vector3.forward;
            Vector3 shoulder = ArmMath.EstimateShoulder(head, 0f, arm.profile.side, arm.profile.shoulderDown, arm.profile.shoulderLateral);
            calibration.Apply(head, forward, shoulder + forward * 0.55f, arm.profile);
            Finish();
        }

        void Finish()
        {
            Calibrating = false;
            Calibrated?.Invoke(arm.profile);
            if (orchestrator != null) orchestrator.Machine.CompletePreparation();
        }
    }
}
