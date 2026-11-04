using System.Collections.Generic;
using System.IO;
using SafeZone.Ambience;
using SafeZone.Breathing;
using SafeZone.Interaction;
using SafeZone.Procedural;
using SafeZone.Rig;
using SafeZone.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Pal = SafeZone.SafeZonePalette;

namespace SafeZone.EditorTools
{
    internal class SafeZoneBuildOptions
    {
        public GameObject xrRigPrefab;
        public bool animateCanopies = true;
        public bool gazeDwell = true;
        public bool includeNeighborhood = true;
        public int seed = 1207;
        public BreathingMode startMode = BreathingMode.VisualElement;
        public string scenePath = "Assets/SafeZone/Scenes/ZonaSegura_Parque.unity";
    }

    /// <summary>
    /// Genera la escena completa «Zona Segura – Parque de barrio» en una escena NUEVA.
    /// No modifica Project Settings, XR Plug-in Management, Build Settings ni escenas existentes.
    ///
    /// Distribución (metros, el paciente en el origen mirando a +Z):
    ///   z = 0      banca del paciente (a la sombra del árbol grande de atrás)
    ///   z = 2.3    esfera de respiración a 1.25 m de altura, indicaciones encima
    ///   z = 3.7    macizo de flores que acompañan la respiración (Ejercicio 2)
    ///   z = 0.95   panel de control inclinado, a la altura del regazo
    ///   r 6–9 m    arbustos que dan sensación de resguardo (frente despejado)
    ///   r 10–35 m  árboles, juegos infantiles (frente-derecha), bancas, faroles
    ///   r 40–55 m  casas del barrio entre los árboles; colinas a 90–105 m
    /// </summary>
    internal static class SafeZoneParkBuilder
    {
        const string GeneratedRoot = "Assets/SafeZone/Generated";
        const string MeshFolder = GeneratedRoot + "/Meshes";

        static readonly Vector3 OrbPosition = new Vector3(0f, 1.25f, 2.3f);
        static readonly Vector3 FlowerBedCenter = new Vector3(0f, 0f, 3.7f);
        static readonly Vector3 PlazaCenter = new Vector3(0f, 0f, 1.2f);
        const float PlazaRadius = 5.2f;
        static readonly Vector3 PlaygroundCenter = new Vector3(6.8f, 0f, 11f);
        const float SunPitch = 38f, SunYaw = 35f;

        static System.Random rng;
        static Dictionary<string, Mesh> meshCache;
        static Mesh cube;
        static Mesh pole;
        static Font font;
        static Sprite uiSprite;
        static SafeZoneBuildOptions opt;

        struct Circle { public Vector2 c; public float r; public Circle(Vector2 c, float r) { this.c = c; this.r = r; } }
        static List<Circle> occupied;
        static List<Vector2> pathSamples;

        static readonly Vector3[] PathA =
        {
            new Vector3(-4.4f, 0f, 2.4f), new Vector3(-8f, 0f, 5.5f), new Vector3(-14f, 0f, 9f),
            new Vector3(-22f, 0f, 13f), new Vector3(-31f, 0f, 15f)
        };
        static readonly Vector3[] PathB =
        {
            new Vector3(4.4f, 0f, 2.8f), new Vector3(8.6f, 0f, 5.6f), new Vector3(11f, 0f, 9.5f),
            new Vector3(14f, 0f, 16f), new Vector3(19f, 0f, 26f), new Vector3(22f, 0f, 33f)
        };
        static readonly Vector3[] PathC =
        {
            new Vector3(0.6f, 0f, -3.6f), new Vector3(-1.5f, 0f, -8.5f), new Vector3(-8f, 0f, -12f),
            new Vector3(-18f, 0f, -14f), new Vector3(-31f, 0f, -15f)
        };

        // =================================================================== Entrada

        public static bool Build(SafeZoneBuildOptions options)
        {
            opt = options;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (File.Exists(opt.scenePath) &&
                !EditorUtility.DisplayDialog("Zona Segura VR",
                    "Ya existe " + opt.scenePath + ".\n¿Reemplazarla por una versión nueva?", "Reemplazar", "Cancelar"))
                return false;

            EnsureFolder("Assets/SafeZone/Scenes");
            EnsureFolder(MeshFolder);
            EnsureFolder(SafeZoneMaterialLibrary.Folder);

            rng = new System.Random(opt.seed);
            meshCache = new Dictionary<string, Mesh>();
            occupied = new List<Circle>();
            pathSamples = new List<Vector2>();
            dappleSpots = new List<Vector4>();
            SafeZoneMaterialLibrary.ResetCache();
            cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            pole = M("Pole_6", () => LowPolyMeshFactory.Cylinder("Pole_6", 6, 0.5f, 0.5f, 1f, false, true));
#if UNITY_2022_2_OR_NEWER
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                var root = new GameObject("ZonaSegura_Root").transform;

                Progress("Iluminación", 0.05f);
                SetupLighting(root);

                var env = Node("Environment", root, Vector3.zero).transform;
                Progress("Suelo y senderos", 0.12f); BuildGround(env);
                Progress("Zona del paciente", 0.2f);
                var patient = BuildPatientArea(root);
                Progress("Ejercicio de respiración", 0.28f);
                var controller = BuildBreathingExercise(root);
                Progress("Juegos infantiles", 0.36f); BuildPlayground(env);
                Progress("Bancas y mobiliario", 0.42f); BuildFurniture(env);
                Progress("Árboles", 0.5f); BuildTrees(env);
                Progress("Arbustos y flores", 0.62f); BuildBushesAndFlowers(env);
                if (opt.includeNeighborhood) { Progress("Barrio", 0.7f); BuildNeighborhood(env); }
                Progress("Horizonte y nubes", 0.78f); BuildHorizon(env);
                Progress("Luz entre las hojas", 0.84f); BuildLightDapples(env);
                Progress("Interfaz", 0.9f); BuildUI(root, controller);
                BuildAudio(root);

                var placer = patient.GetComponentInChildren<SeatedRigPlacer>();
                placer.addGazeDwell = opt.gazeDwell;
                if (opt.xrRigPrefab != null)
                {
                    var rig = (GameObject)PrefabUtility.InstantiatePrefab(opt.xrRigPrefab, scene);
                    rig.transform.SetPositionAndRotation(placer.transform.position, placer.transform.rotation);
                }

                MarkStatic(env);
                MarkStatic(patient.transform);
                MarkStatic(root.Find("BreathingExercise/BreathingFlowerBed"));

                EditorSceneManager.SaveScene(scene, opt.scenePath);
                AssetDatabase.SaveAssets();
                Selection.activeGameObject = root.gameObject;
                Debug.Log("[Zona Segura] Escena generada en " + opt.scenePath);
                return true;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        static void Progress(string label, float t)
        {
            EditorUtility.DisplayProgressBar("Zona Segura VR", "Construyendo: " + label, t);
        }

        // =================================================================== Utilidades

        static float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
        static T Pick<T>(IList<T> list) { return list[rng.Next(list.Count)]; }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Mesh M(string key, System.Func<Mesh> make)
        {
            Mesh m;
            if (meshCache.TryGetValue(key, out m)) return m;
            m = make();
            m.name = key;
            string path = MeshFolder + "/" + key + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(m, existing);
                Object.DestroyImmediate(m);
                m = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(m, path);
            }
            meshCache[key] = m;
            return m;
        }

        static Material Mat(string name, Color c) { return SafeZoneMaterialLibrary.Opaque("SZ_" + name, c); }

