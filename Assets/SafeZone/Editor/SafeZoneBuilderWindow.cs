using System.Collections.Generic;
using System.Linq;
using SafeZone.Breathing;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SafeZone.EditorTools
{
    /// <summary>
    /// Menú: Tools > Zona Segura VR > Constructor y diagnóstico.
    /// 1) Revisa el proyecto (solo lectura): versión de Unity, render pipeline, paquetes XR, sistema de entrada.
    /// 2) Genera la escena del parque en un archivo nuevo, sin tocar la configuración existente.
    /// </summary>
    public class SafeZoneBuilderWindow : EditorWindow
    {
        static readonly string[] RelevantPackages =
        {
            "xr", "openxr", "oculus", "meta", "pico", "vive", "inputsystem", "render-pipelines", "textmeshpro", "ugui"
        };

        ListRequest listRequest;
        List<string> packageLines;
        string packageStatus = "Consultando paquetes…";
        Vector2 scroll;

        GameObject xrRigPrefab;
        bool animateCanopies = true;
        bool gazeDwell = true;
        bool includeNeighborhood = true;
        int seed = 1207;
        BreathingMode startMode = BreathingMode.VisualElement;

        [MenuItem("Tools/Zona Segura VR/Constructor y diagnóstico")]
        public static void Open()
        {
            var w = GetWindow<SafeZoneBuilderWindow>("Zona Segura VR");
            w.minSize = new Vector2(420f, 520f);
        }

        void OnEnable() { RefreshPackages(); }

        void RefreshPackages()
        {
            packageLines = null;
            packageStatus = "Consultando paquetes…";
            listRequest = Client.List(true, false);
            EditorApplication.update -= PollPackages;
            EditorApplication.update += PollPackages;
        }

        void PollPackages()
        {
            if (listRequest == null || !listRequest.IsCompleted) return;
            EditorApplication.update -= PollPackages;
            if (listRequest.Status == StatusCode.Success)
            {
                packageLines = listRequest.Result
                    .Where(p => RelevantPackages.Any(k => p.name.Contains(k)))
                    .OrderBy(p => p.name)
                    .Select(p => p.name + "  " + p.version)
                    .ToList();
                packageStatus = packageLines.Count == 0 ? "No se encontraron paquetes XR / UI relevantes." : null;
            }
            else
            {
                packageStatus = "No se pudo leer la lista de paquetes: " +
                                (listRequest.Error != null ? listRequest.Error.message : "error desconocido");
            }
            Repaint();
        }

        static bool TypeExists(string fullName)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                if (asm.GetType(fullName, false) != null) return true;
            return false;
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);

            EditorGUILayout.LabelField("1. Diagnóstico del proyecto (solo lectura)", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Unity", Application.unityVersion);
                var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                EditorGUILayout.LabelField("Render pipeline", rp == null ? "Built-in" : rp.GetType().Name + " (" + rp.name + ")");
                EditorGUILayout.LabelField("Entrada", InputHandling());
                bool xri = TypeExists("UnityEngine.XR.Interaction.Toolkit.XRBaseInteractor") ||
                           TypeExists("UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInteractor");
                EditorGUILayout.LabelField("XR Interaction Toolkit", xri ? "Instalado (se usará para los rayos de UI)" : "No instalado");
                bool origin = TypeExists("Unity.XR.CoreUtils.XROrigin");
                EditorGUILayout.LabelField("XR Origin (Core Utils)", origin ? "Disponible" : "No disponible");

                EditorGUILayout.Space(4f);
                EditorGUILayout.LabelField("Paquetes relevantes:", EditorStyles.miniBoldLabel);
                if (packageStatus != null) EditorGUILayout.LabelField(packageStatus, EditorStyles.wordWrappedMiniLabel);
                if (packageLines != null)
                    foreach (var line in packageLines) EditorGUILayout.LabelField("• " + line, EditorStyles.miniLabel);
                if (GUILayout.Button("Actualizar diagnóstico", GUILayout.Width(170f))) RefreshPackages();
            }

            EditorGUILayout.HelpBox(
                "La escena se crea como archivo nuevo en Assets/SafeZone/Scenes. No se modifican Project Settings, " +
                "XR Plug-in Management, Quality, Build Settings ni otras escenas.", MessageType.Info);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("2. Opciones", EditorStyles.boldLabel);
            xrRigPrefab = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Prefab XR Origin (opcional)",
                    "El rig VR que ya usa tu proyecto (p. ej. «XR Origin (XR Rig)» o el de los samples de XRI). " +
                    "Se colocará sobre la banca. Si lo dejas vacío, puedes arrastrarlo a la escena después."),
                xrRigPrefab, typeof(GameObject), false);
            startMode = (BreathingMode)EditorGUILayout.EnumPopup(new GUIContent("Modalidad inicial"), startMode);
            gazeDwell = EditorGUILayout.Toggle(new GUIContent("Selección por mirada", "Activar botones manteniendo la mirada 2 s (sin usar las manos)."), gazeDwell);
            animateCanopies = EditorGUILayout.Toggle(new GUIContent("Brisa en las copas", "Balanceo muy leve de los árboles."), animateCanopies);
            includeNeighborhood = EditorGUILayout.Toggle(new GUIContent("Casas del barrio", "Casas low poly entre los árboles del fondo."), includeNeighborhood);
            seed = EditorGUILayout.IntField(new GUIContent("Semilla", "Cambia la distribución de árboles y arbustos."), seed);

            EditorGUILayout.Space(8f);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Construir zona segura (escena nueva)", GUILayout.Height(36f)))
                {
                    var o = new SafeZoneBuildOptions
                    {
                        xrRigPrefab = xrRigPrefab,
                        animateCanopies = animateCanopies,
                        gazeDwell = gazeDwell,
                        includeNeighborhood = includeNeighborhood,
                        seed = seed,
                        startMode = startMode
                    };
                    if (SafeZoneParkBuilder.Build(o)) GUIUtility.ExitGUI();
                }
            }

            string path = new SafeZoneBuildOptions().scenePath;
            bool exists = System.IO.File.Exists(path);
            using (new EditorGUI.DisabledScope(!exists))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Abrir escena generada") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    EditorSceneManager.OpenScene(path);
                if (GUILayout.Button("Añadir a Build Settings")) AddToBuildSettings(path);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        static string InputHandling()
        {
#if ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            return "Ambos (Input System + Input Manager)";
#elif ENABLE_INPUT_SYSTEM
            return "Input System (nuevo)";
#else
            return "Input Manager (clásico)";
#endif
        }

        static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path))
            {
                EditorUtility.DisplayDialog("Zona Segura VR", "La escena ya está en Build Settings.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Zona Segura VR",
                    "Se añadirá " + path + " al final de la lista de Build Settings (no se cambia el orden existente).",
                    "Añadir", "Cancelar")) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
