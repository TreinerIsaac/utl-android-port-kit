Shader "ASE/Ch04_PoL_PillarGradients"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (0.96,0.88,0.95,1)
        _Color0 ("Color0", Color) = (0.98,0.92,0.98,1)
        _Color1 ("Color1", Color) = (0.72,0.52,0.74,1)
        _ColorLow ("ColorLow", Color) = (0.72,0.52,0.74,1)
        _ColorHigh ("ColorHigh", Color) = (0.98,0.92,0.98,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Color0;
            fixed4 _Color1;
            fixed4 _ColorLow;
            fixed4 _ColorHigh;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed mask : TEXCOORD1;
            };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                // No PC, o canal R do vertex color e uma mascara de gradiente (nao vermelho puro!)
                o.mask = saturate(v.color.r);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 hi = (_ColorHigh.r + _ColorHigh.g + _ColorHigh.b > 0.05) ? _ColorHigh.rgb : _Color0.rgb;
                fixed3 lo = (_ColorLow.r + _ColorLow.g + _ColorLow.b > 0.05) ? _ColorLow.rgb : _Color1.rgb;
                fixed3 grad = lerp(lo, hi, saturate(i.uv.y * 0.65 + i.mask * 0.35));
                fixed3 col = tex.rgb * grad * _Color.rgb;
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
