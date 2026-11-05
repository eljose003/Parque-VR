using System;
using System.Collections.Generic;
using System.Linq;
using ParqueVR.Core;
using ParqueVR.ZonaSegura;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ParqueVR.ZonaSegura.EditorTools
{
    /// <summary>
    /// Construye la escena «Inicio», que abre la zona segura con el rig de Meta, sin modificar
    /// ningún archivo de Assets/SafeZone. También deja ambas escenas en Build Settings.
    ///
    /// Desde la terminal:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android
    ///         -executeMethod ParqueVR.ZonaSegura.EditorTools.InicioSceneBuilder.BuildFromCommandLine
    /// </summary>
    public static class InicioSceneBuilder
    {
        public const string ScenePath = "Assets/ParqueVR/Scenes/Inicio.unity";
        public const string SafeZoneScenePath = "Assets/SafeZone/Scenes/ZonaSegura_Parque.unity";
        const string RayMaterialPath = "Assets/ParqueVR/ZonaSegura/Materials/PVR_PointerRay.mat";

        const string CameraRigPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";
        const string HandPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRHandPrefab.prefab";
        const string ControllerPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab";

        [MenuItem("Tools/Parque VR/Construir escena Inicio")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Mientras carga la zona segura no hay nada que iluminar; su escena trae su propia luz.
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.96f, 0.94f, 0.88f);

            var rig = Instantiate(CameraRigPrefab, null);
            rig.name = "OVRCameraRig";
            ConfigureRig(rig);

            Transform trackingSpace = Find(rig.transform, "TrackingSpace");
            Transform centerEye = Find(trackingSpace, "CenterEyeAnchor");
            Transform leftHandAnchor = Find(trackingSpace, "LeftHandAnchor");
            Transform rightHandAnchor = Find(trackingSpace, "RightHandAnchor");
            Transform leftControllerAnchor = Find(leftHandAnchor, "LeftControllerAnchor");
            Transform rightControllerAnchor = Find(rightHandAnchor, "RightControllerAnchor");

            var leftHand = AddHand(leftHandAnchor, left: true);
            var rightHand = AddHand(rightHandAnchor, left: false);
            AddController(leftControllerAnchor, OVRInput.Controller.LTouch);
            AddController(rightControllerAnchor, OVRInput.Controller.RTouch);

            var bridge = new GameObject("SafeZoneBridge");
            var loader = bridge.AddComponent<SafeZoneSceneLoader>();
            loader.rigCamera = centerEye.GetComponent<Camera>();
            bridge.AddComponent<NoHeadsetPreview>();

            var rayMaterial = GetOrCreateRayMaterial();
            AddPointer(bridge.transform, "Pointer_Left", leftHand, leftControllerAnchor, OVRInput.Controller.LTouch, rayMaterial);
            AddPointer(bridge.transform, "Pointer_Right", rightHand, rightControllerAnchor, OVRInput.Controller.RTouch, rayMaterial);

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Parque VR] Escena creada en {ScenePath}.");
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static GameObject Instantiate(string path, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new Exception($"No se encontró el prefab {path}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (parent != null)
            {
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
            }
            return go;
        }

        static Transform Find(Transform root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null) throw new Exception($"No se encontró {name} dentro de {root.name}");
            return t;
        }

        static void ConfigureRig(GameObject rig)
        {
            // Altura real del paciente sentado: la zona segura respeta la configuración del rig.
            var manager = rig.GetComponent<OVRManager>();
            if (manager != null)
            {
                var so = new SerializedObject(manager);
                so.FindProperty("_trackingOriginType").intValue = (int)OVRManager.TrackingOrigin.FloorLevel;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // La zona segura busca la cámara principal y mueve el objeto raíz que la contiene,
            // por eso el rig debe quedar en la raíz de la escena.
            rig.transform.SetParent(null);
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        static OVRHand AddHand(Transform anchor, bool left)
        {
            var go = Instantiate(HandPrefab, anchor);
            go.name = left ? "OVRHand_Left" : "OVRHand_Right";

            SetEnumBySide(go.GetComponent<OVRHand>(), "HandType", left);
            SetEnumBySide(go.GetComponent<OVRSkeleton>(), "_skeletonType", left);
            SetEnumBySide(go.GetComponent<OVRMesh>(), "_meshType", left);
            return go.GetComponent<OVRHand>();
        }

        /// <summary>
        /// El prefab viene configurado para la mano izquierda. Para la derecha se cambia
        /// «Left» por «Right» en el mismo tipo de enumeración (OVR u OpenXR).
        /// </summary>
        static void SetEnumBySide(UnityEngine.Object component, string property, bool left)
        {
            if (component == null) return;
            var so = new SerializedObject(component);
            var prop = so.FindProperty(property);
            if (prop == null) throw new Exception($"No se encontró {property} en {component.GetType().Name}");

            string current = prop.enumNames[prop.enumValueIndex];
            string wanted = left ? current.Replace("Right", "Left") : current.Replace("Left", "Right");
            if (current == "None") wanted = left ? "HandLeft" : "HandRight";

            int index = Array.IndexOf(prop.enumNames, wanted);
            if (index < 0) throw new Exception($"No existe el valor {wanted} en {property}");
            prop.enumValueIndex = index;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddController(Transform anchor, OVRInput.Controller controller)
        {
            var go = Instantiate(ControllerPrefab, anchor);
            go.name = controller == OVRInput.Controller.LTouch ? "OVRController_Left" : "OVRController_Right";
            var so = new SerializedObject(go.GetComponent<OVRControllerHelper>());
            so.FindProperty("m_controller").intValue = (int)controller;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddPointer(Transform parent, string name, OVRHand hand, Transform controllerAnchor,
            OVRInput.Controller controller, Material rayMaterial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 0.004f;
            line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = rayMaterial;
            line.enabled = false;

            var pointer = go.AddComponent<MetaDwellPointer>();
            pointer.hand = hand;
            pointer.controllerAnchor = controllerAnchor;
            pointer.controller = controller;
            pointer.line = line;
        }

        static Material GetOrCreateRayMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(RayMaterialPath);
            if (mat != null) return mat;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RayMaterialPath));
            // Mismo shader que usa el fundido de la zona segura: transparente, sin luz y con
            // soporte de renderizado estéreo.
            mat = new Material(Shader.Find("Sprites/Default")) { name = "PVR_PointerRay" };
            AssetDatabase.CreateAsset(mat, RayMaterialPath);
            return mat;
        }

        /// <summary>
        /// Deja primero la escena de Meta y luego la zona segura (que se carga por nombre).
        /// Las demás escenas se mantienen en la lista, desactivadas.
        /// </summary>
        static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(SafeZoneScenePath, true),
            };
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == ScenePath || s.path == SafeZoneScenePath) continue;
                if (!System.IO.File.Exists(s.path)) continue; // escenas movidas o borradas
                scenes.Add(new EditorBuildSettingsScene(s.path, false));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
