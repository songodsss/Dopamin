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
        _Fade ("Fade (camera see-through)", Range(0,1)) = 0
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
            #pragma target 3.0
            #pragma multi_compile_fwdbase
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            // 카메라와 캐릭터 사이를 가리는 건물: 점무늬로 구멍을 뚫어 반투명처럼 보이게 (Game.UpdateOccluders 가 _Fade 를 넣음)
            float _Fade;
            void FadeClip(float4 sp)
            {
                if (_Fade <= 0.001) return;
                float n = frac(52.9829189 * frac(dot(floor(sp.xy), float2(0.06711056, 0.00583715))));
                clip(n - _Fade);
            }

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
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.col = lerp(fixed4(1,1,1,1), v.color, _VCol);
                UNITY_TRANSFER_FOG(o, o.pos);
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                FadeClip(i.pos);
                float3 n = normalize(i.n);
                float d = dot(n, normalize(_WorldSpaceLightPos0.xyz));
                float sh = SHADOW_ATTENUATION(i);
                d = min(d, sh * 1.4 - 0.4);
                float band = d > 0.35 ? 1.0 : (d > -0.15 ? 0.66 : 0.42);
                fixed3 baseCol = _Color.rgb * i.col.rgb;
                fixed3 amb = ShadeSH9(float4(n, 1));
                fixed3 c = baseCol * (band * _LightColor0.rgb * 0.85 + amb * 0.55) + _Emission.rgb;
                c += baseCol * (1 - i.col.a) * _VCol; // 정점색 모드에서 알파가 낮은 곳은 자기 색으로 빛남 (용암 틈, 합친 소품의 빛나는 부분)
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
            #pragma target 3.0
            #pragma multi_compile_fwdadd
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            // 카메라와 캐릭터 사이를 가리는 건물: 점무늬로 구멍을 뚫어 반투명처럼 보이게 (Game.UpdateOccluders 가 _Fade 를 넣음)
            float _Fade;
            void FadeClip(float4 sp)
            {
                if (_Fade <= 0.001) return;
                float n = frac(52.9829189 * frac(dot(floor(sp.xy), float2(0.06711056, 0.00583715))));
                clip(n - _Fade);
            }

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
                UNITY_SETUP_INSTANCE_ID(v);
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
                FadeClip(i.pos);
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
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            // 카메라와 캐릭터 사이를 가리는 건물: 점무늬로 구멍을 뚫어 반투명처럼 보이게 (Game.UpdateOccluders 가 _Fade 를 넣음)
            float _Fade;
            void FadeClip(float4 sp)
            {
                if (_Fade <= 0.001) return;
                float n = frac(52.9829189 * frac(dot(floor(sp.xy), float2(0.06711056, 0.00583715))));
                clip(n - _Fade);
            }
            float _Outline;
            fixed4 _OutlineColor;
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };
            v2f vert (appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = v.vertex.xyz + v.normal * _Outline;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                // 외곽선 두께 0 (glb 모델, 땅, 파티클): 점 하나로 접어서 픽셀을 하나도 안 그림 (최적화)
                if (_Outline <= 0.00001) o.pos = float4(0, 0, -10, 1);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                FadeClip(i.pos);
                fixed4 c = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        // 그림자 그리기 (예전엔 VertexLit 에서 빌려 씀). 같은 모양·재질은 GPU 인스턴싱으로 한 번에
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert (appdata_base v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
