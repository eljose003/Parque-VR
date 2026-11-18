using UnityEngine;

namespace ParqueVR.ZonaInteractiva.Stimuli
{
    public enum ElementKind { Leaf, Seed }

    /// <summary>
    /// Hoja o semilla. Cae lento meciéndose con el viento hasta el pasto, o baja hacia un punto de
    /// apoyo del brazo, se queda unos segundos y cae. Si el brazo se mueve de golpe, se suelta.
    /// Nunca aparece de golpe: entra desde arriba con un fundido de escala.
    /// </summary>
    public class FallingElement : MonoBehaviour
    {
        public enum Phase { Idle, Falling, Approaching, Resting, Released }

        public ElementKind kind;
        public Phase State { get; private set; } = Phase.Idle;
        public Transform Anchor { get; private set; }
        public bool Paused { get; set; }

        Vector3 velocity;
        float swaySeed, stay, age, groundY;
        Vector3 approachFrom;
        float approachT;
        const float ApproachSeconds = 2.5f, GrowSeconds = 0.5f;

        float FallSpeed => kind == ElementKind.Seed ? 0.18f : 0.35f;

        /// <summary>Cae desde <paramref name="start"/> hasta el suelo, meciéndose.</summary>
        public void Fall(Vector3 start, float ground, System.Random rng)
        {
            Begin(start, rng);
            groundY = ground;
            State = Phase.Falling;
        }

        /// <summary>Baja hacia el punto de apoyo y se queda <paramref name="seconds"/> s sobre el brazo.</summary>
        public void LandOn(Transform anchor, Vector3 start, float seconds, float ground, System.Random rng)
        {
            Begin(start, rng);
            Anchor = anchor;
            stay = seconds;
            groundY = ground;
            approachFrom = start;
            approachT = 0f;
            State = Phase.Approaching;
        }

        /// <summary>El brazo se movió de golpe o terminó su tiempo: se suelta y cae.</summary>
        public void Release()
        {
            if (State != Phase.Approaching && State != Phase.Resting) return;
            Anchor = null;
            State = Phase.Released;
            velocity = Vector3.down * FallSpeed;
        }

        void Begin(Vector3 start, System.Random rng)
        {
            gameObject.SetActive(true);
            transform.position = start;
            transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0f);
            transform.localScale = Vector3.zero;
            swaySeed = (float)rng.NextDouble() * 10f;
            age = 0f;
            velocity = Vector3.down * FallSpeed;
            Anchor = null;
        }

        void Update()
        {
            if (Paused || State == Phase.Idle) return;
            float dt = Time.unscaledDeltaTime;
            age += dt;
            if (age < GrowSeconds) transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, age / GrowSeconds);
            else if (State != Phase.Released || transform.localScale.x >= 1f) transform.localScale = Vector3.one;

            switch (State)
            {
                case Phase.Falling:
                case Phase.Released:
                    // Caída lenta con vaivén lateral y giro, como una hoja con brisa.
                    Vector3 sway = new Vector3(Mathf.Sin(age * 1.7f + swaySeed), 0f, Mathf.Cos(age * 1.3f + swaySeed)) * 0.25f;
                    transform.position += (velocity + sway) * dt;
                    transform.Rotate(new Vector3(40f, 70f, 20f) * dt, Space.Self);
                    if (transform.position.y <= groundY + 0.01f) Settle();
                    break;

                case Phase.Approaching:
                    if (Anchor == null) { Release(); break; }
                    approachT += dt / ApproachSeconds;
                    float k = Mathf.SmoothStep(0f, 1f, approachT);
                    // Curva suave: baja meciéndose y termina justo sobre el punto de apoyo.
                    Vector3 target = Anchor.position;
                    Vector3 mid = Vector3.Lerp(approachFrom, target, 0.5f) + Vector3.up * 0.15f;
                    transform.position = Vector3.Lerp(Vector3.Lerp(approachFrom, mid, k), Vector3.Lerp(mid, target, k), k);
                    if (approachT >= 1f) State = Phase.Resting;
                    break;

                case Phase.Resting:
                    if (Anchor == null) { Release(); break; }
                    transform.position = Anchor.position;
                    stay -= dt;
                    if (stay <= 0f) Release();
                    break;
            }
        }

        // En el pasto se desvanece y vuelve al grupo de reserva.
        void Settle()
        {
            State = Phase.Idle;
            gameObject.SetActive(false);
        }

        public bool Busy => State != Phase.Idle;
    }
}
