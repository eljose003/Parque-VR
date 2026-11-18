using System.Collections.Generic;
using System.Linq;
using SafeZone.Breathing;
using SafeZone.Interaction;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ParqueVR.ZonaSegura
{
    /// <summary>
    /// Ajustes de la interfaz de la zona segura, hechos al cargarla y sin editar sus archivos.
    ///
    /// Paciente (en el visor): la respiración empieza sola y el panel muestra solo «Pausar/Continuar»
    /// y «Terminar», centrados. Se ocultan «Reiniciar ciclo» y los modos esfera/parque/ambos.
    ///
    /// Terapeuta (en un computador, por ejemplo con Link): además aparece en la pantalla del PC una
    /// copia del panel con todas las opciones (menos «Reiniciar ciclo»), conectada a los botones
    /// originales. Unity no dibuja ese panel en el visor, así que el paciente no lo ve.
    /// </summary>
    public static class SafeZoneUiAdapter
    {
        public static bool ControlsOnDesktop => !Application.isMobilePlatform;

        static readonly string[] Modes = { "Mode_Sphere", "Mode_Park", "Mode_Both" };

        public static void Apply(Scene scene)
        {
            var panel = Find<RectTransform>(scene, "ControlCanvas");
            if (panel == null || panel.Find("Button_Finish") == null) return; // ya adaptado o sin panel

            if (ControlsOnDesktop) CreateTherapistCopy(panel);
            SimplifyForPatient(panel);
        }

        /// <summary>La respiración empieza sola: el paciente solo necesita pausar o terminar.</summary>
        public static void StartBreathing(Scene scene)
        {
            var controller = Find<BreathingController>(scene, null);
            if (controller != null && controller.State == ExerciseState.Idle) controller.StartExercise();
        }

        static void SimplifyForPatient(RectTransform panel)
        {
            var start = (RectTransform)panel.Find("Button_StartPause");
            var finish = (RectTransform)panel.Find("Button_Finish");
            foreach (var name in Modes.Append("Button_RestartCycle"))
                panel.Find(name)?.gameObject.SetActive(false);
            if (start == null || finish == null) return;

            CenterPair(start, finish, 0f);
            var background = panel.Find("Panel") as RectTransform;
            if (background != null)
            {
                background.sizeDelta = new Vector2(start.sizeDelta.x + 30f + finish.sizeDelta.x + 80f, start.sizeDelta.y + 70f);
                background.anchoredPosition = Vector2.zero;
            }
            panel.name = "ControlCanvas_Paciente";
        }

        static void CreateTherapistCopy(RectTransform original)
        {
            var copyGo = Object.Instantiate(original.gameObject, original.parent);
            copyGo.name = "ControlCanvas_Terapeuta";
            var copy = (RectTransform)copyGo.transform;

            // La copia se maneja con el ratón: sin selección por mirada.
            foreach (var dwell in copyGo.GetComponentsInChildren<DwellTarget>(true)) Object.Destroy(dwell);

            // Los botones originales están conectados por código; la copia los invoca.
            foreach (var name in Modes.Append("Button_StartPause").Append("Button_Finish"))
            {
                var from = copy.Find(name)?.GetComponent<Button>();
                var to = original.Find(name)?.GetComponent<Button>();
                if (from != null && to != null) from.onClick.AddListener(to.onClick.Invoke);
            }
            copy.Find("Button_RestartCycle")?.gameObject.SetActive(false);
            var start = (RectTransform)copy.Find("Button_StartPause");
            var finish = (RectTransform)copy.Find("Button_Finish");
            if (start != null && finish != null) CenterPair(start, finish, start.anchoredPosition.y);

            // El texto del botón principal (Comenzar / Pausar / Continuar) sigue al original.
            var mirror = copyGo.AddComponent<TextMirror>();
            mirror.source = original.Find("Button_StartPause")?.GetComponentInChildren<Text>(true);
            mirror.target = start != null ? start.GetComponentInChildren<Text>(true) : null;

            MoveToDesktop(copyGo.GetComponent<Canvas>());
        }

        /// <summary>Centra «Comenzar/Pausar» y «Terminar» como grupo, con 30 px entre ellos.</summary>
        static void CenterPair(RectTransform start, RectTransform finish, float y)
        {
            const float gap = 30f;
            float left = -(start.sizeDelta.x + gap + finish.sizeDelta.x) * 0.5f;
            start.anchoredPosition = new Vector2(left + start.sizeDelta.x * 0.5f, y);
            finish.anchoredPosition = new Vector2(left + start.sizeDelta.x + gap + finish.sizeDelta.x * 0.5f, y);
        }

        static void MoveToDesktop(Canvas canvas)
        {
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return;
            var root = (RectTransform)canvas.transform;
            Vector2 size = root.sizeDelta;

            // Un lienzo de pantalla siempre ocupa toda la pantalla: el contenido pasa a un marco propio
            // del tamaño original, abajo al centro y a la mitad de tamaño.
            var frame = new GameObject("DesktopFrame", typeof(RectTransform)).GetComponent<RectTransform>();
            frame.SetParent(root, false);
            frame.sizeDelta = size;
            var children = new List<Transform>();
            foreach (Transform child in root) if (child != frame) children.Add(child);
            foreach (var child in children) child.SetParent(frame, false);

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0f);
            frame.localScale = Vector3.one * 0.5f;
            frame.localRotation = Quaternion.identity;
            frame.anchoredPosition = new Vector2(0f, 20f);
        }

        static T Find<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true))
                .FirstOrDefault(c => name == null || c.name == name);
    }

    /// <summary>Copia el texto de una etiqueta en otra (el botón principal de la copia del terapeuta).</summary>
    public class TextMirror : MonoBehaviour
    {
        public Text source;
        public Text target;

        void LateUpdate()
        {
            if (source != null && target != null && target.text != source.text) target.text = source.text;
        }
    }
}
