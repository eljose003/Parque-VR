using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Compila la app con las escenas activas de Build Settings:
    /// - APK para el Quest (la app corre dentro del visor, sin pantalla del terapeuta).
    /// - .exe para Windows con Quest Link: el visor muestra el parque y el monitor del PC muestra el
    ///   panel completo del terapeuta. Requiere el módulo «Windows Build Support» de Unity.
    /// Desde la terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.Core.EditorTools.ParqueVRBuild.BuildAndroidFromCommandLine
    ///   Unity -batchmode -quit -projectPath . -buildTarget Win64
    ///         -executeMethod ParqueVR.Core.EditorTools.ParqueVRBuild.BuildWindowsFromCommandLine
    /// </summary>
    public static class ParqueVRBuild
    {
        const string OutputPath = "Builds/Android/ParqueVR.apk";
        const string WindowsOutputPath = "Builds/Windows/ParqueVR.exe";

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

        [MenuItem("Tools/Parque VR/Compilar para Windows con Quest Link (.exe)")]
        public static void BuildWindows() =>
            Build(null, WindowsOutputPath, BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);

        public static void BuildWindowsFromCommandLine()
        {
            try { BuildWindows(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        public static void BuildAndroidZonaInteractivaFromCommandLine()
        {
            try { BuildAndroidZonaInteractiva(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(string firstScene, string outputPath,
            BuildTarget target = BuildTarget.Android, BuildTargetGroup group = BuildTargetGroup.Android)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new Exception($"Falta instalar el módulo de Unity para compilar a {target} (Unity Hub → Installs → Add modules).");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            if (firstScene != null)
            {
                scenes.Remove(firstScene);
                scenes.Insert(0, firstScene);
            }
            if (scenes.Count == 0) throw new Exception("No hay escenas activas en Build Settings.");

            // Al terminar una compilación para PC, el SDK de Meta copia sus controles
            // (RuntimeActionBindings.json) junto al .exe sin reemplazar el anterior: si quedó de una
            // compilación previa, la nueva falla. Se borra antes.
            if (group == BuildTargetGroup.Standalone)
            {
                string bindings = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? ".", "RuntimeActionBindings.json");
                if (File.Exists(bindings)) File.Delete(bindings);
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = target,
                targetGroup = group,
                options = BuildOptions.Development,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Parque VR] Build {target} {report.summary.result}: {report.summary.totalErrors} errores, " +
                      $"{report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime}.");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"La compilación para {target} falló.");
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
