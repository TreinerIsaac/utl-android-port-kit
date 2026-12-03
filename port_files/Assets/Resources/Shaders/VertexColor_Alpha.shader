Shader "VertexColor_Alpha"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (0.35, 0.25, 0.48, 1)
        _Color0 ("Color0", Color) = (0.35, 0.25, 0.48, 1)
        _AlphaWidth ("AlphaWidth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Color0;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 c = (_Color.r + _Color.g + _Color.b > 0.01) ? _Color.rgb : _Color0.rgb;
                fixed3 vc = (i.color.r + i.color.g + i.color.b > 0.02) ? i.color.rgb : fixed3(1,1,1);
                fixed a = tex.a * _Color.a * (i.color.a > 0.01 ? i.color.a : 1.0);
                return fixed4(tex.rgb * c * vc, a);
            }
            ENDCG
        }
    }
}
