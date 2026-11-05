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

        [MenuItem("Tools/Parque VR/Compilar APK para Quest")]
        public static void BuildAndroid()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new Exception("No hay escenas activas en Build Settings.");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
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
