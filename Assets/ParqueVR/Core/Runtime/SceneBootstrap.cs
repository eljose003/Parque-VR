using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParqueVR.Core
{
    /// <summary>
    /// Escena de arranque (Inicio): abre la escena principal de la app. Hoy es la zona interactiva,
    /// que a su vez precarga la zona segura.
    /// </summary>
    public class SceneBootstrap : MonoBehaviour
    {
        public string sceneName = "ZonaInteractiva_Modo1";

        void Start() => SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }
}
