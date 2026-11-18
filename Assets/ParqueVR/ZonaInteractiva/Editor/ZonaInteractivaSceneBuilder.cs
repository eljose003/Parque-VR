using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ParqueVR.Core;
using ParqueVR.Core.EditorTools;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.DebugTools;
using ParqueVR.ZonaInteractiva.Session;
using ParqueVR.ZonaInteractiva.Transition;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ParqueVR.ZonaInteractiva.EditorTools
{
    /// <summary>
    /// F0: construye la escena base de la zona interactiva (rig de Meta para paciente sentado,
    /// suelo y luz con la línea visual de la zona segura, passthrough con interruptor).
    /// Terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.ZonaInteractiva.EditorTools.ZonaInteractivaSceneBuilder.BuildFromCommandLine
    /// </summary>
    public static class ZonaInteractivaSceneBuilder
    {
        public const string ScenePath = "Assets/ParqueVR/Scenes/ZonaInteractiva_Modo1.unity";
        const string MaterialsFolder = "Assets/ParqueVR/ZonaInteractiva/Art/Materials";
        const string ConfigPath = "Assets/ParqueVR/ZonaInteractiva/Config/SessionConfig.asset";

        // Paleta y luz copiadas de la zona segura (plan, sección 1). No se referencian sus archivos.
        static readonly Color Grass = Hex(0x99BA85);
        static readonly Color SunColor = Hex(0xFFEDD1);
        static readonly Color Fog = Hex(0xDBE8E6);
        static readonly Color AmbientSky = Hex(0xC7DEED), AmbientEquator = Hex(0xB3DBD1), AmbientGround = Hex(0x8C997F);

        [MenuItem("Tools/Parque VR/Construir escena Zona Interactiva")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(MaterialsFolder);

            ConfigureLighting();

            // Paciente sentado en el origen, mirando a +Z.
            new GameObject("PatientAnchor");

            var rig = MetaRigBuilder.CreateSeatedRig(withPassthrough: true, withBodyTracking: true);
            var session = new GameObject("Session");
            var orchestrator = session.AddComponent<SessionOrchestrator>();
            orchestrator.config = GetOrCreateConfig();
            orchestrator.autoCompletePreparation = false; // la preparación termina con la calibración

            var armRig = new GameObject("ArmRig");
            var arm = armRig.AddComponent<VirtualArm>();
            arm.rig = rig.root.GetComponent<OVRCameraRig>();
            arm.leftHand = rig.leftHand;
            arm.rightHand = rig.rightHand;
            arm.bodySkeleton = rig.bodySkeleton;
            arm.skinMaterial = SkinMaterial();
            var calibrator = armRig.AddComponent<ArmCalibrator>();
            calibrator.arm = arm;
            calibrator.orchestrator = orchestrator;
            new GameObject("Interactive");
            new GameObject("Stimuli");

            var environment = new GameObject("Environment");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(environment.transform, false);
            ground.transform.localScale = new Vector3(10f, 1f, 10f); // 100 x 100 m, el borde se pierde en la niebla
            ground.GetComponent<MeshRenderer>().sharedMaterial = MatteMaterial("ZI_Grass", Grass);
            GameObjectUtility.SetStaticEditorFlags(ground, StaticEditorFlags.BatchingStatic);

            var sun = new GameObject("Sun_WarmAfternoon").AddComponent<Light>();
            sun.transform.SetParent(environment.transform, false);
            sun.transform.rotation = Quaternion.Euler(38f, 35f, 0f);
            sun.type = LightType.Directional;
            sun.color = SunColor;
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            RenderSettings.sun = sun;

            EnvironmentBuilder.Build(environment.transform, MatteMaterial);

            var passthrough = new GameObject("Passthrough").AddComponent<PassthroughToggle>();
            passthrough.layer = rig.passthrough;
            passthrough.rigCamera = rig.centerEye;
            passthrough.environment = environment;

            var debug = new GameObject("Debug");
            debug.AddComponent<NoHeadsetPreview>();
            var panel = debug.AddComponent<SessionDebugPanel>();
            panel.orchestrator = orchestrator;
            panel.calibrator = calibrator;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Parque VR] Escena creada en {ScenePath}.");
        }

        public static void BuildFromCommandLine()
        {
            try { Build(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        /// <summary>
        /// Piel sana estilizada, mate y transparente para el fundido al perder la mano.
        /// Tono provisorio: se valida con el equipo clínico (F2, tarea 5).
        /// </summary>
        static Material SkinMaterial()
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "ZI_Skin" };
            m.SetColor("_BaseColor", Hex(0xE2B898));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.15f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return SaveMaterial(m);
        }

        static SessionConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SessionConfig>(ConfigPath);
            if (config != null) return config;
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            config = ScriptableObject.CreateInstance<SessionConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        static void ConfigureLighting()
        {
            // Cielo degradé de la zona segura (copia del shader en Art/Shaders).
            var sky = new Material(Shader.Find("ParqueVR/GradientSky")) { name = "ZI_Sky" };
            sky.SetColor("_ZenithColor", new Color(0.60f, 0.79f, 0.90f));
            sky.SetColor("_SkyColor", new Color(0.74f, 0.87f, 0.94f));
            sky.SetColor("_HorizonColor", new Color(0.93f, 0.94f, 0.88f));
            sky.SetColor("_GroundColor", new Color(0.72f, 0.78f, 0.68f));
            sky.SetVector("_SunDirection", -(Quaternion.Euler(38f, 35f, 0f) * Vector3.forward));
            RenderSettings.skybox = SaveMaterial(sky);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSky;
            RenderSettings.ambientEquatorColor = AmbientEquator;
            RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Fog;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 150f;
        }

        static Material MatteMaterial(string name, Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            return SaveMaterial(m);
        }

        static Material SaveMaterial(Material m)
        {
            string path = $"{MaterialsFolder}/{m.name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = m.shader;
                existing.CopyPropertiesFromMaterial(m);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath && File.Exists(s.path)).ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
