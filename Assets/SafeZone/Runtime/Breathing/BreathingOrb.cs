using UnityEngine;

namespace SafeZone.Breathing
{
    /// <summary>
    /// Ejercicio 1: esfera translúcida flotante que se expande al inhalar, se mantiene
    /// en la pausa y se contrae al exhalar. Todos los cambios (tamaño, color, aparición)
    /// están suavizados para que nunca haya saltos.
    /// </summary>
    public class BreathingOrb : BreathFollower
    {
        [Header("Partes")]
        [Tooltip("Transform que se escala (contiene la capa externa y el núcleo).")]
        public Transform scaleTarget;
        public Renderer shellRenderer;
        public Renderer coreRenderer;
        [Tooltip("Aro tenue que marca el tamaño de «pulmones llenos».")]
        public Renderer guideRingRenderer;

        [Header("Tamaño (diámetro en metros)")]
        [Min(0.05f)] public float exhaledSize = 0.22f;
        [Min(0.05f)] public float inhaledSize = 0.46f;

        [Header("Color")]
        public Color exhaledColor = new Color(0.66f, 0.88f, 0.78f);   // verde menta
        public Color inhaledColor = new Color(0.47f, 0.80f, 0.84f);   // turquesa suave
        public Color holdColor = new Color(0.74f, 0.69f, 0.90f);      // lavanda
        [Range(0f, 1f)] public float holdTint = 0.55f;
        [Range(0f, 1f)] public float shellAlpha = 0.38f;
        [Range(0f, 1f)] public float coreAlpha = 0.80f;
        [Range(0f, 1f)] public float ringAlpha = 0.28f;
        [Range(0f, 1f)] public float emission = 0.18f;

        [Header("Presencia")]
        [Tooltip("Visibilidad de la esfera cuando no hay ejercicio en curso (punto focal en reposo).")]
        [Range(0f, 1f)] public float idleVisibility = 0.8f;
        [Range(0.1f, 3f)] public float fadeSmoothTime = 0.9f;
        [Tooltip("Giro muy lento para que se aprecien las facetas low poly. 0 = sin giro.")]
        [Range(0f, 10f)] public float spinDegreesPerSecond = 3f;

        MaterialPropertyBlock block;
        float visibility, visibilityVel;
        float holdWeight, holdVel;

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            if (scaleTarget == null) scaleTarget = transform;
            visibility = controller != null && controller.ShowsVisualElement ? idleVisibility : 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;

            float targetVis = 0f;
            if (controller.ShowsVisualElement)
                targetVis = controller.IsActive ? 1f : idleVisibility;
            visibility = Mathf.SmoothDamp(visibility, targetVis, ref visibilityVel, fadeSmoothTime, Mathf.Infinity, dt);

            bool holding = controller.State == ExerciseState.Running &&
                           (controller.Phase == BreathPhase.HoldIn || controller.Phase == BreathPhase.HoldOut);
            holdWeight = Mathf.SmoothDamp(holdWeight, holding ? 1f : 0f, ref holdVel, 0.6f, Mathf.Infinity, dt);

            float breath = controller.Breath01;
            float size = Mathf.Lerp(exhaledSize, inhaledSize, breath);
            scaleTarget.localScale = Vector3.one * size;

            if (spinDegreesPerSecond > 0f && dt > 0f)
                scaleTarget.Rotate(0f, spinDegreesPerSecond * dt, 0f, Space.Self);

            bool visible = visibility > 0.005f;
            SetVisible(visible);
            if (!visible) return;

            Color c = Color.Lerp(exhaledColor, inhaledColor, breath);
            c = Color.Lerp(c, holdColor, holdWeight * holdTint);

            Apply(shellRenderer, c, shellAlpha * visibility, c * emission);
            Apply(coreRenderer, Color.Lerp(c, Color.white, 0.35f), coreAlpha * visibility, c * emission * 1.5f);
            float ring = ringAlpha * visibility * (controller.IsActive ? 1f : 0.5f);
            Apply(guideRingRenderer, Color.Lerp(holdColor, Color.white, 0.3f), ring, Color.black);
        }

        void Apply(Renderer r, Color color, float alpha, Color emissionColor)
        {
            if (r == null) return;
            color.a = alpha;
            r.GetPropertyBlock(block);
            SafeZoneUtil.SetColor(block, color);
            SafeZoneUtil.SetEmission(block, emissionColor);
            r.SetPropertyBlock(block);
        }

        void SetVisible(bool visible)
        {
            if (shellRenderer != null) shellRenderer.enabled = visible;
            if (coreRenderer != null) coreRenderer.enabled = visible;
            if (guideRingRenderer != null) guideRingRenderer.enabled = visible;
        }
    }
}
