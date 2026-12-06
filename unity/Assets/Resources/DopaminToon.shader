// 3단 툰 셰이딩 + 외곽선 (Built-in 렌더 파이프라인)
Shader "Dopamin/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
        _VCol ("Use Vertex Color", Float) = 0
        _Outline ("Outline Width", Float) = 0.03
        _OutlineColor ("Outline Color", Color) = (0.1,0.08,0.15,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            fixed4 _Emission;
            float _VCol;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                fixed4 col : COLOR;
                UNITY_FOG_COORDS(1)
                SHADOW_COORDS(2)
            };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.col = lerp(fixed4(1,1,1,1), v.color, _VCol);
                UNITY_TRANSFER_FOG(o, o.pos);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float d = dot(n, normalize(_WorldSpaceLightPos0.xyz));
                float sh = SHADOW_ATTENUATION(i);
                d = min(d, sh * 1.4 - 0.4);
                float band = d > 0.35 ? 1.0 : (d > -0.15 ? 0.66 : 0.42);
                fixed3 baseCol = _Color.rgb * i.col.rgb;
                fixed3 amb = ShadeSH9(float4(n, 1));
                fixed3 c = baseCol * (band * _LightColor0.rgb * 0.85 + amb * 0.55) + _Emission.rgb;
                fixed4 outc = fixed4(c, 1);
                UNITY_APPLY_FOG(i.fogCoord, outc);
                return outc;
            }
            ENDCG
        }

        // 점 조명 (건물 안 등불/네온): 툰 느낌으로 2단계만
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            float _VCol;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 wp : TEXCOORD1;
                fixed4 col : COLOR;
                UNITY_FOG_COORDS(2)
                LIGHTING_COORDS(3, 4)
            };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.col = lerp(fixed4(1,1,1,1), v.color, _VCol);
                UNITY_TRANSFER_FOG(o, o.pos);
                TRANSFER_VERTEX_TO_FRAGMENT(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 l = normalize(UnityWorldSpaceLightDir(i.wp));
                float d = dot(n, l);
                UNITY_LIGHT_ATTENUATION(atten, i, i.wp);
                float band = d > 0.1 ? 1.0 : (d > -0.3 ? 0.45 : 0.0);
                float a = atten > 0.55 ? 1.0 : (atten > 0.2 ? 0.6 : atten * 2.0);
                fixed3 c = _Color.rgb * i.col.rgb * _LightColor0.rgb * band * a * 0.9;
                fixed4 outc = fixed4(c, 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, outc, fixed4(0,0,0,0));
                return outc;
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            float _Outline;
            fixed4 _OutlineColor;
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };
            v2f vert (appdata_base v)
            {
                v2f o;
                float3 p = v.vertex.xyz + v.normal * _Outline;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
