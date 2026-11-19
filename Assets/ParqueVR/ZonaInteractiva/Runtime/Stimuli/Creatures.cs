using System;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Stimuli
{
    /// <summary>
    /// Pájaro low-poly (F7d): llega volando a la rama baja del árbol cercano. Si el paciente lo mira
    /// un rato o acerca la mano, se va volando y la rama suelta hojas. Modelo provisorio hasta decidir
    /// la compra del pájaro del catálogo.
    /// </summary>
    public class Bird : MonoBehaviour
    {
        public enum Phase { Away, Arriving, Perched, Leaving }
        public Phase State { get; private set; } = Phase.Away;
        public bool Paused { get; set; }
        public event Action BranchShaken;

        public float lookSeconds = 1.5f;
        public float lookAngle = 12f;
        public float handDistance = 0.4f;

        Transform leftWing, rightWing;
        Vector3 from, to;
        float t, lookedFor, flap;

        public static Bird Create(Transform parent, Material body, Material wingMat)
        {
            var go = new GameObject("Bird");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Bird>();
            StimulusMeshes.Part(go.transform, "Body", StimulusMeshes.BirdBody, body, Vector3.zero);
            b.leftWing = StimulusMeshes.Part(go.transform, "WingL", StimulusMeshes.Wing, wingMat, new Vector3(-0.01f, 0.01f, 0f)).transform;
            b.leftWing.localScale = new Vector3(-1f, 1f, 1f);
            b.rightWing = StimulusMeshes.Part(go.transform, "WingR", StimulusMeshes.Wing, wingMat, new Vector3(0.01f, 0.01f, 0f)).transform;
            go.SetActive(false);
            return b;
        }

        public void Arrive(Vector3 branch, Vector3 farAway)
        {
            if (State != Phase.Away) return;
            gameObject.SetActive(true);
            from = farAway; to = branch; t = 0f; lookedFor = 0f;
            transform.position = from;
            State = Phase.Arriving;
        }

        public void Leave()
        {
            if (State != Phase.Perched && State != Phase.Arriving) return;
            from = transform.position;
            to = from + (from - Camera.main.transform.position).normalized * 12f + Vector3.up * 6f; // se aleja del paciente
            t = 0f;
            State = Phase.Leaving;
            BranchShaken?.Invoke();
        }

        /// <summary>Revisa si el paciente lo mira o le acerca la mano.</summary>
        public void Watch(Transform head, Vector3 leftHand, Vector3 rightHand, float dt)
        {
            if (State != Phase.Perched || Paused) return;
            Vector3 toBird = transform.position - head.position;
            bool looking = Vector3.Angle(head.forward, toBird) < lookAngle;
            lookedFor = looking ? lookedFor + dt : 0f;
            bool hand = Vector3.Distance(leftHand, transform.position) < handDistance || Vector3.Distance(rightHand, transform.position) < handDistance;
            if (lookedFor >= lookSeconds || hand) Leave();
        }

        void Update()
        {
            if (Paused || State == Phase.Away) return;
            float dt = Time.unscaledDeltaTime;
            bool flying = State == Phase.Arriving || State == Phase.Leaving;
            flap += dt * (flying ? 14f : 0f);
            float angle = flying ? Mathf.Sin(flap) * 45f : 5f;
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -angle);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, angle);
            if (!flying) return;

            float seconds = State == Phase.Arriving ? 5f : 3f;
            t += dt / seconds;
            float k = Mathf.SmoothStep(0f, 1f, t);
            Vector3 pos = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
            Vector3 dir = pos - transform.position;
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, Vector3.up).normalized + Vector3.up * 0.1f);
            transform.position = pos;
            if (t < 1f) return;
            if (State == Phase.Arriving) State = Phase.Perched;
            else { State = Phase.Away; gameObject.SetActive(false); }
        }
    }

    /// <summary>
    /// Mariposa low-poly (F7e): entra por un costado, revolotea unos segundos frente al paciente
    /// (donde se ve) y se posa sobre el brazo entre 5 y 10 s. Si el brazo se mueve de golpe, se levanta.
    /// </summary>
    public class Butterfly : MonoBehaviour
    {
        public enum Phase { Away, Circling, Landing, Resting, Leaving }
        public Phase State { get; private set; } = Phase.Away;
        public bool Paused { get; set; }
        public Transform Anchor { get; private set; }

        Transform leftWing, rightWing;
        Vector3 front, right, entry, from;
        float t, stay, flap;
        const float EnterSeconds = 2.5f, CircleSeconds = 8f, LandSeconds = 3f, LeaveSeconds = 3f;

        public static Butterfly Create(Transform parent, Material wingMat, Material body)
        {
            var go = new GameObject("Butterfly");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Butterfly>();
            StimulusMeshes.Part(go.transform, "Body", StimulusMeshes.Seed, body, Vector3.zero).transform.localScale = new Vector3(0.4f, 1f, 2.5f);
            b.leftWing = StimulusMeshes.Part(go.transform, "WingL", StimulusMeshes.ButterflyWing, wingMat, Vector3.zero).transform;
            b.leftWing.localScale = new Vector3(-1f, 1f, 1f);
            b.rightWing = StimulusMeshes.Part(go.transform, "WingR", StimulusMeshes.ButterflyWing, wingMat, Vector3.zero).transform;
            go.SetActive(false);
            return b;
        }

        /// <param name="forward">Hacia dónde mira el paciente (se aplana): ahí revolotea.</param>
        public void Visit(Vector3 patientHead, Vector3 forward, Transform anchor, float seconds)
        {
            if (State != Phase.Away) return;
            gameObject.SetActive(true);
            Vector3 fwd = Vector3.ProjectOnPlane(forward, Vector3.up);
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
            right = Vector3.Cross(Vector3.up, fwd);
            // Revolotea a unos 80 cm, un poco bajo la línea de los ojos, donde se ve sin girar la cabeza.
            front = patientHead + fwd * 0.8f + Vector3.down * 0.2f;
            // Entra por un costado, desde fuera de la vista, nunca de frente a la cara.
            entry = patientHead + right * (UnityEngine.Random.value < 0.5f ? -1.4f : 1.4f) + fwd * 0.5f + Vector3.up * 0.2f;
            transform.position = entry;
            Anchor = anchor;
            stay = seconds;
            t = -EnterSeconds / CircleSeconds;
            State = Phase.Circling;
        }

        /// <summary>Figura de ocho frente al paciente: 35 cm a cada lado, con subidas y bajadas suaves.</summary>
        public static Vector3 Hover(Vector3 front, Vector3 right, float t)
        {
            float w = t * Mathf.PI * 2f * 1.5f; // un ocho y medio durante la ronda
            Vector3 fwd = Vector3.Cross(right, Vector3.up);
            return front + right * Mathf.Sin(w) * 0.35f + Vector3.up * Mathf.Sin(w * 2f) * 0.1f + fwd * Mathf.Cos(w) * 0.12f;
        }

        public void Leave()
        {
            if (State == Phase.Away || State == Phase.Leaving) return;
            from = transform.position;
            t = 0f;
            State = Phase.Leaving;
        }

        void Update()
        {
            if (Paused || State == Phase.Away) return;
            float dt = Time.unscaledDeltaTime;
            flap += dt * (State == Phase.Resting ? 1.5f : 9f);
            float open = State == Phase.Resting ? 20f + Mathf.Sin(flap) * 15f : Mathf.Sin(flap) * 60f;
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -open);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, open);

            switch (State)
            {
                case Phase.Circling:
                    t += dt / CircleSeconds;
                    Vector3 p = Hover(front, right, Mathf.Max(0f, t));
                    if (t < 0f) // entrando desde el costado hacia la ronda
                        p = Vector3.Lerp(entry, p, Mathf.SmoothStep(0f, 1f, 1f + t * CircleSeconds / EnterSeconds));
                    Face(p);
                    if (t >= 1f) { from = transform.position; t = 0f; State = Phase.Landing; }
                    break;
                case Phase.Landing:
                    if (Anchor == null) { Leave(); break; }
                    t += dt / LandSeconds;
                    Face(Vector3.Lerp(from, Anchor.position, Mathf.SmoothStep(0f, 1f, t)));
                    if (t >= 1f) State = Phase.Resting;
                    break;
                case Phase.Resting:
                    if (Anchor == null) { Leave(); break; }
                    transform.position = Anchor.position;
                    stay -= dt;
                    if (stay <= 0f) Leave();
                    break;
                case Phase.Leaving:
                    t += dt / LeaveSeconds;
                    Face(from + new Vector3(0.6f, 2.5f, 1.5f) * Mathf.SmoothStep(0f, 1f, t));
                    if (t >= 1f) { State = Phase.Away; Anchor = null; gameObject.SetActive(false); }
                    break;
            }
        }

        void Face(Vector3 next)
        {
            Vector3 dir = Vector3.ProjectOnPlane(next - transform.position, Vector3.up);
            if (dir.sqrMagnitude > 1e-8f) transform.rotation = Quaternion.LookRotation(dir.normalized);
            transform.position = next;
        }
    }

    /// <summary>
    /// Viento suave (F7c): ruido filtrado generado por código, sin archivo de audio. Sube antes de
    /// cada ráfaga y vuelve a su nivel de fondo.
    /// </summary>
    public class WindAudio : MonoBehaviour
    {
        public float baseVolume = 0.04f;
        public float gustVolume = 0.16f;
        AudioSource source;
        float gust;

        public float Gust01 => gust;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.clip = Noise();
        }

        public void SetRunning(bool running)
        {
            if (running && !source.isPlaying) source.Play();
            else if (!running && source.isPlaying) source.Pause();
        }

        /// <summary>Ráfaga: sube en 2 s y baja en 4 s.</summary>
        public void Gust() => gust = Mathf.Max(gust, 0.0001f);

        void Update()
        {
            if (!source.isPlaying) return;
            if (gust > 0f) gust += Time.unscaledDeltaTime / 6f;
            if (gust >= 1f) gust = 0f;
            float shape = gust <= 0f ? 0f : gust < 0.33f ? gust / 0.33f : 1f - (gust - 0.33f) / 0.67f;
            source.volume = Mathf.Lerp(baseVolume, gustVolume, Mathf.SmoothStep(0f, 1f, shape));
        }

        /// <summary>4 s de ruido con filtro pasa bajos, que se repite sin cortes audibles.</summary>
        static AudioClip Noise()
        {
            const int rate = 22050, n = rate * 4;
            var data = new float[n];
            var rng = new System.Random(5);
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                y += 0.02f * ((float)rng.NextDouble() * 2f - 1f - y);
                data[i] = y * 3f;
            }
            for (int i = 0; i < rate / 2; i++) // cruce suave entre el final y el inicio
            {
                float k = i / (rate / 2f);
                data[i] = data[i] * k + data[n - rate / 2 + i] * (1f - k);
            }
            var clip = AudioClip.Create("Viento", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
