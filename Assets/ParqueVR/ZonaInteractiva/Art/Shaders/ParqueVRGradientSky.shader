// Copia del cielo de la zona segura (Assets/SafeZone/Shaders/SafeZoneGradientSky.shader), para no depender de sus archivos.
// Cielo de tarde en degradé suave: celeste pastel arriba, crema-menta en el horizonte.
// El "acento" es un velo muy tenue turquesa/lavanda cerca del horizonte (inspiración aurora,
// sin bandas ni movimiento). Compatible con Built-in y URP, y con VR single-pass instanced.
Shader "ParqueVR/GradientSky"
{
    Properties
    {
        _ZenithColor ("Cenit", Color) = (0.60, 0.79, 0.90, 1)
        _SkyColor ("Cielo", Color) = (0.74, 0.87, 0.94, 1)
        _HorizonColor ("Horizonte", Color) = (0.93, 0.94, 0.88, 1)
        _GroundColor ("Bajo el horizonte", Color) = (0.72, 0.78, 0.68, 1)
        _AccentColor ("Acento turquesa/lavanda", Color) = (0.72, 0.70, 0.90, 1)
        _AccentColor2 ("Acento 2", Color) = (0.60, 0.86, 0.84, 1)
        _AccentStrength ("Intensidad acento", Range(0, 0.5)) = 0.14
        _SunDirection ("Dirección hacia el sol", Vector) = (-0.4, 0.55, -0.7, 0)
        _SunGlowColor ("Brillo del sol", Color) = (1.0, 0.95, 0.84, 1)
        _SunGlowStrength ("Intensidad brillo", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ZenithColor, _SkyColor, _HorizonColor, _GroundColor;
            fixed4 _AccentColor, _AccentColor2, _SunGlowColor;
            float _AccentStrength, _SunGlowStrength;
            float4 _SunDirection;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;

                float3 col;
                if (h >= 0)
                {
                    float t = saturate(h);
                    col = lerp(_HorizonColor.rgb, _SkyColor.rgb, smoothstep(0.0, 0.35, t));
                    col = lerp(col, _ZenithColor.rgb, smoothstep(0.35, 1.0, t));
                }
                else
                {
                    col = lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-h * 5.0));
                }

                // Velo de acento: solo entre el horizonte y media altura, variando muy despacio con la dirección.
                float band = smoothstep(0.02, 0.18, h) * (1.0 - smoothstep(0.25, 0.6, h));
                float side = 0.5 + 0.5 * sin(atan2(d.z, d.x) * 1.0 + 0.8);
                float3 accent = lerp(_AccentColor.rgb, _AccentColor2.rgb, side);
                col = lerp(col, accent, band * _AccentStrength);

                // Resplandor cálido alrededor del sol (sin disco: no deslumbra).
                float3 sunDir = normalize(_SunDirection.xyz);
                float glow = pow(saturate(dot(d, sunDir)), 6.0);
                col += _SunGlowColor.rgb * glow * _SunGlowStrength;

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
