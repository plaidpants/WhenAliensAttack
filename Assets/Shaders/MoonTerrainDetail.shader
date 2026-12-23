Shader "Custom/MoonTerrainDetail"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Macro Albedo (1x1)", 2D) = "white" {}
        _DetailTex ("Near Detail Albedo (Tiled)", 2D) = "gray" {}
        _DetailNormal ("Near Detail Normal (Tiled)", 2D) = "bump" {}
        _DetailStrength ("Near Detail Strength", Range(0, 1.5)) = 0.85
        _DetailBrightness ("Near Detail Brightness", Range(1, 3.5)) = 2.4
        _BumpStrength ("Near Normal Strength", Range(0, 2)) = 1.0
        _FadeStart ("Detail Fade Start (m)", Float) = 40.0
        _FadeEnd ("Detail Fade End (m)", Float) = 180.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert noforwardadd nolightmap nodirlightmap nodynlightmap noshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _DetailTex;
        sampler2D _DetailNormal;

        fixed4 _Color;
        half _DetailStrength;
        half _DetailBrightness;
        half _BumpStrength;
        float _FadeStart;
        float _FadeEnd;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_DetailTex;
            float3 worldPos;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 macro = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            fixed3 detail = tex2D(_DetailTex, IN.uv_DetailTex).rgb;

            float dist = distance(_WorldSpaceCameraPos, IN.worldPos);
            float nearMask = 1.0 - saturate((dist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.001));

            // Center detail around neutral (approx 0.5) so it adds crisp high-frequency grain without darkening
            half3 detailMod = lerp(half3(1.0, 1.0, 1.0), detail * _DetailBrightness, nearMask * _DetailStrength);
            o.Albedo = saturate(macro.rgb * detailMod);

            fixed3 nrm = UnpackNormal(tex2D(_DetailNormal, IN.uv_DetailTex));
            nrm.xy *= nearMask * _BumpStrength;
            o.Normal = normalize(nrm);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Mobile/Diffuse"
}
