using UnityEngine;

namespace SafeZone.Interaction
{
    /// <summary>
    /// Selección por mirada sostenida. Se coloca en la cámara (SeatedRigPlacer lo añade solo).
    /// Tras activar un botón hay que apartar la mirada antes de poder activarlo de nuevo,
    /// para evitar pausar/continuar sin querer.
    /// Convive con los rayos de los mandos de XR Interaction Toolkit.
    /// </summary>
    public class GazeDwellPointer : MonoBehaviour
    {
        public bool dwellEnabled = true;
        [Range(0.8f, 5f)] public float dwellSeconds = 2f;
        [Range(0f, 3f)] public float cooldownSeconds = 1f;
        public float maxDistance = 6f;

        DwellTarget current;
        DwellTarget locked;
        float timer;
        float cooldown;

        void Update()
        {
            if (!dwellEnabled)
            {
                Clear();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            var ray = new Ray(transform.position, transform.forward);

            DwellTarget best = null;
            float bestDistance = float.MaxValue;
            var list = DwellTarget.Active;
            for (int i = 0; i < list.Count; i++)
            {
                float d;
                if (list[i].CanActivate && list[i].Raycast(ray, maxDistance, out d) && d < bestDistance)
                {
                    best = list[i];
                    bestDistance = d;
                }
            }

            if (best != locked) locked = null;
            if (best == locked) best = null;

            if (best != current)
            {
                if (current != null) current.SetProgress(0f);
                current = best;
                timer = 0f;
            }

            if (cooldown > 0f)
            {
                cooldown -= dt;
                return;
            }
            if (current == null) return;

            timer += dt;
            current.SetProgress(timer / dwellSeconds);
            if (timer >= dwellSeconds)
            {
                current.SetProgress(0f);
                current.Activate();
                locked = current;
                current = null;
                timer = 0f;
                cooldown = cooldownSeconds;
            }
        }

        void Clear()
        {
            if (current != null) current.SetProgress(0f);
            current = null;
            timer = 0f;
        }

        void OnDisable() { Clear(); }
    }
}
