using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Compila el APK para el Quest con las escenas activas de Build Settings.
    /// Desde la terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.Core.EditorTools.ParqueVRBuild.BuildAndroidFromCommandLine
    /// </summary>
    public static class ParqueVRBuild
    {
        const string OutputPath = "Builds/Android/ParqueVR.apk";

        const string ZonaInteractivaScene = "Assets/ParqueVR/Scenes/ZonaInteractiva_Modo1.unity";

        [MenuItem("Tools/Parque VR/Compilar APK para Quest")]
        public static void BuildAndroid() => Build(null, OutputPath);

        /// <summary>
        /// APK de prueba que arranca en la zona interactiva, mientras Inicio todavía carga la
        /// zona segura (eso cambia en F8).
        /// </summary>
        [MenuItem("Tools/Parque VR/Compilar APK (empieza en Zona Interactiva)")]
        public static void BuildAndroidZonaInteractiva() =>
            Build(ZonaInteractivaScene, "Builds/Android/ParqueVR_ZonaInteractiva.apk");

        public static void BuildAndroidZonaInteractivaFromCommandLine()
        {
            try { BuildAndroidZonaInteractiva(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(string firstScene, string outputPath)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            if (firstScene != null)
            {
                scenes.Remove(firstScene);
                scenes.Insert(0, firstScene);
            }
            if (scenes.Count == 0) throw new Exception("No hay escenas activas en Build Settings.");

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Parque VR] Build {report.summary.result}: {report.summary.totalErrors} errores, " +
                      $"{report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}.");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("La compilación para Android falló.");
        }

        public static void BuildAndroidFromCommandLine()
        {
            try
            {
                BuildAndroid();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
