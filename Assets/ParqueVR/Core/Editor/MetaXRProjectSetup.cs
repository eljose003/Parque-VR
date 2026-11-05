using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Configura el proyecto para el Meta XR SDK sobre el plugin OpenXR de Unity.
    /// Se puede usar desde el menú o desde la terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.Core.EditorTools.MetaXRProjectSetup.ConfigureFromCommandLine
    /// </summary>
    public static class MetaXRProjectSetup
    {
        const string MetaXRFeatureType = "Meta.XR.MetaXRFeature";

        static readonly BuildTargetGroup[] Groups = { BuildTargetGroup.Android, BuildTargetGroup.Standalone };

        [MenuItem("Tools/Parque VR/Configurar Meta XR SDK")]
        public static void Configure()
        {
            EnableMetaXRFeature();
            EnableHandTracking();
            RunProjectSetupFixes(BuildTargetGroup.Android);
            AssetDatabase.SaveAssets();
            Debug.Log("[Parque VR] Configuración de Meta XR SDK terminada.");
        }

        public static void ConfigureFromCommandLine()
        {
            try
            {
                Configure();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Activa la función «Meta XR Feature» en OpenXR para Android y PC.</summary>
        static void EnableMetaXRFeature()
        {
            foreach (var group in Groups)
            {
                var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (settings == null)
                {
                    Debug.LogWarning($"[Parque VR] No hay ajustes de OpenXR para {group}.");
                    continue;
                }

                var feature = settings.GetFeatures().FirstOrDefault(f => f != null && f.GetType().FullName == MetaXRFeatureType);
                if (feature == null)
                {
                    Debug.LogError($"[Parque VR] No se encontró {MetaXRFeatureType} para {group}.");
                    continue;
                }

                if (!feature.enabled)
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }

                foreach (var f in settings.GetFeatures().Where(f => f != null && f.enabled))
                    Debug.Log($"[Parque VR] {group}: función OpenXR activa {f.GetType().FullName}");
            }
        }

        /// <summary>
        /// Habilita manos y controles. Con «solo controles» (el valor por defecto) el visor
        /// no entrega el seguimiento de manos a la app.
        /// </summary>
        static void EnableHandTracking()
        {
            var config = OVRProjectConfig.CachedProjectConfig;
            if (config.handTrackingSupport == OVRProjectConfig.HandTrackingSupport.ControllersAndHands) return;
            config.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersAndHands;
            OVRProjectConfig.CommitProjectConfig(config);
            Debug.Log("[Parque VR] Seguimiento de manos habilitado (manos y controles).");
        }

        /// <summary>
        /// Aplica las correcciones automáticas de la herramienta de configuración de Meta
        /// (las mismas del botón «Fix All»). Usa reflexión porque el método bloqueante es interno.
        /// </summary>
        static void RunProjectSetupFixes(BuildTargetGroup group)
        {
            var setupType = Type.GetType("OVRProjectSetup, Oculus.VR.Editor");
            if (setupType == null)
            {
                Debug.LogError("[Parque VR] No se encontró la herramienta de configuración de Meta (OVRProjectSetup).");
                return;
            }

            var fixTasks = setupType.GetMethod("FixTasks", BindingFlags.Static | BindingFlags.NonPublic);
            var logEnum = setupType.GetNestedType("LogMessages", BindingFlags.NonPublic);
            if (fixTasks == null || logEnum == null)
            {
                Debug.LogError("[Parque VR] La API de la herramienta de configuración cambió; usa «Fix All» en la ventana del editor.");
                return;
            }

            // Se pasa dos veces porque algunas correcciones habilitan otras.
            for (int pass = 0; pass < 2; pass++)
            {
                fixTasks.Invoke(null, new object[]
                {
                    group, null, Enum.Parse(logEnum, "All"), true, null, false
                });
            }
        }
    }
}
