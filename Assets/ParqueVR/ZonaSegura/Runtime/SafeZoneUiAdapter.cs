using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParqueVR.ZonaSegura
{
    /// <summary>
    /// Ajustes de la interfaz de la zona segura, hechos al cargarla y sin editar sus archivos.
    /// - Oculta el botón «Reiniciar ciclo» y centra los dos botones que quedan.
    /// - En un computador (por ejemplo, con el visor conectado por Link), el panel de opciones pasa a
    ///   la pantalla del PC: Unity no dibuja los paneles superpuestos a la pantalla en el visor, así que
    ///   lo maneja el terapeuta con el ratón y el paciente no lo ve. En el Quest sin PC, el panel queda
    ///   dentro del visor para que el paciente pueda usarlo con la mirada o las manos.
    /// </summary>
    public static class SafeZoneUiAdapter
    {
        public static bool ControlsOnDesktop => !Application.isMobilePlatform;

        public static void Apply(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var rt in root.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rt.name != "ControlCanvas") continue;
                    HideRestart(rt);
                    if (ControlsOnDesktop) MoveToDesktop(rt.GetComponent<Canvas>());
                }
            }
        }

        static void HideRestart(RectTransform panel)
        {
            var restart = panel.Find("Button_RestartCycle") ?? panel.Find("DesktopFrame/Button_RestartCycle");
            var start = panel.Find("Button_StartPause") as RectTransform;
            var finish = panel.Find("Button_Finish") as RectTransform;
            if (restart == null || !restart.gameObject.activeSelf) return;
            restart.gameObject.SetActive(false);
            if (start == null || finish == null) return;

            // Centra «Comenzar» y «Terminar» como grupo, con 30 px entre ellos.
            const float gap = 30f;
            float total = start.sizeDelta.x + gap + finish.sizeDelta.x;
            float left = -total * 0.5f;
            start.anchoredPosition = new Vector2(left + start.sizeDelta.x * 0.5f, start.anchoredPosition.y);
            finish.anchoredPosition = new Vector2(left + start.sizeDelta.x + gap + finish.sizeDelta.x * 0.5f, finish.anchoredPosition.y);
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
            var children = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in root) if (child != frame) children.Add(child);
            foreach (var child in children) child.SetParent(frame, false);

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0f);
            frame.localScale = Vector3.one * 0.5f;
            frame.localRotation = Quaternion.identity;
            frame.anchoredPosition = new Vector2(0f, 20f);
        }
    }
}
