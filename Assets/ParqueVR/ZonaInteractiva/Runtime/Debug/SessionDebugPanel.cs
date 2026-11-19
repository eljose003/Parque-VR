using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;
using UnityEngine.UI;

namespace ParqueVR.ZonaInteractiva.DebugTools
{
    /// <summary>
    /// Panel de pruebas (F3): muestra el estado de la sesión frente al paciente y permite recorrerla.
    ///
    ///   Editor:  N siguiente paso · Espacio pausar · Z entrar/salir de la zona segura
    ///            + / - nivel de la escalera · H mostrar u ocultar
    ///            I / D brazo afectado izquierdo o derecho · K calibrar con medidas por defecto
    ///            T terminar la sesión desde la zona segura
    ///   Quest:   A siguiente paso · X pausar · Y entrar/salir de la zona segura
    ///
    /// El menú en la palma queda pendiente. No usa vibración.
    /// </summary>
    public class SessionDebugPanel : MonoBehaviour
    {
        public SessionOrchestrator orchestrator;
        public ArmCalibrator calibrator;
        public Vector3 panelPosition = new Vector3(0f, 1.55f, 1.6f);
        public bool visible = true;

        Text label;
        GameObject panel;
        bool showPanel;

        void Start()
        {
            // La información completa es para el terapeuta: solo en la pantalla del PC. En el Quest sin PC
            // el paciente ve las instrucciones simples (PatientInstructions); los atajos siguen funcionando.
            showPanel = OnDesktop;
            if (orchestrator == null) orchestrator = FindAnyObjectByType<SessionOrchestrator>();
            if (calibrator == null) calibrator = FindAnyObjectByType<ArmCalibrator>();
            BuildPanel();
        }

        void Update()
        {
            if (orchestrator == null || orchestrator.Machine == null) return;
            HandleInput(orchestrator.Machine);
            // Dentro de la zona segura se oculta, para no tapar sus propias indicaciones.
            panel.SetActive(showPanel && visible && !orchestrator.Machine.InSafeZone);
            if (visible) label.text = Describe(orchestrator.Snapshot) + DescribeArm() + DescribeHandsAndFlowers();
        }

