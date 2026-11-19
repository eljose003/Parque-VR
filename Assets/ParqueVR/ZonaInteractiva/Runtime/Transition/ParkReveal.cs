using System.Collections.Generic;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Transition
{
    /// <summary>
    /// Paso de la sala real al parque y vuelta (#7). La sesión parte en passthrough; durante la
    /// entrada el pasto crece en círculo desde el paciente y cada objeto aparece al ser alcanzado;
    /// al final aparece el cielo. En el cierre ocurre lo inverso. La cámara no se mueve.
    ///
    /// El progreso sale del reloj de la sesión, así que se pausa con ella y en la zona segura.
    /// </summary>
    public class ParkReveal : MonoBehaviour
    {
        public SessionOrchestrator orchestrator;
        public OVRPassthroughLayer passthrough;
        public Camera rigCamera;
        public Transform patientAnchor;
        [Tooltip("Raíces cuyos objetos aparecen al ser alcanzados por el círculo.")]
        public List<Transform> revealRoots = new List<Transform>();
        public Transform ground;
        public Renderer skyDome;
        public float maxRadius = 45f;
        [Tooltip("Segundos en que un objeto pasa de oculto a su tamaño al ser alcanzado.")]
        public float popSeconds = 0.9f;
        [Tooltip("Tiempo mínimo para pasar de la sala al parque completo o al revés, aunque la sesión salte de paso.")]
        public float minTransitionSeconds = 4f;

        public float Progress { get; private set; } = -1f;
        public bool ShowingRoom => Progress < 1f;

        struct Item { public Transform t; public Vector3 scale; public float distance; public float k; }
        readonly List<Item> items = new List<Item>();
        CameraClearFlags parkClear;
        Color parkBackground;
        Material skyMaterial;

        void Awake()
        {
            parkClear = rigCamera.clearFlags;
            parkBackground = rigCamera.backgroundColor;
            if (skyDome != null) skyMaterial = skyDome.material; // instancia propia para su opacidad
            Vector3 origin = patientAnchor != null ? patientAnchor.position : Vector3.zero;
            foreach (var root in revealRoots)
                Collect(root, origin);
        }

        // Cada hijo directo de una raíz (árbol, banca, jardinera, canasto) aparece como unidad.
        // Las flores las maneja la recolección (F4) y no se incluyen.
        void Collect(Transform root, Vector3 origin)
        {
            foreach (Transform child in root)
            {
                // Las flores que se recolectan (F4) las maneja la recolección; las decorativas sí se revelan.
                if (child.GetComponent<Flowers.Flower>() != null || child.GetComponentInChildren<Renderer>(true) == null) continue;
                Vector3 d = child.position - origin;
                items.Add(new Item { t = child, scale = child.localScale, distance = new Vector2(d.x, d.z).magnitude });
            }
        }

        void Update() => Apply(Time.unscaledDeltaTime);

        public void Apply(float dt)
        {
            var m = orchestrator.Machine;
            float p = m.Started ? RevealMath.Progress(m.Step, m.StepElapsed, m.StepDuration) : 0f;
            // Si la sesión salta de paso (atajos del terapeuta), el parque no aparece ni desaparece de golpe.
            if (Progress >= 0f && minTransitionSeconds > 0f) p = Mathf.MoveTowards(Progress, p, dt / minTransitionSeconds);
            SetProgress(p, dt);
        }

        public void SetProgress(float p, float dt)
        {
            Progress = p;
            float radius = RevealMath.Radius(p, maxRadius);
            bool room = p < 1f;

            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.t == null) continue;
                float target = p >= 1f || (p > 0f && it.distance <= radius) ? 1f : 0f;
                it.k = Mathf.MoveTowards(it.k, target, popSeconds > 0f ? dt / popSeconds : 1f);
                it.t.localScale = it.scale * Mathf.SmoothStep(0f, 1f, it.k);
                it.t.gameObject.SetActive(it.k > 0.001f);
                items[i] = it;
            }

            if (ground != null)
            {
                float r = p <= 0f ? 0f : p >= 1f ? maxRadius : radius;
                ground.localScale = new Vector3(r, 1f, r);
                ground.gameObject.SetActive(r > 0.01f);
            }

            // El cielo: una cúpula que se funde sobre la sala mientras dura el paso; en el parque, el skybox.
            float sky = RevealMath.SkyAlpha(p);
            if (skyDome != null)
            {
                skyDome.gameObject.SetActive(room && sky > 0.001f);
                if (skyMaterial != null) { var c = skyMaterial.color; c.a = sky; skyMaterial.color = c; }
            }

            if (passthrough != null) passthrough.hidden = !room;
            rigCamera.clearFlags = room ? CameraClearFlags.SolidColor : parkClear;
            rigCamera.backgroundColor = room ? new Color(0f, 0f, 0f, 0f) : parkBackground;
        }

        public float ItemVisibility(Transform t)
        {
            foreach (var it in items) if (it.t == t) return it.k;
            return -1f;
        }
    }
}
