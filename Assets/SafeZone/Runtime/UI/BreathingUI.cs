using SafeZone.Breathing;
using UnityEngine;
using UnityEngine.UI;

namespace SafeZone.UI
{
    /// <summary>
    /// Interfaz del ejercicio: indicación de fase («Inhala», «Mantén», «Exhala») con fundido suave,
    /// barra de progreso del ciclo con un marcador, y botones grandes de control.
    /// Los botones se conectan por código en Awake (no hace falta configurar OnClick a mano).
    /// </summary>
    public class BreathingUI : MonoBehaviour
    {
        public BreathingController controller;

        [Header("Indicaciones")]
        public Text phaseText;
        public Text subtitleText;
        [Tooltip("CanvasGroup que contiene el texto de fase (para el fundido).")]
        public CanvasGroup phaseGroup;
        [Range(0.1f, 1f)] public float textFadeSeconds = 0.35f;
        [Tooltip("Muestra los segundos restantes de la fase. Desactivado por defecto para no generar presión.")]
        public bool showSecondsRemaining = false;

        [Header("Progreso del ciclo")]
        public RectTransform cycleBar;
        public CanvasGroup cycleBarGroup;
        public Sprite barSprite;
        public Color inhaleColor = new Color(0.60f, 0.86f, 0.76f);
        public Color holdColor = new Color(0.76f, 0.71f, 0.90f);
        public Color exhaleColor = new Color(0.50f, 0.80f, 0.83f);
        public Color holdOutColor = new Color(0.85f, 0.85f, 0.80f);
        public Color markerColor = new Color(0.20f, 0.33f, 0.33f);
        [Range(0f, 1f)] public float inactiveSegmentAlpha = 0.4f;

        [Header("Controles")]
        public Button primaryButton;
        public Text primaryLabel;
        public Button restartButton;
        public Button stopButton;
        [Tooltip("Orden: Esfera, Parque, Ambos.")]
        public Button[] modeButtons = new Button[0];
        public Color modeSelectedColor = new Color(0.62f, 0.86f, 0.84f);
        public Color modeNormalColor = new Color(0.95f, 0.93f, 0.86f);

        [Header("Textos (editables)")]
        public string inhaleLabel = "Inhala";
        public string holdLabel = "Mantén";
        public string exhaleLabel = "Exhala";
        public string holdOutLabel = "Descansa";
        public string prepareLabel = "Prepárate";
        public string pausedLabel = "En pausa";
        public string idleLabel = "Respira con calma";
        public string completedLabel = "Bien hecho";
        public string idleSubtitle = "Cuando quieras, pulsa «Comenzar»";
        public string prepareSubtitle = "Sigue la esfera con la mirada";
        public string prepareSubtitleEnvironment = "Mira las flores frente a ti";
        public string pausedSubtitle = "Continúa cuando te sientas listo/a";
        public string completedSubtitle = "Puedes seguir descansando aquí";
        public string cycleFormat = "Ciclo {0} de {1}";
        public string cycleFormatUnlimited = "Ciclo {0}";
        public string startText = "Comenzar";
        public string pauseText = "Pausar";
        public string resumeText = "Continuar";

        Image[] segments = new Image[0];
        RectTransform marker;
        BreathingPattern builtFor;
        string pendingPhaseText;
        float barAlpha, barVel;

        void Awake()
        {
            if (controller == null) controller = SafeZoneUtil.FindFirst<BreathingController>();
            if (controller == null) { enabled = false; return; }

            if (primaryButton != null) primaryButton.onClick.AddListener(controller.TogglePrimary);
            if (restartButton != null) restartButton.onClick.AddListener(controller.RestartCycle);
            if (stopButton != null) stopButton.onClick.AddListener(controller.StopExercise);
            for (int i = 0; i < modeButtons.Length; i++)
            {
                int index = i;
                if (modeButtons[i] != null) modeButtons[i].onClick.AddListener(() => controller.SetModeIndex(index));
            }

            if (phaseText != null) pendingPhaseText = phaseText.text = idleLabel;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (builtFor == null || !builtFor.SameAs(controller.pattern)) BuildCycleBar();

            UpdatePhaseText(dt);
            UpdateCycleBar(dt);
            UpdateButtons();
        }

        // ------------------------------------------------------------------ Textos

        void UpdatePhaseText(float dt)
        {
            string desired;
            string subtitle;
            switch (controller.State)
            {
                case ExerciseState.Preparing:
                    desired = prepareLabel;
                    subtitle = controller.ShowsVisualElement ? prepareSubtitle : prepareSubtitleEnvironment;
                    break;
                case ExerciseState.Running:
                    desired = PhaseLabel(controller.Phase);
                    if (showSecondsRemaining) desired += "  " + Mathf.CeilToInt(controller.PhaseRemaining);
                    subtitle = controller.totalCycles > 0
                        ? string.Format(cycleFormat, controller.CurrentCycle, controller.totalCycles)
                        : string.Format(cycleFormatUnlimited, controller.CurrentCycle);
                    break;
                case ExerciseState.Paused:
                    desired = pausedLabel;
                    subtitle = pausedSubtitle;
                    break;
                case ExerciseState.Completed:
                    desired = completedLabel;
                    subtitle = completedSubtitle;
                    break;
                default:
                    desired = idleLabel;
                    subtitle = idleSubtitle;
                    break;
            }

            if (subtitleText != null && subtitleText.text != subtitle) subtitleText.text = subtitle;
            if (phaseText == null) return;

            pendingPhaseText = desired;
            float step = dt / Mathf.Max(0.05f, textFadeSeconds);

            if (phaseText.text != pendingPhaseText)
            {
                // Con segundos visibles se actualiza sin fundido cuando solo cambia el número.
                bool sameWord = showSecondsRemaining && controller.State == ExerciseState.Running &&
                                phaseText.text.StartsWith(PhaseLabel(controller.Phase));
                if (phaseGroup == null || sameWord)
                {
                    phaseText.text = pendingPhaseText;
                }
                else
                {
                    phaseGroup.alpha = Mathf.MoveTowards(phaseGroup.alpha, 0f, step);
                    if (phaseGroup.alpha <= 0.01f) phaseText.text = pendingPhaseText;
                }
            }
            else if (phaseGroup != null)
            {
                phaseGroup.alpha = Mathf.MoveTowards(phaseGroup.alpha, 1f, step);
            }
        }

