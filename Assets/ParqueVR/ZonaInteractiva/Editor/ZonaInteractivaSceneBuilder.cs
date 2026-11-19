using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ParqueVR.Core;
using ParqueVR.Core.EditorTools;
using ParqueVR.ZonaInteractiva.Arm;
using ParqueVR.ZonaInteractiva.DebugTools;
using ParqueVR.ZonaInteractiva.Flowers;
using ParqueVR.ZonaInteractiva.Session;
using ParqueVR.ZonaInteractiva.SafeZoneBridge;
using ParqueVR.ZonaInteractiva.Stimuli;
using ParqueVR.ZonaSegura;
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
        // Avisos de los gestos: círculo azul oscuro (zona segura) y cuadrado verde claro (calibración lista).
        static readonly Color SafeZoneBlue = Hex(0x3D5A80), ThumbUpGreen = Hex(0xA8D8A0);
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
            var stages = armRig.AddComponent<ArmStageController>();
            stages.arm = arm;
            stages.orchestrator = orchestrator;
            arm.stages = stages;
            var calibrator = armRig.AddComponent<ArmCalibrator>();
            calibrator.arm = arm;
            calibrator.orchestrator = orchestrator;
            var seated = rig.root.AddComponent<SeatedEyeHeight>();
            seated.rigRoot = rig.root.transform;
            seated.head = rig.centerEye.transform;
            calibrator.seatedHeight = seated;
            var healthy = armRig.AddComponent<HealthyArm>();
            healthy.arm = arm;
            foreach (var (side, hand) in new[] { (ArmSide.Left, rig.leftHand), (ArmSide.Right, rig.rightHand) })
                calibrator.confirmGestures.Add(HoldGesture(armRig.transform, $"ThumbUp_{side}", hand, side, HandShape.ThumbUp, 1f,
                    MatteMaterial("ZI_GestureThumbUp", ThumbUpGreen), square: true));
            BuildFlowers(orchestrator, arm, rig, stages);
            var stimuliRoot = new GameObject("Stimuli");

            var environment = new GameObject("Environment");
            // Suelo circular de radio 1, escalado por la apertura del parque (F6) hasta 45 m.
            var ground = new GameObject("Ground");
            ground.transform.SetParent(environment.transform, false);
            ground.AddComponent<MeshFilter>().sharedMesh = Disc(1f, 48);
            ground.AddComponent<MeshRenderer>().sharedMaterial = MatteMaterial("ZI_Grass", Grass);
            ground.transform.localScale = new Vector3(120f, 1f, 120f);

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

            BuildStimuli(stimuliRoot, orchestrator, arm, environment.transform);

            var reveal = new GameObject("Passthrough").AddComponent<ParkReveal>();
            reveal.orchestrator = orchestrator;
            reveal.passthrough = rig.passthrough;
            reveal.rigCamera = rig.centerEye;
            reveal.patientAnchor = GameObject.Find("PatientAnchor").transform;
            foreach (var group in new[] { "Nearby", "Playground", "Trees", "Bushes", "Neighborhood", "Horizon" })
                reveal.revealRoots.Add(environment.transform.Find(group));
            reveal.revealRoots.Add(GameObject.Find("Interactive").transform);
            reveal.ground = ground.transform;
            reveal.maxRadius = 115f; // hasta los cerros del horizonte
            reveal.skyDome = SkyDome(environment.transform);

            BuildSafeZoneBridge(orchestrator, rig, reveal, environment, stimuliRoot, arm);

            var debug = new GameObject("Debug");
            debug.AddComponent<NoHeadsetPreview>();
            var spectator = debug.AddComponent<DesktopSpectatorView>();
            spectator.source = rig.centerEye;
            var panel = debug.AddComponent<SessionDebugPanel>();
            panel.orchestrator = orchestrator;
            panel.calibrator = calibrator;

            var instructions = debug.AddComponent<PatientInstructions>();
            instructions.orchestrator = orchestrator;
            instructions.calibrator = calibrator;
            instructions.flowers = UnityEngine.Object.FindAnyObjectByType<FlowerCollection>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            BuildScenes.Sync();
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
            m.renderQueue = 4001; // por encima de los fundidos crema: el brazo sigue visible (#21)
            return SaveMaterial(m);
        }

        /// <summary>
        /// F4: jardinera a la altura de una mesa frente al paciente sentado, flores en un arco al
        /// alcance y tres canastos en fila al fondo, frente al paciente: así el brazo sigue a la vista
        /// aunque se use la mano contraria (etapa espejo). Ubicación provisoria, a validar en el visor.
        /// </summary>
        static void BuildFlowers(SessionOrchestrator orchestrator, VirtualArm arm, MetaRigBuilder.Rig rig, ArmStageController stages)
        {
            var root = new GameObject("Interactive").transform;
            const float top = 0.68f;

            var planter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            planter.name = "Planter";
            planter.transform.SetParent(root, false);
            planter.transform.localPosition = new Vector3(0f, (top - 0.02f) * 0.5f, 0.42f);
            planter.transform.localScale = new Vector3(1.5f, top - 0.02f, 0.62f);
            planter.GetComponent<MeshRenderer>().sharedMaterial = MatteMaterial("ZI_PlanterWood", ParkPalette.Wood);
            UnityEngine.Object.DestroyImmediate(planter.GetComponent<Collider>());
            var soil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            soil.name = "Soil";
            soil.transform.SetParent(root, false);
            soil.transform.localPosition = new Vector3(0f, top - 0.01f, 0.42f);
            soil.transform.localScale = new Vector3(1.44f, 0.02f, 0.56f);
            soil.GetComponent<MeshRenderer>().sharedMaterial = MatteMaterial("ZI_Soil", ParkPalette.Soil);
            UnityEngine.Object.DestroyImmediate(soil.GetComponent<Collider>());

            var collection = root.gameObject.AddComponent<FlowerCollection>();
            collection.petalMaterial = MatteMaterial("ZI_FlowerPetal", Color.white);
            collection.centerMaterial = MatteMaterial("ZI_FlowerCenter", ParkPalette.FlowerCenter);
            collection.stemMaterial = MatteMaterial("ZI_FlowerStem", ParkPalette.Hex(0x7A9E75));
            collection.patientAnchor = GameObject.Find("PatientAnchor").transform;
            collection.surfaceHeight = top;
            collection.arcDegrees = 90f;
            collection.minSpacing = 0.10f; // 3 cm entre corolas: caben las 5 flores sin tocar los canastos
            // Las flores quedan delante de la fila de canastos, sin cruzarse con ellos (basketClearance).
            collection.minRadius = 0.25f;
            collection.maxRadius = 0.40f;
            collection.arm = arm;

            var wicker = MatteMaterial("ZI_BasketWicker", ParkPalette.DeckSand);
            var ribbon = MatteMaterial("ZI_BasketRibbon", Color.white);
            (FlowerColor color, float angle, float radius)[] baskets =
                { (FlowerColor.Amarillo, -30f, 0.60f), (FlowerColor.Lila, 0f, 0.60f), (FlowerColor.Azul, 30f, 0.60f) };
            foreach (var (color, angle, radius) in baskets)
            {
                Vector3 pos = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius + Vector3.up * top;
                collection.baskets.Add(Basket.Create(color, root, pos, wicker, ribbon));
            }

            var binding = root.gameObject.AddComponent<FlowerSessionBinding>();
            binding.orchestrator = orchestrator;
            binding.collection = collection;

            AddGrabber(root, "Grabber_Left", collection, rig.leftHand, rig.leftController, OVRInput.Controller.LTouch, stages, ArmSide.Left);
            AddGrabber(root, "Grabber_Right", collection, rig.rightHand, rig.rightController, OVRInput.Controller.RTouch, stages, ArmSide.Right);
        }

        static void AddGrabber(Transform parent, string name, FlowerCollection collection, OVRHand hand,
            Transform controllerAnchor, OVRInput.Controller controller, ArmStageController stages, ArmSide side)
        {
            var g = new GameObject(name).AddComponent<FlowerGrabber>();
            g.transform.SetParent(parent, false);
            g.collection = collection;
            g.hand = hand;
            g.handSkeleton = hand.GetComponent<OVRSkeleton>();
            g.controllerAnchor = controllerAnchor;
            g.controller = controller;
            g.stages = stages;
            g.side = side;
        }

        /// <summary>Disco plano de radio <paramref name="radius"/> en el plano XZ, mirando hacia arriba.</summary>
        static Mesh Disc(float radius, int sides)
        {
            var v = new List<Vector3> { Vector3.zero };
            var tris = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                v.Add(new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius));
                tris.AddRange(new[] { 0, 1 + i, 1 + (i + 1) % sides });
            }
            var m = new Mesh { name = "GroundDisc" };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>
        /// Cúpula de cielo con el degradé de la zona segura en colores de vértice. Se funde sobre la
        /// sala al final de la entrada (F6); con el parque completo se usa el skybox.
        /// </summary>
        static Renderer SkyDome(Transform parent)
        {
            Color zenith = new Color(0.60f, 0.79f, 0.90f), sky = new Color(0.74f, 0.87f, 0.94f);
            Color horizon = new Color(0.93f, 0.94f, 0.88f), below = new Color(0.72f, 0.78f, 0.68f);
            const int rings = 12, sides = 32;
            const float radius = 200f;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float lat = Mathf.Lerp(-20f, 90f, r / (float)rings); // de bajo el horizonte al cenit
                float h = lat / 90f;
                Color col = h < 0f ? Color.Lerp(horizon, below, -h * 4f)
                    : h < 0.35f ? Color.Lerp(horizon, sky, h / 0.35f) : Color.Lerp(sky, zenith, (h - 0.35f) / 0.65f);
                for (int s = 0; s <= sides; s++)
                {
                    float lon = s * 360f / sides;
                    v.Add(Quaternion.Euler(-lat, lon, 0f) * Vector3.forward * radius);
                    c.Add(col);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = r * (sides + 1) + s, b = a + sides + 1;
                    tris.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); // caras hacia adentro
                }
            var mesh = new Mesh { name = "SkyDome" };
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject("SkyDome");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            var mat = new Material(Shader.Find("Sprites/Default")) { name = "ZI_SkyDome" };
            rend.sharedMaterial = SaveMaterial(mat);
            go.SetActive(false);
            return rend;
        }

        /// <summary>F7: director de estímulos, con la rama del árbol cercano para el pájaro.</summary>
        static void BuildStimuli(GameObject root, SessionOrchestrator orchestrator, VirtualArm arm, Transform environment)
        {
            var director = root.AddComponent<StimulusDirector>();
            director.orchestrator = orchestrator;
            director.arm = arm;
            director.patientAnchor = GameObject.Find("PatientAnchor").transform;
            director.leafGreen = MatteMaterial("ZI_LeafGreen", ParkPalette.GrassMint);
            director.leafYellow = MatteMaterial("ZI_LeafYellow", ParkPalette.FlowerCenter);
            director.seed = MatteMaterial("ZI_Seed", ParkPalette.Cream);
            director.birdBody = MatteMaterial("ZI_BirdBody", ParkPalette.MetalSage);
            director.birdWing = MatteMaterial("ZI_BirdWing", ParkPalette.RoofSageGray);
            director.butterflyWing = MatteMaterial("ZI_ButterflyWing", ParkPalette.Hex(0xA8C8EC)); // azul claro

            // Rama baja: en la copa del árbol cercano, del lado que mira al paciente.
            var tree = environment.Find("Nearby/Tree_Near");
            var branch = new GameObject("BranchPoint").transform;
            branch.SetParent(root.transform, false);
            if (tree != null)
            {
                Bounds b = tree.GetComponentInChildren<Renderer>().bounds;
                foreach (var r in tree.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                Vector3 toPatient = Vector3.ProjectOnPlane(-tree.position, Vector3.up).normalized;
                branch.position = new Vector3(b.center.x, Mathf.Min(b.max.y * 0.6f, 3.2f), b.center.z) + toPatient * b.extents.x * 0.6f;
            }
            else branch.position = new Vector3(-2.5f, 2.8f, 1f);
            director.branchPoint = branch;
        }

        /// <summary>
        /// F8: puente con la zona segura. Precarga la zona segura apagada, la abre con el gesto o
        /// el terapeuta y vuelve al mismo punto de la sesión, con fundidos crema.
        /// </summary>
        static void BuildSafeZoneBridge(SessionOrchestrator orchestrator, MetaRigBuilder.Rig rig, ParkReveal reveal,
            GameObject environment, GameObject stimuli, VirtualArm arm)
        {
            var go = new GameObject("SafeZoneBridge");
            var fader = go.AddComponent<CreamFader>();
            fader.material = SaveMaterial(new Material(Shader.Find("Sprites/Default")) { name = "ZI_CreamFade" });

            var bridge = go.AddComponent<SafeZoneBridge.SafeZoneBridge>();
            bridge.orchestrator = orchestrator;
            bridge.rig = rig.root.transform;
            bridge.rigCamera = rig.centerEye;
            bridge.fader = fader;
            bridge.reveal = reveal;
            bridge.arm = arm;
            bridge.hideInSafeZone.Add(environment);
            bridge.hideInSafeZone.Add(GameObject.Find("Interactive"));
            bridge.hideInSafeZone.Add(stimuli);

            var rayMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/ParqueVR/ZonaSegura/Materials/PVR_PointerRay.mat");
            foreach (var (name, hand, anchor, controller) in new[]
                     { ("Left", rig.leftHand, rig.leftController, OVRInput.Controller.LTouch),
                       ("Right", rig.rightHand, rig.rightController, OVRInput.Controller.RTouch) })
            {
                var p = new GameObject($"SafeZonePointer_{name}");
                p.transform.SetParent(go.transform, false);
                var line = p.AddComponent<LineRenderer>();
                line.widthMultiplier = 0.004f;
                line.sharedMaterial = rayMaterial;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.enabled = false;
                var pointer = p.AddComponent<MetaDwellPointer>();
                pointer.hand = hand;
                pointer.controllerAnchor = anchor;
                pointer.controller = controller;
                pointer.line = line;
                pointer.enabled = false; // solo en la zona segura
                bridge.pointers.Add(pointer);

                var side = name == "Left" ? ArmSide.Left : ArmSide.Right;
                bridge.gestures.Add(HoldGesture(go.transform, $"SafeZoneFist_{name}", hand, side, HandShape.Fist, 3f,
                    MatteMaterial("ZI_GestureSafeZone", SafeZoneBlue), square: false));
            }
        }

        static HandHoldGesture HoldGesture(Transform parent, string name, OVRHand hand, ArmSide side, HandShape shape, float seconds,
            Material material, bool square)
        {
            var g = new GameObject(name).AddComponent<HandHoldGesture>();
            g.transform.SetParent(parent, false);
            g.hand = hand;
            g.skeleton = hand.GetComponent<OVRSkeleton>();
            g.side = side;
            g.shape = shape;
            g.holdSeconds = seconds;
            g.ringMaterial = material;
            g.square = square;
            g.enabled = false; // lo activa quien lo usa, solo cuando corresponde
            return g;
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


        static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
