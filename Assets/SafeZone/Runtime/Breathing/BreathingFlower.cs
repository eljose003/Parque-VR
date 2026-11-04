using UnityEngine;

namespace SafeZone.Breathing
{
    /// <summary>
    /// Ejercicio 2: una flor del parque que se abre al inhalar, permanece abierta en la pausa
    /// y se cierra al exhalar. El rango es deliberadamente pequeño: fuera del ejercicio la flor
    /// vuelve a su apertura natural y el parque se ve como un parque normal.
    /// </summary>
    public class BreathingFlower : BreathFollower
    {
        [Tooltip("Pivotes de los pétalos. El pétalo crece en +Y local y se abre rotando en X.")]
        public Transform[] petals;

        [Header("Ángulos de los pétalos (grados desde vertical)")]
        [Range(0f, 90f)] public float closedAngle = 22f;
        [Range(0f, 90f)] public float openAngle = 68f;
        [Range(0f, 90f)] public float restAngle = 52f;

        [Header("Naturalidad")]
        [Tooltip("Cuánto sigue esta flor la respiración (variación entre flores).")]
        [Range(0f, 1f)] public float responsiveness = 1f;
        [Tooltip("Retardo suave propio de cada flor (segundos aprox.).")]
        [Range(0.05f, 1.5f)] public float smoothTime = 0.35f;
        [Range(0.2f, 3f)] public float modeFadeTime = 1.2f;

        float[] yaws;
        float angle, angleVel;
        float envWeight, envVel;

        protected override void Awake()
        {
            base.Awake();
            CacheYaws();
            angle = restAngle;
            ApplyAngle(angle);
        }

        void CacheYaws()
        {
            if (petals == null) petals = new Transform[0];
            yaws = new float[petals.Length];
            for (int i = 0; i < petals.Length; i++)
            {
                if (petals[i] == null) continue;
                // Dirección horizontal del pétalo: robusto frente a cómo Unity descompone los ángulos de Euler.
                Vector3 up = petals[i].localRotation * Vector3.up;
                yaws[i] = new Vector2(up.x, up.z).sqrMagnitude > 1e-6f
                    ? Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg
                    : 360f * i / Mathf.Max(1, petals.Length);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool follow = controller.ShowsEnvironment && controller.IsActive;
            envWeight = Mathf.SmoothDamp(envWeight, follow ? 1f : 0f, ref envVel, modeFadeTime, Mathf.Infinity, dt);

            float breathAngle = Mathf.Lerp(closedAngle, openAngle, controller.Breath01);
            float personal = Mathf.Lerp(restAngle, breathAngle, responsiveness);
            float target = Mathf.Lerp(restAngle, personal, envWeight);

            float previous = angle;
            angle = Mathf.SmoothDamp(angle, target, ref angleVel, smoothTime, Mathf.Infinity, dt);
            if (Mathf.Abs(angle - previous) > 0.005f) ApplyAngle(angle);
        }

        void ApplyAngle(float a)
        {
            for (int i = 0; i < petals.Length; i++)
            {
                if (petals[i] == null) continue;
                petals[i].localRotation = Quaternion.Euler(0f, yaws[i], 0f) * Quaternion.Euler(a, 0f, 0f);
            }
        }
    }
}
