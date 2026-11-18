using ParqueVR.ZonaInteractiva.Arm;
using UnityEngine;
using UnityEngine.UI;

namespace ParqueVR.ZonaInteractiva.Session
{
    /// <summary>
    /// Instrucciones para el paciente: una sola frase simple, al centro de la vista, según el momento
    /// de la sesión. Aparece con un fundido y se desvanece a los pocos segundos para no estorbar.
    /// La información completa (fase, tiempos, nivel) va solo en la pantalla del PC.
    /// </summary>
    public class PatientInstructions : MonoBehaviour
    {
        public SessionOrchestrator orchestrator;
        public ArmCalibrator calibrator;
        [Tooltip("Posición frente al paciente sentado (m): al centro, un poco bajo la línea de los ojos.")]
        public Vector3 position = new Vector3(0f, 1.0f, 1.5f);
        public float showSeconds = 7f;
        public float fadeSeconds = 0.6f;

        public string Current { get; private set; } = "";
        public float Alpha => group != null ? group.alpha : 0f;

        CanvasGroup group;
        Text label;
        float shownFor;
        bool persistent;

        /// <summary>La frase para el paciente en cada momento. Vacía = no mostrar nada.</summary>
        public static string Message(SessionStep step, bool calibrating, bool paused, bool inSafeZone)
        {
            if (inSafeZone) return "";
            if (paused) return "En pausa";
            switch (step.kind)
            {
                case StepKind.Preparation: return calibrating ? "Extiende tu mano hacia adelante\ny mantenla quieta" : "";
                case StepKind.Entry: return "Mira cómo aparece el parque";
                case StepKind.ActivePhase: return "Toma las flores y déjalas\nen el canasto de su color";
                case StepKind.CalmPhase: return "Deja el brazo apoyado\ny mira a tu alrededor";
                case StepKind.Closing: return "Muy bien. Volvemos a la sala";
                case StepKind.Finished: return "Terminamos.\nPuedes quitarte el visor";
                default: return "";
            }
        }

        /// <summary>Pausa y calibración se muestran mientras duren; lo demás se desvanece solo.</summary>
        static bool IsPersistent(SessionStep step, bool calibrating, bool paused) =>
            paused || (step.kind == StepKind.Preparation && calibrating) || step.kind == StepKind.Finished;

        void Start() => Build();

        void Update()
        {
            var m = orchestrator.Machine;
            bool calibrating = calibrator != null && calibrator.Calibrating;
            string text = Message(m.Step, calibrating, m.Paused, m.InSafeZone);
            if (text != Current)
            {
                Current = text;
                label.text = text;
                shownFor = 0f;
            }
            persistent = IsPersistent(m.Step, calibrating, m.Paused);
            shownFor += Time.unscaledDeltaTime;

            bool visible = text.Length > 0 && (persistent || shownFor < showSeconds);
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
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
            ((RectTransform)go.transform).sizeDelta = new Vector2(820f, 190f);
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
            label.fontSize = 56;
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
