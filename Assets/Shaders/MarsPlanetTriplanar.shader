Shader "Custom/MarsPlanetTriplanar"
{
    Properties
    {
        _Color ("Tint", Color) = (0.65, 0.48, 0.28, 1)
        _MainTex ("Surface Albedo", 2D) = "white" {}
        _BumpMap ("Surface Normal", 2D) = "bump" {}
        _BumpStrength ("Normal Strength", Range(0, 2)) = 1.0
        _Brightness ("Brightness", Range(0.5, 3.0)) = 2.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert vertex:vert nolightmap nodirlightmap nodynlightmap noshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        half _BumpStrength;
        half _Brightness;

        struct Input
        {
            float3 localPos;
        };

        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.localPos = v.vertex.xyz;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 d = normalize(IN.localPos);

            // Per-pixel equirectangular UVs (eliminates vertex UV pole pinching)
            float u = atan2(d.z, d.x) * (0.5 / UNITY_PI) + 0.5;
            float v = asin(clamp(d.y, -1.0, 1.0)) * (1.0 / UNITY_PI) + 0.5;
            float2 uv = float2(u, v);

            // Seam-free derivatives for tex2Dgrad (eliminates the 0 <-> 1 longitude seam line)
            float uShifted = frac(u + 0.5);
            float duDx = abs(ddx(u)) < abs(ddx(uShifted)) ? ddx(u) : ddx(uShifted);
            float duDy = abs(ddy(u)) < abs(ddy(uShifted)) ? ddy(u) : ddy(uShifted);
            float2 ddxUV = float2(duDx, ddx(v));
            float2 ddyUV = float2(duDy, ddy(v));

            fixed3 albedo = tex2Dgrad(_MainTex, uv, ddxUV, ddyUV).rgb;
            o.Albedo = albedo * _Color.rgb * _Brightness;

            fixed3 nrm = UnpackNormal(tex2Dgrad(_BumpMap, uv, ddxUV, ddyUV));
            nrm.xy *= _BumpStrength;
            o.Normal = normalize(nrm);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Bumped Diffuse"
}
