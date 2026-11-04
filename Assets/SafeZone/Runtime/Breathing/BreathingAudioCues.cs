using UnityEngine;

namespace SafeZone.Breathing
{
    /// <summary>
    /// Opcional. Sonidos muy suaves al cambiar de fase (p. ej. un tono de campana lejano).
    /// La guía principal es visual; si no se asignan clips, este componente no hace nada.
    /// Recomendación: clips sin ataque brusco (fade-in propio de ~100 ms) y volumen bajo.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BreathingAudioCues : BreathFollower
    {
        public AudioClip inhaleCue;
        public AudioClip holdCue;
        public AudioClip exhaleCue;
        [Range(0f, 0.5f)] public float volume = 0.15f;

        AudioSource source;

        protected override void Awake()
        {
            base.Awake();
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
        }

        void OnEnable() { if (controller != null) controller.PhaseChanged += OnPhase; }
        void OnDisable() { if (controller != null) controller.PhaseChanged -= OnPhase; }

        void OnPhase(BreathPhase phase)
        {
            AudioClip clip = phase == BreathPhase.Inhale ? inhaleCue
                           : phase == BreathPhase.Exhale ? exhaleCue
                           : holdCue;
            if (clip != null) source.PlayOneShot(clip, volume);
        }
    }
}