        void HandleInput(SessionStateMachine m)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool next = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);
            bool pause = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch);
            bool safe = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch);
            int levelDelta = 0;
            bool endFromSafeZone = false;

            if (kb != null)
            {
                next |= kb.nKey.wasPressedThisFrame;
                pause |= kb.spaceKey.wasPressedThisFrame;
                safe |= kb.zKey.wasPressedThisFrame;
                if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) levelDelta = 1;
                if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) levelDelta = -1;
                if (kb.hKey.wasPressedThisFrame) visible = !visible;
                endFromSafeZone |= kb.tKey.wasPressedThisFrame;
                if (calibrator != null)
                {
                    if (kb.iKey.wasPressedThisFrame) calibrator.SetSide(ArmSide.Left);
                    if (kb.dKey.wasPressedThisFrame) calibrator.SetSide(ArmSide.Right);
                    if (kb.kKey.wasPressedThisFrame) calibrator.CalibrateWithDefaults();
                }
            }

            if (!m.Started) { if (next) m.Start(); return; }
            if (next) m.SkipStep();
            if (pause) m.SetPaused(!m.Paused);
            if (safe)
            {
                // Con el puente, el paso es gradual y abre la zona segura de verdad.
                var bridge = FindAnyObjectByType<SafeZoneBridge.SafeZoneBridge>();
                if (bridge != null) { if (bridge.InSafeZone) bridge.RequestReturn(); else bridge.RequestEnter("terapeuta"); }
                else if (m.InSafeZone) m.ExitSafeZone(); else m.EnterSafeZone();
            }
            if (endFromSafeZone) FindAnyObjectByType<SafeZoneBridge.SafeZoneBridge>()?.RequestReturn(endSession: true);
            if (levelDelta != 0) m.ForceLevel(m.Level + levelDelta);
        }

        public static string Describe(SessionSnapshot s)
        {
            string state = s.inSafeZone ? "EN ZONA SEGURA" : s.paused ? "EN PAUSA"
                : s.calmRemaining > 0f ? $"Calma tras zona segura ({s.calmRemaining:0} s)" : "Corriendo";
            string remaining = s.stepRemaining > 0f ? $"{(int)s.stepRemaining / 60}:{(int)s.stepRemaining % 60:00}" : "manual";
            return $"{s.mode} · {state}\n" +
                   $"{Name(s.step)}\n" +
                   $"Queda {remaining} · Sesión {(int)s.sessionElapsed / 60}:{(int)s.sessionElapsed % 60:00}\n" +
                   $"Nivel de estímulos {s.level}{(s.stimuliActive ? " (activos)" : "")}";
        }

        Flowers.FlowerCollection flowers;
        int missed;

        /// <summary>
        /// Para probar en el visor: si el Quest sigue las manos o los controles (el brazo virtual y el
        /// agarre necesitan las manos) y cuántas flores se recolectaron.
        /// </summary>
        string DescribeHandsAndFlowers()
        {
            if (flowers == null)
            {
                flowers = FindAnyObjectByType<Flowers.FlowerCollection>();
                if (flowers != null) flowers.Missed += _ => missed++;
            }
            string hands;
            var arm = calibrator != null ? calibrator.arm : null;
            bool left = arm != null && arm.leftHand != null && arm.leftHand.IsTracked;
            bool right = arm != null && arm.rightHand != null && arm.rightHand.IsTracked;
            if (left || right) hands = $"Manos: izq. {Shape(arm.leftHand, left)} · der. {Shape(arm.rightHand, right)}";
            else if (OVRInput.IsControllerConnected(OVRInput.Controller.Touch)) hands = "Manos: no se ven (suelta los controles)";
            else hands = "Manos: sin seguimiento";
            string f = flowers != null ? $"\nFlores: {flowers.CollectedCount} en su canasto, {missed} en otro" : "";
            var bridge = FindAnyObjectByType<SafeZoneBridge.SafeZoneBridge>();
            string safe = bridge != null && bridge.LastRequest.Length > 0 ? $"\nZona segura pedida por: {bridge.LastRequest}" : "";
            return "\n" + hands + f + safe;
        }

        // Forma de la mano (abierta, puño, pulgar arriba) para revisar los gestos en el visor.
        static string Shape(OVRHand hand, bool tracked)
        {
            if (!tracked) return "no se ve";
            return HandShapes.TryRead(hand.GetComponent<OVRSkeleton>(), out var p) ? HandShapes.Name(HandShapes.Classify(p, Vector3.up)) : "✓";
        }

        string DescribeArm()
        {
            if (calibrator == null || calibrator.arm == null) return "";
            var p = calibrator.arm.profile;
            string side = p.side == ArmSide.Left ? "izquierdo" : "derecho";
            if (calibrator.Calibrating)
                return $"\nBrazo {side}: extiende la mano y mantenla quieta ({calibrator.calibration.HeldFor:0.0} s)";
            string source = calibrator.arm.UsingBodyTracking ? "seguimiento de cuerpo" : "codo estimado";
            return p.calibrated ? $"\nBrazo {side} · {p.upperArmLength + p.forearmLength:0.00} m · {source}" : $"\nBrazo {side} sin calibrar";
        }

        static string Name(SessionStep step)
        {
            switch (step.kind)
            {
                case StepKind.Preparation: return "Preparación";
                case StepKind.Entry: return "Entrada";
                case StepKind.ActivePhase: return $"Etapa {step.stage} · fase activa";
                case StepKind.CalmPhase: return $"Etapa {step.stage} · fase tranquila";
                case StepKind.Closing: return "Cierre";
                default: return "Sesión terminada";
            }
        }

        /// <summary>En un computador el panel va en la pantalla del PC; en el Quest sin PC, frente al paciente.</summary>
        public static bool OnDesktop => !Application.isMobilePlatform;

        void BuildPanel()
        {
            panel = new GameObject("SessionDebugCanvas");
            panel.transform.SetParent(transform, false);
            panel.transform.position = panelPosition;
            panel.transform.localScale = Vector3.one * 0.001f;

            var canvas = panel.AddComponent<Canvas>();
            Transform frame = panel.transform;
            if (OnDesktop)
            {
                // En un PC (con Link) va en la pantalla del computador: el visor no lo dibuja.
                // Unity hace que un lienzo de pantalla ocupe toda la pantalla, así que el panel va en un
                // marco propio, arriba a la izquierda.
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 40;
                var rt = new GameObject("Frame", typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(panel.transform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(900f, 400f);
                rt.localScale = Vector3.one * 0.9f;
                rt.anchoredPosition = new Vector2(20f, -20f);
                frame = rt;
            }
            else
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = Camera.main;
                ((RectTransform)panel.transform).sizeDelta = new Vector2(760f, 260f);
            }

            var background = new GameObject("Background").AddComponent<Image>();
            background.transform.SetParent(frame, false);
            background.color = new Color(0.96f, 0.94f, 0.88f, 0.85f);
            Stretch(background.rectTransform);

            label = new GameObject("Label").AddComponent<Text>();
            label.transform.SetParent(frame, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = OnDesktop ? 40 : 34;
            label.color = new Color(0.25f, 0.3f, 0.28f);
            label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.rectTransform);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
