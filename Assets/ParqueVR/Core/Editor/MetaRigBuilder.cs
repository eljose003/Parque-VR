using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ParqueVR.Core.EditorTools
{
    /// <summary>
    /// Arma el rig de Meta para un paciente sentado: OVRCameraRig en la raíz de la escena,
    /// manos y controles, seguimiento a la altura real (Floor Level), sin locomoción ni vibración.
    /// </summary>
    public static class MetaRigBuilder
    {
        const string CameraRigPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";
        const string HandPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRHandPrefab.prefab";
        const string ControllerPrefab = "Packages/com.meta.xr.sdk.core/Prefabs/OVRControllerPrefab.prefab";

        public struct Rig
        {
            public GameObject root;
            public Camera centerEye;
            public OVRHand leftHand, rightHand;
            public Transform leftController, rightController;
            public OVRPassthroughLayer passthrough;
            public OVRSkeleton bodySkeleton;
        }

        public static Rig CreateSeatedRig(bool withPassthrough, bool withBodyTracking = false)
        {
            var rig = new Rig { root = Instantiate(CameraRigPrefab, null) };
            rig.root.name = "OVRCameraRig";
            rig.root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var manager = rig.root.GetComponent<OVRManager>();
            var so = new SerializedObject(manager);
            so.FindProperty("_trackingOriginType").intValue = (int)OVRManager.TrackingOrigin.FloorLevel;
            so.ApplyModifiedPropertiesWithoutUndo();

            Transform space = Find(rig.root.transform, "TrackingSpace");
            rig.centerEye = Find(space, "CenterEyeAnchor").GetComponent<Camera>();
            Transform leftAnchor = Find(space, "LeftHandAnchor");
            Transform rightAnchor = Find(space, "RightHandAnchor");
            rig.leftController = Find(leftAnchor, "LeftControllerAnchor");
            rig.rightController = Find(rightAnchor, "RightControllerAnchor");

            rig.leftHand = AddHand(leftAnchor, true);
            rig.rightHand = AddHand(rightAnchor, false);
            AddController(rig.leftController, OVRInput.Controller.LTouch);
            AddController(rig.rightController, OVRInput.Controller.RTouch);

            if (withPassthrough)
            {
                manager.isInsightPassthroughEnabled = true;
                rig.passthrough = rig.root.AddComponent<OVRPassthroughLayer>();
                rig.passthrough.hidden = true; // se muestra con el interruptor
                var config = OVRProjectConfig.CachedProjectConfig;
                if (config.insightPassthroughSupport == OVRProjectConfig.FeatureSupport.None)
                {
                    config.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Supported;
                    OVRProjectConfig.CommitProjectConfig(config);
                }
            }
            if (withBodyTracking)
            {
                // Seguimiento de cuerpo (Movement SDK) para el codo y el antebrazo. Pide un permiso al abrir la app.
                var body = new GameObject("BodyTracking");
                body.transform.SetParent(space, false);
                body.AddComponent<OVRBody>();
                rig.bodySkeleton = body.AddComponent<OVRSkeleton>();
                var sk = new SerializedObject(rig.bodySkeleton);
                var type = sk.FindProperty("_skeletonType");
                type.enumValueIndex = Array.IndexOf(type.enumNames, "Body");
                sk.FindProperty("_updateRootPose").boolValue = false;
                sk.ApplyModifiedPropertiesWithoutUndo();
                var ms = new SerializedObject(manager);
                ms.FindProperty("requestBodyTrackingPermissionOnStartup").boolValue = true; // permiso en tiempo de ejecución
                ms.ApplyModifiedPropertiesWithoutUndo();
                var config = OVRProjectConfig.CachedProjectConfig;
                if (config.bodyTrackingSupport == OVRProjectConfig.FeatureSupport.None)
                {
                    config.bodyTrackingSupport = OVRProjectConfig.FeatureSupport.Supported;
                    OVRProjectConfig.CommitProjectConfig(config);
                }
            }
            return rig;
        }

        static GameObject Instantiate(string path, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new Exception($"No se encontró el prefab {path}");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        static Transform Find(Transform root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null) throw new Exception($"No se encontró {name} dentro de {root.name}");
            return t;
        }

        static OVRHand AddHand(Transform anchor, bool left)
        {
            var go = Instantiate(HandPrefab, anchor);
            go.name = left ? "OVRHand_Left" : "OVRHand_Right";
            SetSide(go.GetComponent<OVRHand>(), "HandType", left);
            SetSide(go.GetComponent<OVRSkeleton>(), "_skeletonType", left);
            SetSide(go.GetComponent<OVRMesh>(), "_meshType", left);
            return go.GetComponent<OVRHand>();
        }

        // El prefab viene para la mano izquierda: para la derecha se cambia «Left» por «Right».
        static void SetSide(UnityEngine.Object component, string property, bool left)
        {
            if (component == null) return;
            var so = new SerializedObject(component);
            var prop = so.FindProperty(property);
            string current = prop.enumNames[prop.enumValueIndex];
            string wanted = current == "None" ? (left ? "HandLeft" : "HandRight")
                : left ? current.Replace("Right", "Left") : current.Replace("Left", "Right");
            int index = Array.IndexOf(prop.enumNames, wanted);
            if (index < 0) throw new Exception($"No existe {wanted} en {property}");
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
    }
}
