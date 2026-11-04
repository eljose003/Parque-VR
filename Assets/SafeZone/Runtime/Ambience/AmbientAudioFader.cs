using UnityEngine;

namespace SafeZone.Ambience
{
    /// <summary>
    /// Sonido ambiente opcional (hojas, pájaros lejanos) que entra con un fundido largo.
    /// Sin clip asignado no hace nada. Evitar clips con sonidos repentinos (perros, bocinas, gritos)
    /// y cualquier sonido de agua o fuego.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientAudioFader : MonoBehaviour
    {
        [Range(0f, 1f)] public float targetVolume = 0.25f;
        [Range(0.5f, 15f)] public float fadeInSeconds = 6f;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        void Start()
        {
            if (source.clip != null) source.Play();
        }

        void Update()
        {
            if (!source.isPlaying) return;
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, targetVolume / fadeInSeconds * Time.unscaledDeltaTime);
        }

        public void SetTargetVolume(float v) { targetVolume = Mathf.Clamp01(v); }
    }
}
