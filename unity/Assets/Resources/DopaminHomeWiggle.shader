// 홈 화면 그림(home_bg.png) 위 12종족이 제자리에서 말랑말랑 꿈틀거리게 (유저 2026-12-08: 그림 전체가 움직이는 게 아니라 캐릭터가 꿈틀)
// 캐릭터마다 발밑을 기준으로 늘었다 줄었다(찌부) + 살짝 좌우로 기울기. 테두리는 부드럽게 섞여서 배경은 그대로
// _Ch[k] = (가운데 u, 발밑 v, 반폭 u, 키 v), _Ch2[k] = (위상, 속도, 찌부 크기, 기울기). 값은 GameMenus.cs HomeChars
Shader "Dopamin/HomeWiggle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always Blend Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Ch[12];
            float4 _Ch2[12];
            float _T;
            float _N;
            struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 off = 0;
                for (int k = 0; k < 12; k++)
                {
                    if (k >= _N) break;
                    float4 c = _Ch[k];
                    float4 e = _Ch2[k];
                    float2 d = uv - c.xy;
                    float2 q = float2(d.x / (c.z * 1.3), (d.y - c.w * 0.5) / (c.w * 0.66));
                    float m = 1.0 - smoothstep(0.72, 1.0, length(q));
                    if (m <= 0.0) continue;
                    float ph = _T * e.y + e.x;
                    float s = e.z * sin(ph) + e.z * 0.35 * sin(ph * 2.3 + 1.1);
                    float ny = saturate(d.y / c.w);
                    float lean = e.w * sin(_T * e.y * 0.47 + e.x * 1.7) * ny * c.z;
                    float2 w = float2(d.x / (1.0 - s * 0.6) - lean, d.y / (1.0 + s));
                    off += (w - d) * m;
                }
                return tex2D(_MainTex, uv + off);
            }
            ENDCG
        }
    }
}
