using System;
using System.Collections.Generic;
using System.Linq;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.Session;
using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Flowers
{
    /// <summary>
    /// Recolección de flores por color (#11). Mantiene entre 4 y 6 flores al alcance del paciente,
    /// valida el canasto y da una respuesta suave al acertar, sin respuesta negativa al equivocarse.
    /// No conoce al orquestador: recibe Activate, Deactivate y SetPaused, para reutilizarla en el Modo 2.
    /// </summary>
    public class FlowerCollection : MonoBehaviour, IPausable
    {
        [Header("Materiales")]
        public Material petalMaterial;
        public Material centerMaterial;
        public Material stemMaterial;

        [Header("Ubicación")]
        public Transform patientAnchor;
        [Tooltip("Altura de la superficie donde aparecen las flores (jardinera a la altura de una mesa).")]
        public float surfaceHeight = 0.68f;
        public float minRadius = 0.32f;
        public float maxRadius = 0.6f;
        public float arcDegrees = 100f;
        public float minSpacing = 0.12f;
        [Tooltip("Si hay brazo calibrado, las flores quedan dentro de esta fracción de su alcance.")]
        [Range(0.5f, 1f)] public float reachFraction = 0.8f;
        public VirtualArm arm;

        [Header("Cantidad")]
        public int targetAvailable = 5;
        public int poolPerColor = 4;

        public List<Basket> baskets = new List<Basket>();
        [Tooltip("Distancia mínima entre una flor y el centro de un canasto (m): radio del canasto, más la corola, más un margen. " +
                 "Mayor que la zona de soltar, para que una flor nunca aparezca dentro de un canasto.")]
        public float basketClearance = 0.19f;

        public bool Active { get; private set; }
        public bool Paused { get; private set; }
        public int CollectedCount { get; private set; }
        public IReadOnlyList<Flower> Flowers => pool;

        public event Action<FlowerColor> Collected;
        public event Action<FlowerColor> Missed;

        readonly List<Flower> pool = new List<Flower>();
        readonly System.Random rng = new System.Random(11);
        AudioSource tone;
        float refillIn = -1f;

        void Awake()
        {
            foreach (FlowerColor c in Enum.GetValues(typeof(FlowerColor)))
                for (int i = 0; i < poolPerColor; i++)
                    pool.Add(Flower.Create(c, transform, petalMaterial, centerMaterial, stemMaterial));

            tone = gameObject.AddComponent<AudioSource>();
            tone.playOnAwake = false;
            tone.spatialBlend = 0f;
            tone.volume = 0.25f;
            tone.clip = SoftTone();
        }

        void Start()
        {
            Vector3 patient = patientAnchor != null ? patientAnchor.position : Vector3.zero;
            foreach (var b in baskets) b.FaceTowards(patient + Vector3.up * 1.15f);
        }

        public void Activate()
        {
            Active = true;
            Refill();
        }

        public void Deactivate()
        {
            Active = false;
            refillIn = -1f;
            foreach (var f in pool) f.Disappear();
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            foreach (var f in pool) f.Paused = paused;
        }

        void Update()
        {
            if (!Active || Paused || refillIn < 0f) return;
            refillIn -= Time.unscaledDeltaTime;
            if (refillIn <= 0f)
            {
                refillIn = -1f;
                Refill();
            }
        }

        /// <summary>La flor agarrable más cercana dentro del radio, o null.</summary>
        public Flower TryGrab(Vector3 point, float radius)
        {
            if (!Active || Paused) return null;
            Flower best = null;
            float bestDistance = radius;
            foreach (var f in pool)
            {
                if (!f.gameObject.activeSelf || !f.CanGrab) continue;
                float d = Vector3.Distance(point, f.GrabPoint);
                if (d <= bestDistance) { best = f; bestDistance = d; }
            }
            best?.Grab();
            return best;
        }

        public void Release(Flower flower)
        {
            if (flower == null || flower.State != FlowerState.Held) return;
            if (!Active) { flower.Disappear(); return; }

            var basket = baskets.FirstOrDefault(b => b.Contains(flower.GrabPoint));
            if (basket != null && FlowerRules.IsCorrect(flower.color, basket.color))
            {
                flower.Collect(basket.CenterTop);
                CollectedCount++;
                tone.Play();
                Collected?.Invoke(flower.color);
                refillIn = 1.2f; // la reposición llega con calma
            }
            else
            {
                flower.ReturnHome(); // vuelve sola a su lugar, sin sonido de error
                if (basket != null) Missed?.Invoke(flower.color);
            }
        }

        public int AvailableCount => pool.Count(f => f.State == FlowerState.Idle || f.State == FlowerState.Appearing
                                                    || f.State == FlowerState.Held || f.State == FlowerState.Returning);

        void Refill()
        {
            if (!Active) return;
            int missing = targetAvailable - AvailableCount;
            if (missing <= 0) return;

            Vector3 patient = patientAnchor != null ? patientAnchor.position : Vector3.zero;
            float yaw = arm != null && arm.profile.calibrated ? arm.profile.bodyYaw : (patientAnchor != null ? patientAnchor.eulerAngles.y : 0f);
            float max = maxRadius;
            if (arm != null && arm.profile.calibrated)
                max = Mathf.Clamp((arm.profile.upperArmLength + arm.profile.forearmLength) * reachFraction, minRadius + 0.1f, maxRadius);

            var occupied = pool.Where(f => f.State != FlowerState.Hidden).Select(f => f.Home).ToList();
            var points = FlowerRules.SpawnPoints(new Vector3(patient.x, surfaceHeight, patient.z), yaw, minRadius, max,
                arcDegrees, minSpacing, missing, occupied, rng,
                baskets.Where(b => b != null).Select(b => b.transform.position).ToList(), basketClearance);

            foreach (var p in points)
            {
                var flower = NextHidden();
                if (flower == null) break;
                flower.Appear(p, (float)rng.NextDouble() * 360f);
            }
        }

        /// <summary>Flor oculta del color menos presente, para que haya de los tres.</summary>
        Flower NextHidden()
        {
            var visible = pool.Where(f => f.State != FlowerState.Hidden).GroupBy(f => f.color).ToDictionary(g => g.Key, g => g.Count());
            return pool.Where(f => f.State == FlowerState.Hidden)
                .OrderBy(f => visible.TryGetValue(f.color, out int n) ? n : 0)
                .ThenBy(_ => rng.Next())
                .FirstOrDefault();
        }

        /// <summary>Tono suave de acierto (660 Hz, 0,35 s con fundido), generado para no depender de un archivo.</summary>
        static AudioClip SoftTone()
        {
            const int rate = 44100;
            int n = (int)(rate * 0.35f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.35f));
                data[i] = env * 0.5f * (Mathf.Sin(2f * Mathf.PI * 660f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 990f * t));
            }
            var clip = AudioClip.Create("ToneAcierto", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