        string PhaseLabel(BreathPhase phase)
        {
            switch (phase)
            {
                case BreathPhase.Inhale: return inhaleLabel;
                case BreathPhase.HoldIn: return holdLabel;
                case BreathPhase.Exhale: return exhaleLabel;
                default: return holdOutLabel;
            }
        }

        // ------------------------------------------------------------------ Barra de progreso

        void BuildCycleBar()
        {
            builtFor = controller.pattern.Clone();
            if (cycleBar == null) return;

            for (int i = cycleBar.childCount - 1; i >= 0; i--)
            {
                Transform child = cycleBar.GetChild(i);
                if (child.name.StartsWith("Segment_") || child.name == "Marker") Destroy(child.gameObject);
            }

            float cycle = Mathf.Max(0.01f, builtFor.CycleSeconds);
            segments = new Image[4];
            float start = 0f;
            const float gap = 0.006f;
            for (int i = 0; i < 4; i++)
            {
                float d = builtFor.Duration((BreathPhase)i);
                if (d <= 0f) continue;
                float a = start / cycle;
                float b = (start + d) / cycle;
                start += d;

                var go = new GameObject("Segment_" + (BreathPhase)i, typeof(RectTransform), typeof(Image));
                go.layer = cycleBar.gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(cycleBar, false);
                rt.anchorMin = new Vector2(a + (i == 0 ? 0f : gap), 0f);
                rt.anchorMax = new Vector2(b - gap, 1f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = barSprite;
                img.type = barSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                img.raycastTarget = false;
                img.color = SegmentColor((BreathPhase)i);
                segments[i] = img;
            }

            var m = new GameObject("Marker", typeof(RectTransform), typeof(Image));
            m.layer = cycleBar.gameObject.layer;
            marker = (RectTransform)m.transform;
            marker.SetParent(cycleBar, false);
            marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f);
            marker.pivot = new Vector2(0.5f, 0.5f);
            float h = cycleBar.rect.height;
            marker.sizeDelta = new Vector2(h * 1.5f, h * 1.9f);
            var mi = m.GetComponent<Image>();
            mi.sprite = barSprite;
            mi.type = barSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            mi.raycastTarget = false;
            mi.color = markerColor;
        }

        Color SegmentColor(BreathPhase p)
        {
            switch (p)
            {
                case BreathPhase.Inhale: return inhaleColor;
                case BreathPhase.HoldIn: return holdColor;
                case BreathPhase.Exhale: return exhaleColor;
                default: return holdOutColor;
            }
        }

        void UpdateCycleBar(float dt)
        {
            if (cycleBar == null) return;

            bool show = controller.State == ExerciseState.Running || controller.State == ExerciseState.Paused;
            barAlpha = Mathf.SmoothDamp(barAlpha, show ? 1f : 0f, ref barVel, 0.4f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
            if (cycleBarGroup != null) cycleBarGroup.alpha = barAlpha;

            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null) continue;
                Color c = SegmentColor((BreathPhase)i);
                bool current = controller.State != ExerciseState.Preparing && (int)controller.Phase == i;
                c.a = current ? 1f : inactiveSegmentAlpha;
                segments[i].color = Color.Lerp(segments[i].color, c, Mathf.Clamp01(dt * 6f));
            }

            if (marker != null)
            {
                float x = controller.CycleProgress * cycleBar.rect.width;
                marker.anchoredPosition = new Vector2(x, 0f);
            }
        }

        // ------------------------------------------------------------------ Botones

        void UpdateButtons()
        {
            if (primaryLabel != null)
            {
                string label;
                switch (controller.State)
                {
                    case ExerciseState.Running:
                    case ExerciseState.Preparing: label = pauseText; break;
                    case ExerciseState.Paused: label = resumeText; break;
                    default: label = startText; break;
                }
                if (primaryLabel.text != label) primaryLabel.text = label;
            }

            bool active = controller.IsActive;
            if (restartButton != null && restartButton.interactable != active) restartButton.interactable = active;
            if (stopButton != null && stopButton.interactable != active) stopButton.interactable = active;

            for (int i = 0; i < modeButtons.Length; i++)
            {
                if (modeButtons[i] == null) continue;
                var img = modeButtons[i].targetGraphic as Image;
                if (img == null) continue;
                Color target = (int)controller.mode == i ? modeSelectedColor : modeNormalColor;
                if (img.color != target) img.color = target;
            }
        }
    }
}
