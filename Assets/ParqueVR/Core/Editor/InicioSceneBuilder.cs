using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Construye «Inicio», la escena con que arranca la app: solo abre la zona interactiva.
    /// Terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.Core.EditorTools.InicioSceneBuilder.BuildFromCommandLine
    /// </summary>
    public static class InicioSceneBuilder
    {
        [MenuItem("Tools/Parque VR/Construir escena Inicio")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Bootstrap").AddComponent<SceneBootstrap>().sceneName =
                System.IO.Path.GetFileNameWithoutExtension(BuildScenes.ZonaInteractiva);
            EditorSceneManager.SaveScene(scene, BuildScenes.Inicio);
            BuildScenes.Sync();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Parque VR] Escena creada en {BuildScenes.Inicio}.");
        }

        public static void BuildFromCommandLine()
        {
            try { Build(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
