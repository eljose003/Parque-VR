using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Lista única de escenas del build, en orden. Inicio va primera: es la que abre la app.
    /// Las escenas que se cargan por nombre (zona interactiva, zona segura) deben estar en la lista.
    /// </summary>
    public static class BuildScenes
    {
        public const string Inicio = "Assets/ParqueVR/Scenes/Inicio.unity";
        public const string ZonaInteractiva = "Assets/ParqueVR/Scenes/ZonaInteractiva_Modo1.unity";
        public const string ZonaSegura = "Assets/SafeZone/Scenes/ZonaSegura_Parque.unity";
        public const string ZonaSeguraPrueba = "Assets/ParqueVR/Scenes/ZonaSegura_Prueba.unity";

        static readonly string[] Ordered = { Inicio, ZonaInteractiva, ZonaSegura, ZonaSeguraPrueba };

        [MenuItem("Tools/Parque VR/Ordenar escenas del build")]
        public static void Sync()
        {
            var scenes = Ordered.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            // Otras escenas que ya estaban quedan en la lista, desactivadas.
            foreach (var s in EditorBuildSettings.scenes)
                if (!Ordered.Contains(s.path) && File.Exists(s.path))
                    scenes.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Parque VR] Escenas del build: " + string.Join(", ", scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path))));
        }
    }
}