        static GameObject Node(string name, Transform parent, Vector3 localPos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Quaternion rot,
                               Vector3 scale, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        static GameObject Box(string name, Transform parent, Material mat, Vector3 pos, Vector3 euler, Vector3 size,
                              bool shadows = true)
        {
            return Part(name, parent, cube, mat, pos, Quaternion.Euler(euler), size, shadows);
        }

        static GameObject Pole(string name, Transform parent, Material mat, Vector3 from, Vector3 to, float radius,
                               bool shadows = true)
        {
            Vector3 d = to - from;
            return Part(name, parent, pole, mat, from, Quaternion.FromToRotation(Vector3.up, d),
                        new Vector3(radius * 2f, d.magnitude, radius * 2f), shadows);
        }

        static bool IsFree(Vector2 p, float radius, bool allowPlaza = false)
        {
            if (!allowPlaza && Vector2.Distance(p, new Vector2(PlazaCenter.x, PlazaCenter.z)) < PlazaRadius + radius)
                return false;
            for (int i = 0; i < occupied.Count; i++)
                if (Vector2.Distance(p, occupied[i].c) < occupied[i].r + radius) return false;
            for (int i = 0; i < pathSamples.Count; i++)
                if (Vector2.Distance(p, pathSamples[i]) < 1.1f + radius) return false;
            return true;
        }

        static void Occupy(Vector3 p, float r) { occupied.Add(new Circle(new Vector2(p.x, p.z), r)); }

        /// <summary>Ángulo (grados) respecto al frente del paciente (+Z).</summary>
        static float FrontAngle(Vector2 p) { return Mathf.Abs(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg); }

        static Vector2 RandomRing(float rMin, float rMax)
        {
            float a = R(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(R(rMin * rMin, rMax * rMax));
            return new Vector2(Mathf.Sin(a) * r, Mathf.Cos(a) * r);
        }

        static void MarkStatic(Transform t)
        {
            if (t == null) return;
            if (t.GetComponent<GentleSway>() != null || t.GetComponent<CloudDrift>() != null ||
                t.GetComponent<BreathingFlower>() != null || t.GetComponent<SeatedRigPlacer>() != null)
                return;
            if (t.GetComponent<Renderer>() != null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            for (int i = 0; i < t.childCount; i++) MarkStatic(t.GetChild(i));
        }

        static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        static System.Type FindType(string fullName)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        // =================================================================== Iluminación

        static void SetupLighting(Transform root)
        {
            var lighting = Node("Lighting", root, Vector3.zero).transform;
            var sunGo = new GameObject("Sun_WarmAfternoon");
            sunGo.transform.SetParent(lighting, false);
            sunGo.transform.rotation = Quaternion.Euler(SunPitch, SunYaw, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = SafeZoneMaterialLibrary.Current == SafeZoneMaterialLibrary.Pipeline.HDRP ? 20000f : 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.shadowBias = 0.06f;
            sun.shadowNormalBias = 0.5f;

            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.87f, 0.93f);
            RenderSettings.ambientEquatorColor = new Color(0.70f, 0.86f, 0.82f); // reflejo menta/turquesa
            RenderSettings.ambientGroundColor = new Color(0.55f, 0.60f, 0.50f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.86f, 0.91f, 0.90f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 150f;
            RenderSettings.skybox = SafeZoneMaterialLibrary.Skybox("SZ_Sky_TardeSuave", -sunGo.transform.forward);
        }

        static Vector3 LightFlat
        {
            get { return new Vector3(Mathf.Sin(SunYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(SunYaw * Mathf.Deg2Rad)); }
        }

        // =================================================================== Suelo

        static void BuildGround(Transform env)
        {
            var ground = Node("Ground", env, Vector3.zero).transform;

            Part("Ground_Grass", ground,
                M("Terrain_Park", () => LowPolyMeshFactory.Terrain("Terrain_Park", 130f, 28, 56, 32f, 7f, 0.7f, opt.seed)),
                Mat("Grass", Pal.Grass), Vector3.zero, Quaternion.identity, Vector3.one, false);

            Mesh patch = M("Disc_9", () => LowPolyMeshFactory.Disc("Disc_9", 9, 1f));
            var patches = Node("Lawn_Patches", ground, Vector3.zero).transform;
            Material deep = Mat("GrassDeep", Pal.GrassDeep);
            Material mint = Mat("GrassMint", Color.Lerp(Pal.Grass, Pal.Mint, 0.45f));
            for (int i = 0; i < 14; i++)
            {
                Vector2 p = RandomRing(8f, 28f);
                float s = R(2f, 4.5f);
                Part("Lawn_Patch_" + i, patches, patch, i % 2 == 0 ? deep : mint, new Vector3(p.x, 0.004f, p.y),
                     Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(s, 1f, s * R(0.6f, 1f)), false);
            }

            Part("Plaza_Sand", ground, M("Disc_24", () => LowPolyMeshFactory.Disc("Disc_24", 24, 1f)),
                 Mat("PlazaSand", Pal.Sand), PlazaCenter + Vector3.up * 0.01f, Quaternion.identity,
                 new Vector3(PlazaRadius, 1f, PlazaRadius), false);

            // Bordillo bajo de la plaza (piedras planas)
            var curb = Node("Plaza_Curb", ground, PlazaCenter).transform;
            Material stone = Mat("Stone", new Color(0.83f, 0.80f, 0.72f));
            int stones = 30;
            for (int i = 0; i < stones; i++)
            {
                float a = i * Mathf.PI * 2f / stones;
                Vector3 p = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * PlazaRadius;
                Box("Curb_" + i, curb, stone, p + Vector3.up * 0.03f, new Vector3(0f, a * Mathf.Rad2Deg, 0f),
                    new Vector3(1.05f, 0.07f, 0.22f), false);
            }

            var paths = Node("Paths", ground, Vector3.zero).transform;
            Material dirt = Mat("PathDirt", Pal.PathDirt);
            AddPath("Path_West", paths, PathA, dirt);
            AddPath("Path_ToPlayground", paths, PathB, dirt);
            AddPath("Path_Back", paths, PathC, dirt);
        }

        static void AddPath(string name, Transform parent, Vector3[] points, Material mat)
        {
            Part(name, parent, M(name, () => LowPolyMeshFactory.Ribbon(name, points, 1.8f, 8)), mat,
                 Vector3.up * 0.014f, Quaternion.identity, Vector3.one, false);
            foreach (var p in LowPolyMeshFactory.SampleCatmullRom(points, 6)) pathSamples.Add(new Vector2(p.x, p.z));
        }

        // =================================================================== Paciente

        static GameObject BuildPatientArea(Transform root)
        {
            var area = Node("PatientArea", root, Vector3.zero);
            BuildBench("PatientBench", area.transform, new Vector3(0f, 0f, 0.08f), 0f);
            Occupy(Vector3.zero, 1.5f);

            var anchor = Node("PatientAnchor", area.transform, Vector3.zero);
            var placer = anchor.AddComponent<SeatedRigPlacer>();
            placer.fadeMaterial = SafeZoneMaterialLibrary.UnlitTransparent("SZ_Fade", new Color(0.96f, 0.94f, 0.88f, 1f));

            var focus = Node("FocusPoint", area.transform, OrbPosition);
            placer.focusPoint = focus.transform;
            return area;
        }

        static GameObject BuildBench(string name, Transform parent, Vector3 pos, float yaw)
        {
            var b = Node(name, parent, pos, yaw).transform;
            Material wood = Mat("BenchWood", Pal.Wood);
            Material metal = Mat("MetalSage", Pal.MetalSage);
            for (int i = 0; i < 3; i++)
                Box("Seat_Slat_" + i, b, wood, new Vector3(0f, 0.45f, -0.14f + i * 0.14f), Vector3.zero,
                    new Vector3(1.7f, 0.04f, 0.12f));
            Box("Back_Slat_0", b, wood, new Vector3(0f, 0.64f, -0.25f), new Vector3(-12f, 0f, 0f), new Vector3(1.7f, 0.11f, 0.03f));
            Box("Back_Slat_1", b, wood, new Vector3(0f, 0.82f, -0.29f), new Vector3(-12f, 0f, 0f), new Vector3(1.7f, 0.11f, 0.03f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.76f;
                string side = s < 0 ? "L" : "R";
                Box("Leg_Front_" + side, b, metal, new Vector3(x, 0.215f, 0.17f), Vector3.zero, new Vector3(0.05f, 0.43f, 0.05f));
                Box("Leg_Back_" + side, b, metal, new Vector3(x, 0.47f, -0.25f), new Vector3(-12f, 0f, 0f), new Vector3(0.05f, 0.95f, 0.05f));
                Box("Seat_Support_" + side, b, metal, new Vector3(x, 0.42f, -0.03f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.46f));
                Box("Armrest_" + side, b, metal, new Vector3(x, 0.66f, -0.02f), Vector3.zero, new Vector3(0.06f, 0.04f, 0.42f));
                Box("Armrest_Post_" + side, b, metal, new Vector3(x, 0.55f, 0.15f), Vector3.zero, new Vector3(0.04f, 0.2f, 0.04f));
            }
            return b.gameObject;
        }

        // =================================================================== Respiración

        static BreathingController BuildBreathingExercise(Transform root)
        {
            var ex = Node("BreathingExercise", root, Vector3.zero).transform;

            var ctrlGo = Node("BreathingController", ex, Vector3.zero);
            var controller = ctrlGo.AddComponent<BreathingController>();
            controller.mode = opt.startMode;
            ctrlGo.AddComponent<TherapistShortcuts>().controller = controller;

            // ---- Ejercicio 1: esfera
            var orbGo = Node("BreathingOrb", ex, OrbPosition);
            var orb = orbGo.AddComponent<BreathingOrb>();
            var visual = Node("Orb_Visual", orbGo.transform, Vector3.zero).transform;
            Mesh sphere = M("Orb_Sphere", () => LowPolyMeshFactory.Icosphere("Orb_Sphere", 2, 0.5f, 0f, 0, Vector3.one));
            var shell = Part("Orb_Shell", visual, sphere,
                SafeZoneMaterialLibrary.Transparent("SZ_Orb_Shell", new Color(0.55f, 0.84f, 0.82f, 0.38f), true, 3000),
                Vector3.zero, Quaternion.identity, Vector3.one, false);
            var core = Part("Orb_Core", visual, sphere,
                SafeZoneMaterialLibrary.Transparent("SZ_Orb_Core", new Color(0.80f, 0.94f, 0.90f, 0.8f), true, 2990),
                Vector3.zero, Quaternion.Euler(20f, 30f, 0f), Vector3.one * 0.6f, false);
            float ringRadius = orb.inhaledSize * 0.5f + 0.035f;
            var ring = Part("Orb_GuideRing", orbGo.transform,
                M("GuideRing", () => LowPolyMeshFactory.Torus("GuideRing", 40, 6, 1f, 0.025f)),
                SafeZoneMaterialLibrary.Transparent("SZ_Orb_Ring", new Color(0.80f, 0.76f, 0.94f, 0.3f), false, 3001),
                Vector3.zero, Quaternion.identity, Vector3.one * ringRadius, false);
            orb.scaleTarget = visual;
            orb.shellRenderer = shell.GetComponent<Renderer>();
            orb.coreRenderer = core.GetComponent<Renderer>();
            orb.guideRingRenderer = ring.GetComponent<Renderer>();
            SetController(orb, controller);

            // ---- Ejercicio 2: macizo de flores
            var bed = Node("BreathingFlowerBed", ex, Vector3.zero).transform;
            BuildPlanter("Planter_Center", bed, FlowerBedCenter, 1.8f, 0.28f, controller, 19, 0.95f);
            BuildPlanter("Planter_Left", bed, new Vector3(-3.3f, 0f, 2.7f), 0.85f, 0.24f, controller, 6, 0.8f);
            BuildPlanter("Planter_Right", bed, new Vector3(3.3f, 0f, 2.7f), 0.85f, 0.24f, controller, 6, 0.8f);
            return controller;
        }

        static void SetController(BreathFollower follower, BreathingController controller)
        {
            var so = new SerializedObject(follower);
            so.FindProperty("controller").objectReferenceValue = controller;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildPlanter(string name, Transform parent, Vector3 center, float radius, float height,
                                 BreathingController controller, int flowers, float flowerScale)
        {
            var p = Node(name, parent, center).transform;
            Occupy(center, radius + 0.3f);
            Part("Planter_Stone", p, M("Planter_Ring", () => LowPolyMeshFactory.Cylinder("Planter_Ring", 14, 1f, 0.96f, 1f, false, true)),
                 Mat("PlanterStone", new Color(0.86f, 0.82f, 0.73f)), Vector3.zero, Quaternion.identity,
                 new Vector3(radius, height, radius));
            Part("Planter_Soil", p, M("Disc_14", () => LowPolyMeshFactory.Disc("Disc_14", 14, 1f)),
                 Mat("Soil", new Color(0.55f, 0.48f, 0.40f)), new Vector3(0f, height + 0.012f, 0f),
                 Quaternion.identity, new Vector3(radius * 0.9f, 1f, radius * 0.9f), false);

            Material[] petals =
            {
                Mat("Petal_Lavender", Pal.Lavender), Mat("Petal_Lilac", Pal.Lilac),
                Mat("Petal_Cream", Pal.Cream), Mat("Petal_Turquoise", Color.Lerp(Pal.SoftTurquoise, Color.white, 0.3f))
            };
            Material centerFlower = Mat("FlowerCenter", new Color(0.96f, 0.88f, 0.62f));

            for (int i = 0; i < flowers; i++)
            {
                Vector3 local;
                if (i == 0) local = Vector3.zero;
                else
                {
                    int ringIndex = i <= 6 ? 1 : 2;
                    int countInRing = ringIndex == 1 ? Mathf.Min(6, flowers - 1) : Mathf.Max(1, flowers - 7);
                    int k = ringIndex == 1 ? i - 1 : i - 7;
                    float rr = radius * (ringIndex == 1 ? 0.38f : 0.72f);
                    float a = (k + (ringIndex == 2 ? 0.5f : 0f)) * Mathf.PI * 2f / countInRing + R(-0.12f, 0.12f);
                    local = new Vector3(Mathf.Sin(a) * rr, 0f, Mathf.Cos(a) * rr);
                }
                local.y = height + 0.01f;
                float s = flowerScale * R(0.85f, 1.15f) * (i == 0 ? 1.25f : 1f);
                Transform[] petalPivots;
                var f = BuildFlower("BreathingFlower_" + (i + 1).ToString("00"), p, local, s, petals[i % petals.Length],
                                    centerFlower, i % 3 == 0 ? 6 : 5, 52f, out petalPivots);
                var bf = f.AddComponent<BreathingFlower>();
                bf.petals = petalPivots;
                bf.responsiveness = R(0.8f, 1f);
                bf.smoothTime = R(0.25f, 0.55f);
                SetController(bf, controller);
            }
        }

        static GameObject BuildFlower(string name, Transform parent, Vector3 pos, float scale, Material petalMat,
                                      Material centerMat, int petalCount, float openAngle, out Transform[] petalPivots)
        {
            var f = Node(name, parent, pos, R(0f, 360f));
            Material stem = Mat("Stem", new Color(0.48f, 0.62f, 0.46f));
            Mesh petal = M("Petal", () => LowPolyMeshFactory.Petal("Petal", 0.13f, 0.085f, 0.012f));
            float h = R(0.34f, 0.5f) * scale;

            Pole("Stem", f.transform, stem, Vector3.zero, new Vector3(R(-0.02f, 0.02f), h, R(-0.02f, 0.02f)), 0.011f * scale, false);
            Part("Leaf", f.transform, petal, stem, new Vector3(0f, h * 0.35f, 0f),
                 Quaternion.Euler(0f, R(0f, 360f), 0f) * Quaternion.Euler(62f, 0f, 0f), Vector3.one * scale * 0.9f, false);

            var head = Node("Head", f.transform, new Vector3(0f, h, 0f)).transform;
            head.localRotation = Quaternion.Euler(R(-8f, 8f), 0f, R(-8f, 8f));
            Part("Center", head, M("FlowerCenter_Ico", () => LowPolyMeshFactory.Icosphere("FlowerCenter_Ico", 0, 1f, 0.1f, 3, new Vector3(1f, 0.7f, 1f))),
                 centerMat, Vector3.zero, Quaternion.identity, Vector3.one * 0.032f * scale, false);

            petalPivots = new Transform[petalCount];
            for (int i = 0; i < petalCount; i++)
            {
                var pivot = Node("Petal_" + i, head, Vector3.zero).transform;
                pivot.localRotation = Quaternion.Euler(0f, 360f * i / petalCount, 0f) * Quaternion.Euler(openAngle, 0f, 0f);
                Part("PetalMesh", pivot, petal, petalMat, Vector3.zero, Quaternion.identity, Vector3.one * scale, false);
                petalPivots[i] = pivot;
            }
            return f;
        }

        // =================================================================== Juegos infantiles

        static void BuildPlayground(Transform env)
        {
            Occupy(PlaygroundCenter, 4.6f);
            float yaw = Mathf.Atan2(-PlaygroundCenter.x, -PlaygroundCenter.z) * Mathf.Rad2Deg;
            var pg = Node("Playground", env, PlaygroundCenter, yaw).transform;

            Part("Playground_Sand", pg, M("Disc_16", () => LowPolyMeshFactory.Disc("Disc_16", 16, 1f)),
                 Mat("PlaySand", new Color(0.91f, 0.85f, 0.72f)), Vector3.up * 0.016f, Quaternion.identity,
                 new Vector3(4.3f, 1f, 3.6f), false);

            Material frame = Mat("SwingFrame", new Color(0.50f, 0.74f, 0.74f));
            Material metal = Mat("MetalSage", Pal.MetalSage);
            Material wood = Mat("BenchWood", Pal.Wood);
            Material cream = Mat("PostCream", Pal.Cream);
            Material lavender = Mat("RoofLavender", new Color(0.72f, 0.68f, 0.86f));
            Material slide = Mat("SlideTurquoise", new Color(0.55f, 0.80f, 0.80f));
            Material deck = Mat("DeckSand", new Color(0.86f, 0.76f, 0.60f));

            // ---- Columpios
            var swings = Node("SwingSet", pg, new Vector3(-1.9f, 0f, 0.3f)).transform;
            const float top = 2.2f;
            Pole("TopBar", swings, frame, new Vector3(-1.5f, top, 0f), new Vector3(1.5f, top, 0f), 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.5f;
                Pole("Leg_A_" + s, swings, frame, new Vector3(x, 0f, -0.8f), new Vector3(x, top, 0f), 0.05f);
                Pole("Leg_B_" + s, swings, frame, new Vector3(x, 0f, 0.8f), new Vector3(x, top, 0f), 0.05f);
            }
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.7f : 0.7f;
                Box("Swing_Seat_" + i, swings, wood, new Vector3(x, 0.48f, 0f), Vector3.zero, new Vector3(0.48f, 0.04f, 0.2f));
                Pole("Chain_L_" + i, swings, metal, new Vector3(x - 0.21f, 0.48f, 0f), new Vector3(x - 0.21f, top, 0f), 0.008f, false);
                Pole("Chain_R_" + i, swings, metal, new Vector3(x + 0.21f, 0.48f, 0f), new Vector3(x + 0.21f, top, 0f), 0.008f, false);
            }

            // ---- Estructura con tobogán
            var tower = Node("PlayStructure", pg, new Vector3(1.6f, 0f, 0.4f)).transform;
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Pole("Post_" + ix + "_" + iz, tower, cream, new Vector3(ix * 0.6f, 0f, iz * 0.6f), new Vector3(ix * 0.6f, 2.4f, iz * 0.6f), 0.06f);
            Box("Platform", tower, deck, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(1.4f, 0.1f, 1.4f));
            Box("Rail_Back", tower, cream, new Vector3(0f, 1.5f, -0.6f), Vector3.zero, new Vector3(1.2f, 0.06f, 0.05f));
            Box("Rail_Front", tower, cream, new Vector3(0f, 1.5f, 0.6f), Vector3.zero, new Vector3(1.2f, 0.06f, 0.05f));
            Part("Roof", tower, M("Pyramid_4", () => LowPolyMeshFactory.Cylinder("Pyramid_4", 4, 1f, 0f, 1f, true, false)),
                 lavender, new Vector3(0f, 2.4f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(1.15f, 0.75f, 1.15f));

            Vector3 slideTop = new Vector3(0.7f, 1.05f, 0f), slideBottom = new Vector3(2.5f, 0.15f, 0f);
            Vector3 mid = (slideTop + slideBottom) * 0.5f;
            float len = Vector3.Distance(slideTop, slideBottom);
            float tilt = Mathf.Atan2(slideTop.y - slideBottom.y, slideBottom.x - slideTop.x) * Mathf.Rad2Deg;
            Box("Slide", tower, slide, mid, new Vector3(0f, 0f, -tilt), new Vector3(len, 0.05f, 0.55f));
            Box("Slide_Side_L", tower, slide, mid + new Vector3(0f, 0.07f, -0.29f), new Vector3(0f, 0f, -tilt), new Vector3(len, 0.14f, 0.04f));
            Box("Slide_Side_R", tower, slide, mid + new Vector3(0f, 0.07f, 0.29f), new Vector3(0f, 0f, -tilt), new Vector3(len, 0.14f, 0.04f));

            for (int i = 0; i < 4; i++)
            {
                float y = 0.22f + i * 0.24f;
                Box("Ladder_Rung_" + i, tower, wood, new Vector3(Mathf.Lerp(-0.95f, -0.7f, y / 1.05f), y, 0f), Vector3.zero,
                    new Vector3(0.05f, 0.04f, 0.5f));
            }
            Pole("Ladder_Rail_L", tower, cream, new Vector3(-0.95f, 0f, -0.27f), new Vector3(-0.7f, 1.05f, -0.27f), 0.035f);
            Pole("Ladder_Rail_R", tower, cream, new Vector3(-0.95f, 0f, 0.27f), new Vector3(-0.7f, 1.05f, 0.27f), 0.035f);

            // ---- Balancín
            var seesaw = Node("Seesaw", pg, new Vector3(0.2f, 0f, -2.4f), 10f).transform;
            Box("Base", seesaw, metal, new Vector3(0f, 0.18f, 0f), Vector3.zero, new Vector3(0.25f, 0.36f, 0.3f));
            Box("Plank", seesaw, frame, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0f, 7f), new Vector3(2.6f, 0.06f, 0.26f));
            Pole("Handle_L", seesaw, metal, new Vector3(-1.0f, 0.28f, 0f), new Vector3(-1.0f, 0.55f, 0f), 0.02f, false);
            Pole("Handle_R", seesaw, metal, new Vector3(1.0f, 0.52f, 0f), new Vector3(1.0f, 0.8f, 0f), 0.02f, false);

            // ---- Borde de madera del arenero
            int borders = 18;
            for (int i = 0; i < borders; i++)
            {
                float a = i * Mathf.PI * 2f / borders;
                Box("SandEdge_" + i, pg, wood, new Vector3(Mathf.Sin(a) * 4.3f, 0.06f, Mathf.Cos(a) * 3.6f),
                    new Vector3(0f, a * Mathf.Rad2Deg + 90f, 0f), new Vector3(0.12f, 0.12f, 1.4f), false);
            }
        }

        // =================================================================== Mobiliario

        static void BuildFurniture(Transform env)
        {
            var benches = Node("Benches", env, Vector3.zero).transform;
            PlaceBench(benches, "Bench_PathWest", new Vector3(-7.4f, 0f, 3.0f), new Vector3(-9.5f, 0f, 7f));
            PlaceBench(benches, "Bench_PathEast", new Vector3(7.6f, 0f, 1.6f), new Vector3(10f, 0f, 6f));
            PlaceBench(benches, "Bench_Playground", new Vector3(3.4f, 0f, 9.4f), PlaygroundCenter);
            PlaceBench(benches, "Bench_Back", new Vector3(3.4f, 0f, -5.8f), new Vector3(0f, 0f, -9f));

            var props = Node("ParkProps", env, Vector3.zero).transform;
            Material metal = Mat("MetalSage", Pal.MetalSage);
            Material cream = Mat("PostCream", Pal.Cream);
            Material olive = Mat("BinOlive", Color.Lerp(Pal.SoftOlive, Pal.MetalSage, 0.4f));
            Vector3[] lamps = { new Vector3(-5.6f, 0f, 4.4f), new Vector3(5.8f, 0f, 4.2f), new Vector3(-2.2f, 0f, -5.2f), new Vector3(9.6f, 0f, 13.5f) };
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = Node("LampPost_" + i, props, lamps[i]).transform;
                Occupy(lamps[i], 0.6f);
                Pole("Pole", l, metal, Vector3.zero, new Vector3(0f, 3.2f, 0f), 0.05f);
                Box("Lantern", l, cream, new Vector3(0f, 3.35f, 0f), Vector3.zero, new Vector3(0.24f, 0.3f, 0.24f));
                Part("Cap", l, M("Pyramid_4", () => LowPolyMeshFactory.Cylinder("Pyramid_4", 4, 1f, 0f, 1f, true, false)),
                     metal, new Vector3(0f, 3.5f, 0f), Quaternion.Euler(0f, 45f, 0f), new Vector3(0.22f, 0.14f, 0.22f));
            }
            Mesh bin = M("Bin_8", () => LowPolyMeshFactory.Cylinder("Bin_8", 8, 0.5f, 0.55f, 1f, false, true));
            Vector3[] bins = { new Vector3(-6.4f, 0f, 1.9f), new Vector3(8.6f, 0f, 2.8f) };
            for (int i = 0; i < bins.Length; i++)
            {
                Occupy(bins[i], 0.5f);
                Part("TrashBin_" + i, props, bin, olive, bins[i], Quaternion.identity, new Vector3(0.45f, 0.85f, 0.45f));
            }

            // Mesa de picnic detrás, a la izquierda
            var table = Node("PicnicTable", props, new Vector3(-9.5f, 0f, -3f), 20f).transform;
            Occupy(table.localPosition, 1.6f);
            Material wood = Mat("BenchWood", Pal.Wood);
            Box("Top", table, wood, new Vector3(0f, 0.75f, 0f), Vector3.zero, new Vector3(1.8f, 0.05f, 0.8f));
            Box("Seat_A", table, wood, new Vector3(0f, 0.45f, -0.65f), Vector3.zero, new Vector3(1.8f, 0.04f, 0.3f));
            Box("Seat_B", table, wood, new Vector3(0f, 0.45f, 0.65f), Vector3.zero, new Vector3(1.8f, 0.04f, 0.3f));
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Frame_" + s, table, metal, new Vector3(s * 0.75f, 0.37f, 0f), Vector3.zero, new Vector3(0.05f, 0.74f, 0.06f));
                Box("FrameBase_" + s, table, metal, new Vector3(s * 0.75f, 0.42f, 0f), Vector3.zero, new Vector3(0.05f, 0.04f, 1.6f));
            }
        }

        static void PlaceBench(Transform parent, string name, Vector3 pos, Vector3 lookAt)
        {
            Vector3 d = lookAt - pos;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            BuildBench(name, parent, pos, yaw);
            Occupy(pos, 1.3f);
        }

        // =================================================================== Árboles

        static Material[] canopyMats;
        static List<Vector4> dappleSpots = new List<Vector4>(); // x, z, radio, cantidad

        static void BuildTrees(Transform env)
        {
            var trees = Node("Trees", env, Vector3.zero).transform;
            canopyMats = new[]
            {
                Mat("Canopy_Sage", Pal.Sage), Mat("Canopy_Olive", Color.Lerp(Pal.SoftOlive, Pal.Sage, 0.3f)),
                Mat("Canopy_Mint", Color.Lerp(Pal.Mint, Pal.Sage, 0.45f)), Mat("Canopy_Deep", Pal.GrassDeep)
            };

            // Árbol grande cuya sombra cubre la banca del paciente (luz desde atrás-izquierda).
            BuildBroadleaf("Tree_ShadeOverBench", trees, new Vector3(-6.6f, 0f, -8.9f), 5.2f, 3.0f, 26);
            // Marco visual: árboles grandes a los lados y detrás.
            BuildBroadleaf("Tree_Large_Left", trees, new Vector3(-8.6f, 0f, 8.8f), 5f, 3f, 5);
            BuildBroadleaf("Tree_Large_Right", trees, new Vector3(9.6f, 0f, -1.0f), 4.6f, 2.8f, 5);
            BuildBroadleaf("Tree_Back_Right", trees, new Vector3(4.2f, 0f, -9.2f), 4.4f, 2.7f, 5);
            BuildBroadleaf("Tree_Back_Left", trees, new Vector3(-11.8f, 0f, -6f), 4.8f, 2.9f, 5);
            BuildBroadleaf("Tree_Front_Far_L", trees, new Vector3(-4.5f, 0f, 16.5f), 5.5f, 3.2f, 5);
            BuildBroadleaf("Tree_Front_Far_C", trees, new Vector3(1.5f, 0f, 20f), 6f, 3.4f, 5);
            BuildBroadleaf("Tree_Front_Far_R", trees, new Vector3(16f, 0f, 11f), 5f, 3f, 5);

            int placed = 0, attempts = 0;
            while (placed < 46 && attempts++ < 3000)
            {
                Vector2 p = RandomRing(10f, 36f);
                float r = p.magnitude;
                if (FrontAngle(p) < 26f && r < 16f) continue; // ventana despejada al frente
                if (!IsFree(p, 2.4f)) continue;
                Vector3 pos = new Vector3(p.x, 0f, p.y);
                if (rng.NextDouble() < 0.22) BuildConifer("Tree_Conifer_" + placed, trees, pos, R(4f, 7f));
                else BuildBroadleaf("Tree_" + placed, trees, pos, R(3.4f, 5.6f), R(2f, 3.1f), rng.NextDouble() < 0.35 ? 3 : 0);
                placed++;
            }
        }

        static void BuildBroadleaf(string name, Transform parent, Vector3 pos, float height, float canopy, int dappleCount)
        {
            Occupy(pos, Mathf.Min(canopy * 0.8f, 2.4f));
            if (dappleCount > 0)
            {
                // Centro de la sombra de la copa en el suelo, según la dirección del sol.
                float crownHeight = height + canopy * 0.55f;
                Vector3 shadow = pos + LightFlat * (crownHeight / Mathf.Tan(SunPitch * Mathf.Deg2Rad));
                dappleSpots.Add(new Vector4(shadow.x, shadow.z, canopy * 0.9f, dappleCount));
            }
            var t = Node(name, parent, pos, R(0f, 360f)).transform;
            Material trunk = Mat("Trunk", Pal.Trunk);
            float tr = 0.12f + height * 0.035f;
            Part("Trunk", t, M("Trunk_Taper", () => LowPolyMeshFactory.Cylinder("Trunk_Taper", 6, 0.5f, 0.32f, 1f, false, true)),
                 trunk, Vector3.zero, Quaternion.identity, new Vector3(tr * 2f, height + canopy * 0.3f, tr * 2f));
            Pole("Branch_A", t, trunk, new Vector3(0f, height * 0.6f, 0f), new Vector3(canopy * 0.45f, height + 0.3f, 0.2f), tr * 0.45f);
            Pole("Branch_B", t, trunk, new Vector3(0f, height * 0.7f, 0f), new Vector3(-canopy * 0.4f, height + 0.4f, -0.3f), tr * 0.4f);

            var crown = Node("Canopy", t, new Vector3(0f, height, 0f)).transform;
            if (opt.animateCanopies)
            {
                var sway = crown.gameObject.AddComponent<GentleSway>();
                sway.amplitudeDegrees = R(0.4f, 0.8f);
                sway.periodSeconds = R(7f, 10f);
            }
            int variant = rng.Next(5);
            Mesh blob = M("Canopy_v" + variant, () =>
                LowPolyMeshFactory.Icosphere("Canopy_v" + variant, 1, 1f, 0.16f, 100 + variant, Vector3.one));
            Material main = Pick(canopyMats);
            Part("Leaves_Main", crown, blob, main, new Vector3(0f, canopy * 0.55f, 0f),
                 Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(canopy, canopy * 0.82f, canopy));
            int extras = 2 + rng.Next(2);
            for (int i = 0; i < extras; i++)
            {
                float a = i * Mathf.PI * 2f / extras + R(-0.4f, 0.4f);
                Vector3 off = new Vector3(Mathf.Cos(a) * canopy * 0.62f, canopy * R(0.25f, 0.5f), Mathf.Sin(a) * canopy * 0.62f);
                float s = canopy * R(0.55f, 0.72f);
                Part("Leaves_" + i, crown, blob, rng.NextDouble() < 0.6 ? main : Pick(canopyMats), off,
                     Quaternion.Euler(R(0f, 360f), R(0f, 360f), 0f), new Vector3(s, s * 0.85f, s));
            }
        }

        static void BuildConifer(string name, Transform parent, Vector3 pos, float height)
        {
            Occupy(pos, 1.6f);
            var t = Node(name, parent, pos, R(0f, 360f)).transform;
            Pole("Trunk", t, Mat("Trunk", Pal.Trunk), Vector3.zero, new Vector3(0f, height * 0.3f, 0f), 0.14f);
            Mesh cone = M("Cone_7", () => LowPolyMeshFactory.Cylinder("Cone_7", 7, 1f, 0f, 1f, true, false));
            Material m = Mat("Conifer", new Color(0.46f, 0.60f, 0.50f));
            var crown = Node("Canopy", t, Vector3.zero).transform;
            if (opt.animateCanopies) crown.gameObject.AddComponent<GentleSway>().amplitudeDegrees = 0.35f;
            float w = height * 0.32f;
            for (int i = 0; i < 3; i++)
            {
                float y = height * (0.22f + i * 0.22f);
                float s = w * (1f - i * 0.25f);
                Part("Tier_" + i, crown, cone, m, new Vector3(0f, y, 0f), Quaternion.Euler(0f, i * 25f, 0f),
                     new Vector3(s, height * 0.42f, s));
            }
        }

        // =================================================================== Arbustos y flores

        static void BuildBushesAndFlowers(Transform env)
        {
            var bushes = Node("Bushes", env, Vector3.zero).transform;
            var flowers = Node("Flowers_Decorative", env, Vector3.zero).transform;
            Material[] leaf =
            {
                Mat("Bush_Mint", Color.Lerp(Pal.Mint, Pal.GrassDeep, 0.35f)), Mat("Bush_Sage", Pal.Sage),
                Mat("Bush_Deep", Pal.GrassDeep), Mat("Bush_Olive", Color.Lerp(Pal.SoftOlive, Pal.Sage, 0.5f))
            };
            Material[] blossom =
            {
                Mat("Blossom_Lilac", Pal.Lilac), Mat("Blossom_Lavender", Pal.Lavender), Mat("Blossom_Cream", Pal.Cream)
            };
            Material[] petals = { Mat("Petal_Lavender", Pal.Lavender), Mat("Petal_Lilac", Pal.Lilac), Mat("Petal_Cream", Pal.Cream) };
            Material center = Mat("FlowerCenter", new Color(0.96f, 0.88f, 0.62f));
            Mesh blossomMesh = M("Blossom_Ico", () => LowPolyMeshFactory.Icosphere("Blossom_Ico", 0, 1f, 0.1f, 9, Vector3.one));

            var bushPositions = new List<Vector3>();
            int placed = 0, attempts = 0;
            while (placed < 70 && attempts++ < 4000)
            {
                Vector2 p = RandomRing(6f, 10f);
                float front = FrontAngle(p);
                if (front < 32f) continue;                      // frente abierto
                if (front < 70f && rng.NextDouble() < 0.5) continue; // laterales algo más ralos
                if (!IsFree(p, 0.7f)) continue;
                float size = R(0.55f, 1.05f) * (front > 110f ? 1.2f : 1f); // más resguardo detrás
                Vector3 pos = new Vector3(p.x, 0f, p.y);
                BuildBush("Bush_" + placed, bushes, pos, size, leaf, rng.NextDouble() < 0.3 ? blossom : null, blossomMesh);
                bushPositions.Add(pos);
                placed++;
            }
            // Algunos arbustos sueltos más lejos, junto a senderos y árboles
            attempts = 0;
            while (placed < 110 && attempts++ < 3000)
            {
                Vector2 p = RandomRing(11f, 30f);
                if (FrontAngle(p) < 20f && p.magnitude < 15f) continue;
                if (!IsFree(p, 0.8f)) continue;
                BuildBush("Bush_" + placed, bushes, new Vector3(p.x, 0f, p.y), R(0.6f, 1.2f), leaf,
                          rng.NextDouble() < 0.25 ? blossom : null, blossomMesh);
                placed++;
            }

            // Grupos de flores decorativas al pie de los arbustos (lado que mira al paciente)
            for (int g = 0; g < 22 && bushPositions.Count > 0; g++)
            {
                Vector3 b = Pick(bushPositions);
                Vector3 toCenter = (-b).normalized;
                Vector3 c = b + toCenter * R(1.0f, 1.5f);
                int n = 2 + rng.Next(3);
                for (int i = 0; i < n; i++)
                {
                    Vector3 pos = c + new Vector3(R(-0.4f, 0.4f), 0f, R(-0.4f, 0.4f));
                    Transform[] unused;
                    BuildFlower("Flower_" + g + "_" + i, flowers, pos, R(0.75f, 1f), Pick(petals), center,
                                5 + rng.Next(2), R(48f, 60f), out unused);
                }
            }
        }

        static void BuildBush(string name, Transform parent, Vector3 pos, float size, Material[] leaf,
                              Material[] blossom, Mesh blossomMesh)
        {
            Occupy(pos, size * 0.8f);
            var b = Node(name, parent, pos, R(0f, 360f)).transform;
            int variant = rng.Next(4);
            Mesh m = M("Bush_v" + variant, () =>
                LowPolyMeshFactory.Icosphere("Bush_v" + variant, 1, 1f, 0.2f, 200 + variant, new Vector3(1f, 0.75f, 1f)));
            Material mat = Pick(leaf);
            Part("Bush_Main", b, m, mat, new Vector3(0f, size * 0.55f, 0f), Quaternion.identity, Vector3.one * size);
            if (rng.NextDouble() < 0.6)
                Part("Bush_Side", b, m, Pick(leaf), new Vector3(size * 0.7f, size * 0.38f, size * 0.2f),
                     Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * size * 0.65f);

            if (blossom == null) return;
            Material bm = Pick(blossom);
            for (int i = 0; i < 7; i++)
            {
                Vector3 dir = new Vector3(R(-1f, 1f), R(0.25f, 1f), R(-1f, 1f)).normalized;
                Vector3 p = new Vector3(dir.x, dir.y * 0.75f, dir.z) * size * 0.95f + new Vector3(0f, size * 0.55f, 0f);
                Part("Blossom_" + i, b, blossomMesh, bm, p, Quaternion.identity, Vector3.one * size * 0.09f, false);
            }
        }

        // =================================================================== Barrio y horizonte

        static void BuildNeighborhood(Transform env)
        {
            var hood = Node("Neighborhood", env, Vector3.zero).transform;
            Material[] walls =
            {
                Mat("Wall_Cream", Pal.Cream), Mat("Wall_Sand", Pal.Sand),
                Mat("Wall_Sky", new Color(0.80f, 0.88f, 0.90f)), Mat("Wall_Mint", new Color(0.82f, 0.90f, 0.84f)),
                Mat("Wall_Lilac", new Color(0.88f, 0.84f, 0.90f))
            };
            Material[] roofs = { Mat("Roof_SageGray", new Color(0.55f, 0.61f, 0.60f)), Mat("Roof_LilacGray", new Color(0.62f, 0.59f, 0.68f)) };
            Material glass = Mat("Window", new Color(0.64f, 0.75f, 0.80f));
            Material door = Mat("Door", Color.Lerp(Pal.Wood, Pal.Trunk, 0.4f));
            Mesh gable = M("GableRoof", () => LowPolyMeshFactory.GableRoof("GableRoof"));

            int count = 16;
            for (int i = 0; i < count; i++)
            {
                float a = (i + R(-0.25f, 0.25f)) * Mathf.PI * 2f / count;
                float r = R(42f, 54f);
                Vector3 pos = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                float yaw = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                var h = Node("House_" + i, hood, pos, yaw).transform;
                bool block = rng.NextDouble() < 0.2;
                float w = R(6f, 9f), d = R(6f, 8f), ht = block ? R(8f, 10f) : R(3.6f, 5.2f);
                Box("Walls", h, Pick(walls), new Vector3(0f, ht * 0.5f, 0f), Vector3.zero, new Vector3(w, ht, d));
                if (block)
                    Box("FlatRoof", h, Pick(roofs), new Vector3(0f, ht + 0.15f, 0f), Vector3.zero, new Vector3(w + 0.3f, 0.3f, d + 0.3f));
                else
                    Part("Roof", h, gable, Pick(roofs), new Vector3(0f, ht, 0f), Quaternion.identity, new Vector3(w + 0.6f, R(1.6f, 2.4f), d + 0.6f));

                int floors = block ? 3 : 1;
                int cols = Mathf.Max(2, Mathf.FloorToInt(w / 2.4f));
                for (int f = 0; f < floors; f++)
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -w * 0.5f + (c + 0.5f) * w / cols;
                        if (f == 0 && c == cols / 2) continue;
                        Box("Window_" + f + "_" + c, h, glass, new Vector3(x, 1.6f + f * 2.8f, d * 0.5f + 0.02f), Vector3.zero,
                            new Vector3(0.9f, 1.0f, 0.06f), false);
                    }
                Box("Door", h, door, new Vector3((cols / 2 + 0.5f) * w / cols - w * 0.5f, 1.0f, d * 0.5f + 0.02f), Vector3.zero,
                    new Vector3(1.0f, 2.0f, 0.06f), false);
            }
        }

        static void BuildHorizon(Transform env)
        {
            var hills = Node("Horizon_Hills", env, Vector3.zero).transform;
            Material[] hm = { Mat("Hill_Sage", Color.Lerp(Pal.Sage, Pal.PastelSky, 0.15f)), Mat("Hill_Olive", Color.Lerp(Pal.SoftOlive, Pal.Sage, 0.5f)), Mat("Hill_Mint", Color.Lerp(Pal.Mint, Pal.Sage, 0.5f)) };
            Mesh hill = M("Hill_Ico", () => LowPolyMeshFactory.Icosphere("Hill_Ico", 1, 1f, 0.1f, 77, Vector3.one));
            for (int i = 0; i < 14; i++)
            {
                float a = (i + R(-0.3f, 0.3f)) * Mathf.PI * 2f / 14;
                float r = R(92f, 110f);
                Part("Hill_" + i, hills, hill, Pick(hm), new Vector3(Mathf.Sin(a) * r, -2f, Mathf.Cos(a) * r),
                     Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(R(20f, 32f), R(7f, 13f), R(14f, 22f)), false);
            }

            var sky = Node("Sky_Clouds", env, Vector3.zero).transform;
            Material cloud = Mat("Cloud", new Color(0.99f, 0.98f, 0.95f));
            Mesh cm = M("Cloud_Ico", () => LowPolyMeshFactory.Icosphere("Cloud_Ico", 1, 1f, 0.12f, 55, new Vector3(1f, 0.55f, 1f)));
            for (int i = 0; i < 8; i++)
            {
                float a = R(-100f, 100f) * Mathf.Deg2Rad;
                float r = R(75f, 115f);
                var c = Node("Cloud_" + i, sky, new Vector3(Mathf.Sin(a) * r, R(34f, 48f), Mathf.Cos(a) * r)).transform;
                var drift = c.gameObject.AddComponent<CloudDrift>();
                drift.speed = R(0.15f, 0.3f);
                drift.wrapDistance = 150f;
                int n = 3 + rng.Next(3);
                for (int k = 0; k < n; k++)
                {
                    float s = R(4f, 8f);
                    Part("Puff_" + k, c, cm, cloud, new Vector3(k * s * 0.9f - n * s * 0.4f, R(-0.5f, 1.5f), R(-2f, 2f)),
                         Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * s, false);
                }
            }
        }

        // =================================================================== Luz entre las hojas

        static void BuildLightDapples(Transform env)
        {
            var dapples = Node("LightDapples", env, Vector3.zero).transform;
            Material m = SafeZoneMaterialLibrary.UnlitTransparent("SZ_LightDapple", new Color(1f, 0.97f, 0.80f, 0.16f));
            Mesh disc = M("Disc_8", () => LowPolyMeshFactory.Disc("Disc_8", 8, 0.5f));

            int index = 0;
            foreach (Vector4 spot in dappleSpots)
            {
                for (int i = 0; i < (int)spot.w; i++)
                {
                    Vector2 off = RandomRing(0f, spot.z);
                    Vector3 p = new Vector3(spot.x + off.x * 1.3f, 0f, spot.y + off.y);
                    bool onPlaza = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(PlazaCenter.x, PlazaCenter.z)) < PlazaRadius;
                    float s = R(0.35f, 1.0f);
                    Part("Dapple_" + index++, dapples, disc, m, new Vector3(p.x, onPlaza ? 0.024f : 0.02f, p.z),
                         Quaternion.Euler(0f, SunYaw + R(-20f, 20f), 0f), new Vector3(s * R(0.5f, 0.8f), 1f, s), false);
                }
            }
        }

        // =================================================================== Interfaz

        static void BuildUI(Transform root, BreathingController controller)
        {
            var ui = Node("UI", root, Vector3.zero).transform;
            BuildEventSystem(ui);

            // ---- Indicaciones sobre la esfera
            var phaseCanvas = WorldCanvas("PhaseCanvas", ui, OrbPosition + new Vector3(0f, 0.56f, 0.05f), Vector3.zero, new Vector2(1100f, 330f), 0.001f);
            Img("Backdrop", phaseCanvas, Vector2.zero, new Vector2(760f, 310f), new Color(0.97f, 0.95f, 0.89f, 0.55f));
            var phaseGroupGo = Rect("PhaseGroup", phaseCanvas, new Vector2(0f, 62f), new Vector2(1000f, 140f));
            var phaseGroup = phaseGroupGo.gameObject.AddComponent<CanvasGroup>();
            phaseGroup.interactable = phaseGroup.blocksRaycasts = false;
            var phaseText = Label("PhaseText", phaseGroupGo, Vector2.zero, new Vector2(1000f, 140f), "Respira con calma", 100, FontStyle.Bold);

            var bar = Rect("CycleBar", phaseCanvas, new Vector2(0f, -32f), new Vector2(620f, 22f));
            var track = bar.gameObject.AddComponent<Image>();
            track.sprite = uiSprite; track.type = Image.Type.Sliced; track.raycastTarget = false;
            track.color = new Color(0.20f, 0.30f, 0.30f, 0.12f);
            var barGroup = bar.gameObject.AddComponent<CanvasGroup>();
            barGroup.alpha = 0f; barGroup.interactable = barGroup.blocksRaycasts = false;

            var subtitle = Label("SubtitleText", phaseCanvas, new Vector2(0f, -96f), new Vector2(1000f, 64f),
                                 "Cuando quieras, pulsa «Comenzar»", 44, FontStyle.Normal);
            subtitle.color = new Color(Pal.TextDark.r, Pal.TextDark.g, Pal.TextDark.b, 0.85f);

            // ---- Panel de control: bajo, a 1.1 m, inclinado hacia el paciente (0.7 m de ancho, queda bajo la línea de visión)
            var panel = WorldCanvas("ControlCanvas", ui, new Vector3(0f, 0.72f, 1.1f), new Vector3(38f, 0f, 0f), new Vector2(1000f, 420f), 0.0007f);
            Img("Panel", panel, Vector2.zero, new Vector2(1000f, 420f), new Color(0.97f, 0.95f, 0.89f, 0.9f));

            Color normal = new Color(0.95f, 0.93f, 0.86f);
            var mVisual = MakeButton("Mode_Sphere", panel, new Vector2(-290f, 105f), new Vector2(270f, 100f), "Esfera", 42, normal);
            var mEnv = MakeButton("Mode_Park", panel, new Vector2(0f, 105f), new Vector2(270f, 100f), "Parque", 42, normal);
            var mBoth = MakeButton("Mode_Both", panel, new Vector2(290f, 105f), new Vector2(270f, 100f), "Ambos", 42, normal);

            var primary = MakeButton("Button_StartPause", panel, new Vector2(-280f, -78f), new Vector2(380f, 150f), "Comenzar", 54,
                                     new Color(0.62f, 0.86f, 0.76f));
            var restart = MakeButton("Button_RestartCycle", panel, new Vector2(65f, -78f), new Vector2(250f, 150f), "Reiniciar\nciclo", 38, normal);
            var stop = MakeButton("Button_Finish", panel, new Vector2(345f, -78f), new Vector2(250f, 150f), "Terminar", 42,
                                  new Color(0.86f, 0.81f, 0.92f));

            var breathingUI = ui.gameObject.AddComponent<BreathingUI>();
            breathingUI.controller = controller;
            breathingUI.phaseText = phaseText;
            breathingUI.subtitleText = subtitle;
            breathingUI.phaseGroup = phaseGroup;
            breathingUI.cycleBar = bar;
            breathingUI.cycleBarGroup = barGroup;
            breathingUI.barSprite = uiSprite;
            breathingUI.primaryButton = primary;
            breathingUI.primaryLabel = primary.GetComponentInChildren<Text>();
            breathingUI.restartButton = restart;
            breathingUI.stopButton = stop;
            breathingUI.modeButtons = new[] { mVisual, mEnv, mBoth };
            breathingUI.modeNormalColor = normal;

            SetLayerRecursive(phaseCanvas.gameObject, 5);
            SetLayerRecursive(panel.gameObject, 5);
        }

        static void BuildEventSystem(Transform parent)
        {
            var es = new GameObject("EventSystem");
            es.transform.SetParent(parent, false);
            es.AddComponent<EventSystem>();

            System.Type module = FindType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
            if (module == null) module = FindType("UnityEngine.InputSystem.UI.InputSystemUIInputModule");
#if ENABLE_LEGACY_INPUT_MANAGER
            if (module == null) module = typeof(StandaloneInputModule);
#endif
            if (module != null) es.AddComponent(module);
            else Debug.LogWarning("[Zona Segura] No se encontró un módulo de entrada de UI; añade uno al EventSystem.");
        }

        static RectTransform WorldCanvas(string name, Transform parent, Vector3 pos, Vector3 euler, Vector2 sizePx, float metersPerPixel)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.position = pos;
            rt.rotation = Quaternion.Euler(euler);
            rt.sizeDelta = sizePx;
            rt.localScale = Vector3.one * metersPerPixel;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;
            scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            System.Type tracked = FindType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster");
            if (tracked != null) go.AddComponent(tracked);
            go.AddComponent<WorldCanvasCameraBinder>();
            return rt;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        static Image Img(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            var img = Rect(name, parent, pos, size).gameObject.AddComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Text Label(string name, Transform parent, Vector2 pos, Vector2 size, string text, int fontSize, FontStyle style)
        {
            var t = Rect(name, parent, pos, size).gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Pal.TextDark;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, string text, int fontSize, Color color)
        {
            var img = Rect(name, parent, pos, size).gameObject.AddComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.98f, 0.97f);
            colors.pressedColor = new Color(0.82f, 0.90f, 0.88f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.2f;
            button.colors = colors;

            Label("Label", img.transform, Vector2.zero, size - new Vector2(20f, 10f), text, fontSize, FontStyle.Bold);

            var fill = Rect("DwellFill", img.transform, Vector2.zero, Vector2.zero);
            fill.anchorMin = new Vector2(0.06f, 0f);
            fill.anchorMax = new Vector2(0.94f, 0f);
            fill.pivot = new Vector2(0.5f, 0f);
            fill.anchoredPosition = new Vector2(0f, 10f);
            fill.sizeDelta = new Vector2(0f, 12f);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = uiSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            fillImg.color = new Color(0.33f, 0.66f, 0.68f, 0.95f);
            fillImg.raycastTarget = false;
            fillImg.enabled = false;

            var dwell = img.gameObject.AddComponent<DwellTarget>();
            dwell.button = button;
            dwell.fillImage = fillImg;
            return button;
        }

        // =================================================================== Audio

        static void BuildAudio(Transform root)
        {
            var audio = Node("Audio", root, Vector3.zero).transform;
            var amb = Node("AmbientAudio", audio, Vector3.zero);
            var src = amb.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.volume = 0f;
            amb.AddComponent<AmbientAudioFader>();

            var cues = Node("BreathingAudioCues", audio, Vector3.zero);
            var cs = cues.AddComponent<AudioSource>();
            cs.playOnAwake = false;
            cues.AddComponent<BreathingAudioCues>();
        }
    }
}
