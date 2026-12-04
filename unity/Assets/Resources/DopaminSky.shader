// 하늘 돔: 정점 색 그대로 (조명/안개 없음)
Shader "Dopamin/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Front ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color; return o; }
            fixed4 frag (v2f i) : SV_Target { return i.col; }
            ENDCG
        }
    }
}
