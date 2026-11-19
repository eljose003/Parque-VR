using System;
using System.Collections.Generic;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Arm
{
    /// <summary>
    /// Calibración durante la preparación de la sesión: el paciente extiende la mano afectada y
    /// la mantiene quieta unos 2 s. Al terminar, el brazo aparece y la sesión pasa a la entrada.
    /// El lado afectado lo indica el terapeuta (en el editor, teclas I y D del panel de pruebas).
    /// El pulgar arriba de la mano sana, mantenido 1 s, da por hecha la calibración: mide con la
    /// pose de la mano afectada si está extendida, y si no usa las medidas por defecto.
    /// </summary>
    public class ArmCalibrator : MonoBehaviour
    {
        public VirtualArm arm;
        public SessionOrchestrator orchestrator;
        public ArmCalibration calibration = new ArmCalibration();
        [Tooltip("Pulgar arriba, uno por mano. Solo cuenta el de la mano sana.")]
        public List<HandHoldGesture> confirmGestures = new List<HandHoldGesture>();
        [Tooltip("Al calibrar se corrige la altura de los ojos, antes de que aparezca el parque.")]
        public ParqueVR.Core.SeatedEyeHeight seatedHeight;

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
            foreach (var g in confirmGestures) g.Requested += _ => Confirm();
        }

        /// <summary>Pulgar arriba: da por hecha la calibración.</summary>
        public void Confirm()
        {
            if (!Calibrating) return;
            var hand = arm.AffectedHand;
            var cam = Camera.main;
            if (hand != null && cam != null && hand.IsTracked)
            {
                Vector3 head = cam.transform.position;
                Vector3 flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                if (flat.sqrMagnitude > 0.5f && Vector3.Dot(hand.transform.position - head, flat) >= calibration.minForward)
                {
                    calibration.Apply(head, flat, hand.transform.position, arm.profile);
                    Finish();
                    return;
                }
            }
            CalibrateWithDefaults();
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
            foreach (var g in confirmGestures)
            {
                bool on = Calibrating && arm != null && g.side != arm.profile.side;
                if (g != null && g.enabled != on) g.enabled = on;
            }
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
            if (seatedHeight != null) seatedHeight.Apply();
            Calibrating = false;
            Calibrated?.Invoke(arm.profile);
            if (orchestrator != null) orchestrator.Machine.CompletePreparation();
        }
    }
}
