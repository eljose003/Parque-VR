using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Flowers;
using UnityEngine;
using UnityEngine.UI;

namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Instrucciones para el paciente: frases simples, al centro de la vista, según el momento de la
    /// sesión. Al recolectar flores muestra los pasos uno tras otro y avisa si la flor quedó bien o en
    /// un canasto de otro color. Aparece con un fundido y se desvanece para no estorbar.
    /// La información completa (fase, tiempos, nivel) va solo en la pantalla del PC.
    /// </summary>
    public class PatientInstructions : MonoBehaviour
    {
        public SessionOrchestrator orchestrator;
        public ArmCalibrator calibrator;
        public FlowerCollection flowers;
        [Tooltip("Posición frente al paciente sentado (m): al centro, un poco bajo la línea de los ojos.")]
        public Vector3 position = new Vector3(0f, 1.0f, 1.5f);
        [Tooltip("Segundos de cada paso cuando una instrucción tiene varios.")]
        public float stepSeconds = 5f;
        public float showSeconds = 7f;
        public float fadeSeconds = 0.6f;
        [Tooltip("Si pasa este tiempo sin dejar una flor, se repiten los pasos.")]
        public float repeatAfterSeconds = 30f;

        public string Current { get; private set; } = "";
        public float Alpha => group != null ? group.alpha : 0f;

        public const string Pinch = "Junta el pulgar y el índice\nsobre una flor para tomarla";
        public const string Drop = "Llévala al canasto de su color\ny abre los dedos para soltarla";
        public const string WellDone = "¡Muy bien!";
        public const string WrongBasket = "Ese canasto es de otro color.\nBusca el del mismo color";

        CanvasGroup group;
        Text label;
        string[] sequence = new string[0];
        int index;
        float shownFor;
        string feedback;
        float feedbackLeft;
        float sinceLastDrop;

        /// <summary>La primera frase para el paciente en cada momento. Vacía = no mostrar nada.</summary>
        public static string Message(SessionStep step, bool calibrating, bool paused, bool inSafeZone,
            ArmSide affected = ArmSide.Left) => Steps(step, calibrating, paused, inSafeZone, affected)[0];

        /// <summary>
        /// Las frases para el paciente, en orden. Al recolectar flores son varios pasos cortos:
        /// qué mano usar (según la etapa), cómo tomar la flor y cómo soltarla en el canasto.
        /// </summary>
        public static string[] Steps(SessionStep step, bool calibrating, bool paused, bool inSafeZone, ArmSide affected)
        {
            if (inSafeZone) return new[] { "" };
            if (paused) return new[] { "En pausa" };
            switch (step.kind)
            {
                case StepKind.Preparation: return calibrating ? new[] { Calibration(affected), ThumbUp(affected) } : new[] { "" };
                case StepKind.Entry: return new[] { "Mira cómo aparece el parque" };
                case StepKind.ActivePhase: return new[] { WhichHand(step.stage, affected), Pinch, Drop };
                case StepKind.CalmPhase: return new[] { "Deja el brazo apoyado\ny mira a tu alrededor" };
                case StepKind.Closing: return new[] { "Muy bien. Volvemos a la sala" };
                case StepKind.Finished: return new[] { "Terminamos.\nPuedes quitarte el visor" };
                default: return new[] { "" };
            }
        }

        /// <summary>La calibración mide la mano afectada: se nombra para que extienda la correcta.</summary>
        public static string Calibration(ArmSide affected) =>
            $"Extiende tu mano {(affected == ArmSide.Left ? "izquierda" : "derecha")}\nhacia adelante y mantenla quieta";

        /// <summary>El pulgar arriba de la mano sana da por hecha la calibración.</summary>
        public static string ThumbUp(ArmSide affected) =>
            $"Cuando estés listo, levanta\nel pulgar de la mano {(affected == ArmSide.Left ? "derecha" : "izquierda")}";

        /// <summary>Qué mano mover para recoger flores en cada etapa.</summary>
        public static string WhichHand(int stage, ArmSide affected)
        {
            string affectedName = affected == ArmSide.Left ? "izquierda" : "derecha";
            string healthyName = affected == ArmSide.Left ? "derecha" : "izquierda";
            switch (ArmStageMath.ModeForStage(stage))
            {
                case ArmStageMode.Mirror: return $"Mueve tu mano {healthyName}:\nla {affectedName} del parque te imita";
                case ArmStageMode.Attenuated: return $"Usa tu mano {affectedName}.\nLa del parque se mueve un poco menos";
                default: return $"Usa tu mano {affectedName}\npara tomar las flores";
            }
        }

        /// <summary>Pausa y calibración se muestran mientras duren; lo demás se desvanece solo.</summary>
        static bool IsPersistent(SessionStep step, bool calibrating, bool paused) =>
            paused || (step.kind == StepKind.Preparation && calibrating) || step.kind == StepKind.Finished;

        void Start()
        {
            Build();
            if (flowers == null) flowers = FindAnyObjectByType<FlowerCollection>();
            if (flowers != null)
            {
                flowers.Collected += _ => ShowFeedback(WellDone, 2.5f);
                flowers.Missed += _ => ShowFeedback(WrongBasket, 4f);
            }
        }

        void ShowFeedback(string text, float seconds)
        {
            feedback = text;
            feedbackLeft = seconds;
            sinceLastDrop = 0f;
        }

        void Update()
        {
            var m = orchestrator.Machine;
            float dt = Time.unscaledDeltaTime;
            bool calibrating = calibrator != null && calibrator.Calibrating;
            var affected = calibrator != null && calibrator.arm != null ? calibrator.arm.profile.side : ArmSide.Left;
            var steps = Steps(m.Step, calibrating, m.Paused, m.InSafeZone, affected);
            if (!SameSteps(steps, sequence))
            {
                sequence = steps;
                index = 0;
                shownFor = 0f;
                feedbackLeft = 0f;
                sinceLastDrop = 0f;
            }

            bool active = m.Step.kind == StepKind.ActivePhase && !m.Paused && !m.InSafeZone;
            shownFor += dt;
            sinceLastDrop += dt;
            if (feedbackLeft > 0f) feedbackLeft = active ? feedbackLeft - dt : 0f;
            if (index < sequence.Length - 1 && shownFor >= stepSeconds) { index++; shownFor = 0f; }
            // Si pasa mucho rato sin dejar flores, se repiten los pasos desde el principio.
            if (active && sinceLastDrop >= repeatAfterSeconds) { index = 0; shownFor = 0f; sinceLastDrop = 0f; }

            bool showingFeedback = feedbackLeft > 0f;
            string text = showingFeedback ? feedback : sequence[index];
            if (text != Current)
            {
                Current = text;
                label.text = text;
            }

            bool persistent = IsPersistent(m.Step, calibrating, m.Paused);
            bool visible = text.Length > 0 &&
                (persistent || showingFeedback || index < sequence.Length - 1 || shownFor < showSeconds);
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, dt / fadeSeconds);
        }

        static bool SameSteps(string[] a, string[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        void Build()
        {
            var go = new GameObject("PatientInstructionsCanvas");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.001f;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            ((RectTransform)go.transform).sizeDelta = new Vector2(1100f, 240f);
            group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;

            var bg = new GameObject("Background").AddComponent<Image>();
            bg.transform.SetParent(go.transform, false);
            bg.color = new Color(0.96f, 0.94f, 0.88f, 0.8f);
            Stretch(bg.rectTransform);

            label = new GameObject("Label").AddComponent<Text>();
            label.transform.SetParent(go.transform, false);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 62;
            label.lineSpacing = 1.1f;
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
