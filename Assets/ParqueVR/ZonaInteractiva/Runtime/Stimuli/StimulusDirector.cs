using System.Collections.Generic;
using System.Linq;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Stimuli
{
    /// <summary>
    /// Estímulos de la fase tranquila (#10), según el nivel de la escalera (diseno-sesion.md):
    ///   0: una hoja cada ~4 s, a más de 2 m.
    ///   1: hojas y semillas cada ~3,5 s, entre 0,5 y 1 m.
    ///   2: además, un elemento se posa sobre el brazo cada ~8 s y se queda 4 s.
    ///   3: además, ráfaga de 3 a 5 elementos sobre el brazo cada ~16 s y el pájaro en la rama.
    ///   4: además, la mariposa se posa sobre el brazo entre 5 y 10 s, hasta dos veces por fase.
    /// Nada aparece de golpe en el campo de visión: todo entra desde arriba o desde los lados.
    /// Lo que va al brazo pasa antes frente al paciente, para que lo vea venir.
    /// Si el brazo se mueve de golpe, lo que está posado se suelta.
    /// </summary>
    public class StimulusDirector : MonoBehaviour, IPausable
    {
        public SessionOrchestrator orchestrator;
        public VirtualArm arm;
        public Transform patientAnchor;
        [Tooltip("Punto de la rama baja del árbol cercano, donde se posa el pájaro.")]
        public Transform branchPoint;

        [Header("Materiales")]
        public Material leafGreen, leafYellow, seed, birdBody, birdWing, butterflyWing;

        [Header("Ritmo (s)")]
        public float farLeafEvery = 4f;
        public float nearEvery = 3.5f;
        public float landEvery = 8f;
        public float landStay = 4f;
        public float burstEvery = 16f;
        [Tooltip("Visitas de la mariposa por fase tranquila en el nivel 4, separadas por al menos 25 s.")]
        public int butterflyVisitsPerPhase = 2;
        [Tooltip("Velocidad de la muñeca (m/s) desde la que se sueltan los elementos posados.")]
        public float releaseSpeed = 1f;

        public bool Paused { get; private set; }
        public int Level => orchestrator.Machine.Level;
        public int ActiveElements => elements.Count(e => e.Busy);
        public int RestingOnArm => elements.Count(e => e.State == FallingElement.Phase.Resting || e.State == FallingElement.Phase.Approaching);
        public Bird Bird { get; private set; }
        public Butterfly Butterfly { get; private set; }
        public WindAudio Wind { get; private set; }

        readonly List<FallingElement> elements = new List<FallingElement>();
        readonly System.Random rng = new System.Random(17);
        float farTimer, nearTimer, landTimer, burstTimer, butterflyTimer;
        int butterflyVisits;
        SessionStep lastStep;

        void Awake()
        {
            for (int i = 0; i < 32; i++)
            {
                var kind = i % 3 == 2 ? ElementKind.Seed : ElementKind.Leaf;
                var go = new GameObject(kind == ElementKind.Seed ? "Seed" : "Leaf");
                go.transform.SetParent(transform, false);
                Material mat = kind == ElementKind.Seed ? seed : (i % 2 == 0 ? leafGreen : leafYellow);
                StimulusMeshes.Part(go.transform, "Mesh", kind == ElementKind.Seed ? StimulusMeshes.Seed : StimulusMeshes.Leaf, mat, Vector3.zero);
                var e = go.AddComponent<FallingElement>();
                e.kind = kind;
                go.SetActive(false);
                elements.Add(e);
            }
            Bird = Bird.Create(transform, birdBody, birdWing);
            Bird.BranchShaken += ShakeBranch;
            Butterfly = Butterfly.Create(transform, butterflyWing, birdBody);
            Wind = gameObject.AddComponent<WindAudio>();
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            foreach (var e in elements) e.Paused = paused;
            Bird.Paused = paused;
            Butterfly.Paused = paused;
            Wind.SetRunning(!paused && orchestrator.Machine.StimuliActive);
        }

        void Update()
        {
            var m = orchestrator.Machine;
            if (!m.Step.Equals(lastStep)) OnStepChanged(m.Step);
            if (Paused) return;

            float dt = Time.unscaledDeltaTime;
            Wind.SetRunning(m.StimuliActive);
            if (arm != null && arm.WristSpeed > releaseSpeed) ReleaseFromArm();
            WatchBird(dt);
            if (!m.StimuliActive) return;

            int level = m.Level;
            farTimer += dt; nearTimer += dt; landTimer += dt; burstTimer += dt; butterflyTimer += dt;

            if (level == 0 && farTimer >= farLeafEvery) { farTimer = 0f; FallAround(2.5f, 5f, ElementKind.Leaf); }
            if (level >= 1 && nearTimer >= nearEvery * (level >= 2 ? 1.3f : 1f))
            {
                nearTimer = 0f;
                FallAround(0.5f, 1f, rng.Next(3) == 0 ? ElementKind.Seed : ElementKind.Leaf);
            }
            if ((level == 2 || level == 4) && landTimer >= landEvery) { landTimer = 0f; LandOnArm(1); }
            if (level == 3)
            {
                if (burstTimer >= burstEvery - 2f && Wind.Gust01 <= 0f) Wind.Gust(); // el viento avisa antes
                if (burstTimer >= burstEvery) { burstTimer = 0f; LandOnArm(3 + rng.Next(3)); }
                if (Bird.State == Bird.Phase.Away && branchPoint != null)
                    Bird.Arrive(branchPoint.position, branchPoint.position + new Vector3(-14f, 6f, 10f));
            }
            bool butterflyDue = butterflyVisits == 0 ? butterflyTimer >= 6f : butterflyTimer >= 25f;
            if (level == 4 && butterflyVisits < butterflyVisitsPerPhase && butterflyDue && Butterfly.State == Butterfly.Phase.Away)
            {
                var anchor = FreeAnchor();
                var cam = Camera.main;
                if (anchor != null && cam != null)
                {
                    Butterfly.Visit(cam.transform.position, cam.transform.forward, anchor, 5f + (float)rng.NextDouble() * 5f);
                    butterflyVisits++;
                    butterflyTimer = 0f;
                }
            }
        }

        void OnStepChanged(SessionStep step)
        {
            lastStep = step;
            farTimer = nearTimer = landTimer = burstTimer = butterflyTimer = 0f;
            butterflyVisits = 0;
            if (step.kind != StepKind.CalmPhase)
            {
                // Fuera de la fase tranquila: lo posado cae con calma y las criaturas se van.
                ReleaseFromArm();
                Butterfly.Leave();
                if (Bird.State == Bird.Phase.Perched) Bird.Leave();
            }
        }

        /// <summary>Atajo de pruebas: fuerza una ráfaga sobre el brazo.</summary>
        public void ForceLand(int count) => LandOnArm(count);

        void FallAround(float minR, float maxR, ElementKind kind)
        {
            var e = Free(kind);
            if (e == null) return;
            Vector3 c = patientAnchor != null ? patientAnchor.position : Vector3.zero;
            float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float r = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
            e.Fall(c + new Vector3(Mathf.Sin(a) * r, 2.8f, Mathf.Cos(a) * r), c.y, rng);
        }

        void LandOnArm(int count)
        {
            var cam = Camera.main;
            if (arm == null || cam == null) return;
            Vector3 c = patientAnchor != null ? patientAnchor.position : Vector3.zero;
            Vector3 head = cam.transform.position;
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            for (int i = 0; i < count; i++)
            {
                var anchor = FreeAnchor();
                var e = Free(rng.Next(3) == 0 ? ElementKind.Seed : ElementKind.Leaf);
                if (anchor == null || e == null) return;
                // Pasa frente al paciente, a ~1 m y a la altura de los ojos, para que la vea venir.
                // Entra desde arriba (fuera de la vista), nunca de frente a la cara.
                Vector3 view = head + fwd * (0.9f + (float)rng.NextDouble() * 0.3f)
                               + right * (((float)rng.NextDouble() - 0.5f) * 0.7f) + Vector3.down * 0.05f;
                Vector3 start = view + Vector3.up * 1.3f;
                e.LandOn(anchor, start, view, landStay, c.y, rng, i * 0.8f);
            }
        }

        Transform FreeAnchor()
        {
            var used = new HashSet<Transform>(elements.Where(e => e.Anchor != null).Select(e => e.Anchor));
            if (Butterfly.Anchor != null) used.Add(Butterfly.Anchor);
            var free = arm.supportPoints.Where(p => p != null && !used.Contains(p)).ToList();
            return free.Count == 0 ? null : free[rng.Next(free.Count)];
        }

        FallingElement Free(ElementKind kind) =>
            elements.FirstOrDefault(e => !e.Busy && e.kind == kind) ?? elements.FirstOrDefault(e => !e.Busy);

        public void ReleaseFromArm()
        {
            foreach (var e in elements) e.Release();
            if (Butterfly.State == Butterfly.Phase.Landing || Butterfly.State == Butterfly.Phase.Resting) Butterfly.Leave();
        }

        void WatchBird(float dt)
        {
            var cam = Camera.main;
            if (cam == null || arm == null) return;
            Vector3 l = arm.leftHand != null ? arm.leftHand.transform.position : Vector3.one * 999f;
            Vector3 r = arm.rightHand != null ? arm.rightHand.transform.position : Vector3.one * 999f;
            Bird.Watch(cam.transform, l, r, dt);
        }

        // El pájaro se va y la rama suelta unas hojas sobre el paciente.
        void ShakeBranch()
        {
            if (branchPoint == null) return;
            for (int i = 0; i < 4; i++)
            {
                var e = Free(ElementKind.Leaf);
                if (e == null) return;
                Vector3 jitter = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f);
                e.Fall(branchPoint.position + jitter, patientAnchor != null ? patientAnchor.position.y : 0f, rng);
            }
        }
    }
}
