using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParqueVR.ZonaSegura
{
    /// <summary>
    /// Carga la escena de la zona segura sobre la escena actual, sin modificarla.
    ///
    /// La zona segura busca la cámara principal para ubicar al paciente en su banca y pone
    /// su propio fundido crema al empezar. Mientras carga, la cámara del rig muestra un fondo
    /// del mismo crema, para que el paso no se note.
    /// </summary>
    public class SafeZoneSceneLoader : MonoBehaviour
    {
        [Tooltip("Nombre de la escena de la zona segura. Debe estar en Build Settings.")]
        public string sceneName = "ZonaSegura_Parque";

        [Tooltip("Cámara del rig (CenterEyeAnchor).")]
        public Camera rigCamera;

        [Tooltip("Color de espera mientras carga. Es el mismo crema del fundido de la zona segura.")]
        public Color waitingColor = new Color(0.96f, 0.94f, 0.88f, 1f);

        public bool loadOnStart = true;

        public bool IsLoaded { get; private set; }

        void Awake()
        {
            if (rigCamera == null) rigCamera = Camera.main;
            if (rigCamera != null)
            {
                rigCamera.clearFlags = CameraClearFlags.SolidColor;
                rigCamera.backgroundColor = waitingColor;
            }
        }

        IEnumerator Start()
        {
            if (loadOnStart) yield return Load();
        }

        public IEnumerator Load()
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.isLoaded)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (op == null)
                {
                    Debug.LogError($"[Parque VR] No se pudo cargar «{sceneName}». Revisa que esté en Build Settings.", this);
                    yield break;
                }
                while (!op.isDone) yield return null;
                scene = SceneManager.GetSceneByName(sceneName);
            }

            SafeZoneUiAdapter.Apply(scene);
            SafeZoneUiAdapter.StartBreathing(scene);

            // La escena activa define el cielo, la luz ambiente y la niebla.
            SceneManager.SetActiveScene(scene);

            // La zona segura ya puso su fundido crema; desde aquí se ve su cielo.
            if (rigCamera != null) rigCamera.clearFlags = CameraClearFlags.Skybox;
            IsLoaded = true;
        }
    }
}
