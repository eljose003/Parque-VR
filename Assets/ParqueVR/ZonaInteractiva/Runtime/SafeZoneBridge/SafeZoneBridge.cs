using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using ParqueVR.ZonaInteractiva.Transition;
using ParqueVR.ZonaSegura;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParqueVR.ZonaInteractiva.SafeZoneBridge
{
    /// <summary>
    /// Paso gradual entre la zona interactiva y la zona segura (F8, #23), sin editar la zona segura.
    ///
    /// Precarga: al abrir, con la pantalla en crema, carga la zona segura encima y la deja apagada.
    /// Entrada: pausa la sesión, baja el sonido, cubre de crema, guarda la pose del rig, oculta el
    /// parque y enciende la zona segura, que sienta al paciente en su banca con su propio fundido.
    /// Vuelta: si la respiración termina sola, cubre de crema, limpia lo que la zona segura agregó a la
    /// cámara, restaura la pose, la vuelve a precargar apagada y retoma la sesión en el mismo punto.
    /// Si el paciente pulsa Terminar (o el terapeuta usa T), la experiencia termina: tras el crema queda
    /// la sala real por passthrough, sin pasar por el parque.
    /// </summary>
    public class SafeZoneBridge : MonoBehaviour
    {
        public string safeZoneScene = "ZonaSegura_Parque";
        public SessionOrchestrator orchestrator;
        public Transform rig;
        public Camera rigCamera;
        public CreamFader fader;
        public ParkReveal reveal;
        [Tooltip("Lo que se oculta mientras el paciente está en la zona segura (parque, flores, estímulos).")]
        public List<GameObject> hideInSafeZone = new List<GameObject>();
        [Tooltip("Punteros de manos para los botones de la zona segura; solo se encienden ahí.")]
        public List<MetaDwellPointer> pointers = new List<MetaDwellPointer>();
        [Tooltip("Puño mantenido 3 s, uno por mano. Solo cuenta el de la mano sana.")]
        public List<HandHoldGesture> gestures = new List<HandHoldGesture>();
        public VirtualArm arm;

        [Header("Tiempos (s)")]
        public float audioFadeSeconds = 3f;
        public float enterFadeSeconds = 3f;
        public float returnFadeSeconds = 2f;
        public float revealSeconds = 3f;

        public bool Ready { get; private set; }
        public bool Busy { get; private set; }
        public bool InSafeZone { get; private set; }
        /// <summary>Quién pidió la última entrada a la zona segura (se muestra en el PC).</summary>
        public string LastRequest { get; private set; } = "";
        public Scene SafeZone { get; private set; }

        Pose savedRig;
        global::SafeZone.Breathing.BreathingController breathing;
        bool endRequested;
        UnityEngine.UI.Button finishButton;

        IEnumerator Start()
        {
            fader.Attach(rigCamera);
            fader.SetAlpha(1f); // la precarga ocurre con la pantalla cubierta
            foreach (var g in gestures) g.Requested += OnGesture;
            yield return Preload();
            yield return fader.FadeTo(0f, 1.5f);
            Ready = true;
        }

        void OnDestroy()
        {
            foreach (var g in gestures) if (g != null) g.Requested -= OnGesture;
        }

        /// <summary>
        /// El gesto (puño de la mano sana) solo vale con el parque armado y la sesión
        /// corriendo. En la preparación se parece demasiado a la calibración, que pide extender la
        /// mano hacia adelante, y en la entrada o el cierre no hay actividad de la que tomar un respiro.
        /// </summary>
        public static bool GestureAllowed(SessionStep step, bool paused) =>
            !paused && (step.kind == StepKind.ActivePhase || step.kind == StepKind.CalmPhase);

        void Update()
        {
            var m = orchestrator.Machine;
            bool allowed = Ready && !Busy && !InSafeZone && m.Started && GestureAllowed(m.Step, m.Paused);
            foreach (var g in gestures)
            {
                // La mano afectada puede cerrarse sola (rigidez): solo cuenta el puño de la mano sana.
                bool on = allowed && (arm == null || g.side != arm.profile.side);
                if (g != null && g.enabled != on) g.enabled = on;
            }
        }

        void OnGesture(HandHoldGesture gesture) => RequestEnter(gesture.side == ArmSide.Left ? "puño de la mano izquierda" : "puño de la mano derecha");

        /// <summary>Gesto, terapeuta o panel de pruebas: lleva al paciente a la zona segura.</summary>
        public void RequestEnter(string by = "terapeuta")
        {
            var m = orchestrator.Machine;
            if (!Ready || Busy || InSafeZone || !m.Started || m.Finished) return;
            LastRequest = by;
            StartCoroutine(Enter());
        }

        /// <summary>Vuelve a la zona interactiva (o al cierre, si el terapeuta termina la sesión).</summary>
        public void RequestReturn(bool endSession = false)
        {
            if (!InSafeZone || Busy) return;
            endRequested = endSession;
            StartCoroutine(Return());
        }

        IEnumerator Preload()
        {
            SafeZone = SceneManager.GetSceneByName(safeZoneScene);
            if (!SafeZone.isLoaded)
            {
                // sceneLoaded llega antes de Start: se apaga ahí, así la zona segura no alcanza a
                // sentar al paciente ni a poner su fundido en la cámara durante la precarga.
                SceneManager.sceneLoaded += SwitchOffOnLoad;
                var op = SceneManager.LoadSceneAsync(safeZoneScene, LoadSceneMode.Additive);
                if (op == null)
                {
                    SceneManager.sceneLoaded -= SwitchOffOnLoad;
                    Debug.LogError($"[Parque VR] No se pudo precargar «{safeZoneScene}».", this);
                    yield break;
                }
                while (!op.isDone) yield return null;
                SceneManager.sceneLoaded -= SwitchOffOnLoad;
                SafeZone = SceneManager.GetSceneByName(safeZoneScene);
            }
            // Apagada: su luz, su interfaz y su lógica de inicio esperan a que se pida.
            foreach (var root in SafeZone.GetRootGameObjects()) root.SetActive(false);
            breathing = null;
        }

        void SwitchOffOnLoad(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != safeZoneScene) return;
            foreach (var root in scene.GetRootGameObjects()) root.SetActive(false);
        }

        IEnumerator Enter()
        {
            Busy = true;
            orchestrator.Machine.EnterSafeZone(); // congela estímulos, flores y reloj

            StartCoroutine(FadeAudio(1f, 0f, audioFadeSeconds));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return fader.FadeTo(1f, enterFadeSeconds);

            // Con la pantalla cubierta: guarda la pose y cambia de mundo.
            savedRig = new Pose(rig.position, rig.rotation);
            if (reveal != null) reveal.enabled = false;
            foreach (var go in hideInSafeZone) if (go != null) go.SetActive(false);
            foreach (var root in SafeZone.GetRootGameObjects()) root.SetActive(true);
            SafeZoneUiAdapter.Apply(SafeZone);
            SceneManager.SetActiveScene(SafeZone);
            rigCamera.clearFlags = CameraClearFlags.Skybox;

            breathing = FindInScene<global::SafeZone.Breathing.BreathingController>(SafeZone);
            if (breathing != null)
            {
                breathing.onExerciseCompleted.AddListener(OnBreathingCompleted);
                breathing.onExerciseStopped.AddListener(OnFinishPressed); // tecla F de la zona segura
            }
            // Terminar se escucha en el botón: la zona segura solo avisa «detenido» si la respiración
            // ya había empezado, y el paciente debe poder salir igual.
            finishButton = SafeZone.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                .FirstOrDefault(b => b.name == "Button_Finish" && b.transform.parent.name == "ControlCanvas_Paciente");
            if (finishButton != null) finishButton.onClick.AddListener(OnFinishPressed);
            foreach (var p in pointers) p.enabled = true;

            // La zona segura pone su propio crema al iniciar; recién entonces se apaga el nuestro.
            yield return null;
            yield return null;
            fader.SetAlpha(0f);
            AudioListener.volume = 1f;
            SafeZoneUiAdapter.StartBreathing(SafeZone); // el paciente solo pausa o termina
            InSafeZone = true;
            Busy = false;
        }

        // La respiración terminó sola: vuelve al parque y la sesión sigue.
        void OnBreathingCompleted() => RequestReturn();

        // Terminar: la experiencia termina y el paciente vuelve a la sala real.
        void OnFinishPressed() => RequestReturn(endSession: true);

        IEnumerator Return()
        {
            Busy = true;
            yield return fader.FadeTo(1f, returnFadeSeconds);

            if (breathing != null)
            {
                breathing.onExerciseCompleted.RemoveListener(OnBreathingCompleted);
                breathing.onExerciseStopped.RemoveListener(OnFinishPressed);
            }
            if (finishButton != null) finishButton.onClick.RemoveListener(OnFinishPressed);
            foreach (var p in pointers) p.enabled = false;
            CleanCamera();
            rig.SetPositionAndRotation(savedRig.position, savedRig.rotation);

            // La zona segura sienta al paciente solo la primera vez que se enciende: se recarga apagada.
            var unload = SceneManager.UnloadSceneAsync(SafeZone);
            while (unload != null && !unload.isDone) yield return null;
            SceneManager.SetActiveScene(gameObject.scene);
            foreach (var go in hideInSafeZone) if (go != null) go.SetActive(true);
            if (reveal != null) reveal.enabled = true;
            yield return Preload();

            InSafeZone = false;
            var m = orchestrator.Machine;
            // Terminar: tras el crema se ve el parque y el cierre lo desarma de a poco hasta la sala real,
            // como la entrada pero al revés.
            if (endRequested) m.EndFromSafeZone();
            else m.ExitSafeZone(); // misma fase, escalera un nivel abajo y unos segundos de calma

            AudioListener.volume = 0f;
            StartCoroutine(FadeAudio(0f, 1f, audioFadeSeconds));
            yield return fader.FadeTo(0f, revealSeconds);
            Busy = false;
        }

        /// <summary>Quita de la cámara lo que la zona segura agrega al entrar (su fundido y su mirada).</summary>
        void CleanCamera()
        {
            foreach (var c in rigCamera.GetComponents<MonoBehaviour>())
            {
                string ns = c.GetType().Namespace ?? "";
                if (ns.StartsWith("SafeZone")) Destroy(c);
            }
            var sphere = rigCamera.transform.Find("FadeSphere");
            if (sphere != null) Destroy(sphere.gameObject);
        }

        static T FindInScene<T>(Scene scene, string name) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault(c => c.name == name);

        static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();

        static IEnumerator FadeAudio(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                AudioListener.volume = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            AudioListener.volume = to;
        }
    }
}
