using UnityEngine;

namespace SafeZone.Breathing
{
    /// <summary>Base para cualquier elemento que acompañe la respiración (esfera, flores, luz...).</summary>
    public abstract class BreathFollower : MonoBehaviour
    {
        [SerializeField] protected BreathingController controller;

        public BreathingController Controller { get { return controller; } }

        protected virtual void Awake()
        {
            if (controller == null) controller = SafeZoneUtil.FindFirst<BreathingController>();
            if (controller == null)
            {
                Debug.LogWarning("[Zona Segura] " + name + ": no se encontró BreathingController en la escena.", this);
                enabled = false;
            }
        }
    }
}
