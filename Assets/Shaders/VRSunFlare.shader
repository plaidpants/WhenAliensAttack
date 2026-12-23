Shader "Custom/VRSunFlare"
{
    Properties
    {
        _Color ("Flare Color", Color) = (1, 0.8, 0.5, 1)
        _Brightness ("Brightness", Float) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent+100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Brightness;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float angle = atan2(p.y, p.x);

                // Bright core + soft atmospheric halo
                float core = exp(-r * 9.0) * 1.6;
                float halo = exp(-r * 3.2) * 0.55;

                // Crisp 6-point + 12-point sunburst rays
                float rays6 = pow(abs(cos(angle * 3.0)), 14.0) * exp(-r * 3.0) * 0.55;
                float rays12 = pow(abs(cos(angle * 6.0 + 0.5)), 24.0) * exp(-r * 4.5) * 0.35;

                // Subtle outer lens ring
                float ring = exp(-pow((r - 0.58) * 18.0, 2.0)) * 0.14;

                // Smooth fade to zero at quad border so edges are never visible
                float edgeMask = saturate(1.0 - smoothstep(0.75, 1.0, r));

                float intensity = (core + halo + rays6 + rays12 + ring) * edgeMask * _Brightness;
                float3 coreWhite = float3(1.0, 1.0, 1.0) * (core * edgeMask * 0.55 * _Brightness);
                float3 col = _Color.rgb * intensity + coreWhite;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
