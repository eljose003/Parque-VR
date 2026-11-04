using System.Collections;
using SafeZone.Interaction;
using UnityEngine;
using UnityEngine.XR;

namespace SafeZone.Rig
{
    /// <summary>
    /// Va en el objeto «PatientAnchor» (sobre la banca). Al iniciar:
    ///  1. Busca el XR Origin existente del proyecto (no lo reemplaza ni modifica su configuración,
    ///     salvo que se elija «ForceSeatedEyeHeight»).
    ///  2. Lo coloca en la banca y, tras un breve instante, recentra la vista para que el paciente
    ///     mire hacia la esfera, todo cubierto por un fundido suave.
    ///  3. Si no hay ningún rig XR, crea una cámara de vista previa a altura de persona sentada.
    /// </summary>
    public class SeatedRigPlacer : MonoBehaviour
    {
        public enum HeightMode
        {
            [Tooltip("Respeta la configuración del XR Origin (modo Floor = altura real del paciente sentado).")]
            RespectRigSettings,
            [Tooltip("Fuerza modo Device y fija la altura de los ojos (útil si el paciente está reclinado o en cama).")]
            ForceSeatedEyeHeight
        }

        [Header("Posición del paciente")]
        public HeightMode heightMode = HeightMode.RespectRigSettings;
        [Tooltip("Altura de los ojos de una persona sentada, en metros.")]
        [Range(0.6f, 1.6f)] public float seatedEyeHeight = 1.15f;
        [Tooltip("Hacia dónde debe mirar el paciente al empezar (la esfera). Si está vacío se usa el frente del ancla.")]
        public Transform focusPoint;

        [Header("Recentrado")]
        public bool recenterOnStart = true;
        [Tooltip("Espera a que el seguimiento del visor se estabilice antes de recentrar.")]
        [Range(0.1f, 3f)] public float recenterDelay = 0.7f;

        [Header("Comodidad")]
        public bool fadeInOnStart = true;
        [Range(0.5f, 6f)] public float fadeInSeconds = 2.5f;
        public Material fadeMaterial;
        public bool addGazeDwell = true;
        [Range(0.8f, 5f)] public float gazeDwellSeconds = 2f;

        [Header("Sin visor")]
        public bool createPreviewCameraIfMissing = true;

        Transform rig;
        Camera cam;
        ScreenFader fader;
        bool busy;

        public Camera ActiveCamera { get { return cam; } }

        IEnumerator Start()
        {
            FindRig();
            if (cam == null && createPreviewCameraIfMissing) CreatePreviewCamera();
            if (cam == null)
            {
                Debug.LogWarning("[Zona Segura] No se encontró cámara ni XR Origin.", this);
                yield break;
            }

            fader = cam.GetComponent<ScreenFader>();
            if (fader == null) fader = cam.gameObject.AddComponent<ScreenFader>();
            if (fadeMaterial != null) fader.fadeMaterial = fadeMaterial;
            if (fadeInOnStart) fader.SetAlpha(1f);

            if (addGazeDwell && cam.GetComponent<GazeDwellPointer>() == null)
                cam.gameObject.AddComponent<GazeDwellPointer>().dwellSeconds = gazeDwellSeconds;

            PlaceRig();
            yield return new WaitForSeconds(recenterDelay);
            if (recenterOnStart) Recenter();

            if (fadeInOnStart) fader.FadeTo(0f, fadeInSeconds);
        }

        void FindRig()
        {
#if SAFEZONE_COREUTILS
            var origin = SafeZoneUtil.FindFirst<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null)
            {
                rig = origin.transform;
                cam = origin.Camera;
                if (heightMode == HeightMode.ForceSeatedEyeHeight)
                {
                    origin.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Device;
                    origin.CameraYOffset = seatedEyeHeight;
                }
                return;
            }
#endif
            cam = Camera.main;
            if (cam == null) return;

            if (cam.transform.parent != null)
            {
                rig = cam.transform.root;
            }
            else
            {
                // Cámara suelta: se envuelve en un rig para poder posicionarla sin tocar su tracking.
                rig = new GameObject("CameraRig (Zona Segura)").transform;
                cam.transform.SetParent(rig, false);
                if (!XRSettings.isDeviceActive) cam.transform.localPosition = new Vector3(0f, seatedEyeHeight, 0f);
            }
        }

        void CreatePreviewCamera()
        {
            rig = new GameObject("PreviewRig (sin visor)").transform;
            var go = new GameObject("PreviewCamera");
            go.tag = "MainCamera";
            go.transform.SetParent(rig, false);
            go.transform.localPosition = new Vector3(0f, seatedEyeHeight, 0f);
            cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 75f;
            go.AddComponent<AudioListener>();
            go.AddComponent<EditorPreviewLook>();
            Debug.Log("[Zona Segura] Sin XR Origin en la escena: usando cámara de vista previa (clic derecho + ratón para mirar).");
        }

        void PlaceRig()
        {
            if (rig == null) return;
            rig.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        Vector3 DesiredForward()
        {
            if (focusPoint != null)
                return SafeZoneUtil.Flatten(focusPoint.position - transform.position);
            return SafeZoneUtil.Flatten(transform.forward);
        }

        /// <summary>Alinea la cabeza del paciente con la banca y la mirada con la esfera (instantáneo).</summary>
        public void Recenter()
        {
            if (rig == null || cam == null) return;

            Vector3 camForward = SafeZoneUtil.Flatten(cam.transform.forward);
            float angle = Vector3.SignedAngle(camForward, DesiredForward(), Vector3.up);
            rig.RotateAround(cam.transform.position, Vector3.up, angle);

            Vector3 delta = transform.position - cam.transform.position;
            delta.y = 0f;
            rig.position += delta;
        }

        /// <summary>Recentrado con fundido breve, para usarlo durante la sesión (tecla R).</summary>
        public void RecenterSmooth()
        {
            if (!busy && isActiveAndEnabled) StartCoroutine(RecenterRoutine());
        }

        IEnumerator RecenterRoutine()
        {
            busy = true;
            if (fader != null) yield return fader.FadeTo(1f, 0.5f);
            Recenter();
            if (fader != null) yield return fader.FadeTo(0f, 0.9f);
            busy = false;
        }
    }
}
