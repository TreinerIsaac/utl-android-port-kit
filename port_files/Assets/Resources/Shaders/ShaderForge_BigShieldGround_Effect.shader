Shader "Shader Forge/BigShieldGround_Effect"
{
    Properties
    {
        _node_8666 ("node_8666", 2D) = "white" {}
        _node_4258 ("node_4258", Color) = (0.76,0.26,0.75,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _Cutoff ("Cutoff", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _node_8666;
            float4 _node_8666_ST;
            fixed4 _node_4258;
            fixed _Opacity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _node_8666);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 t = tex2D(_node_8666, i.uv);
                fixed3 col = t.rgb * _node_4258.rgb;
                if (i.color.r + i.color.g + i.color.b > 0.02) col *= i.color.rgb;
                fixed a = saturate(t.a * _node_4258.a * _Opacity);
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(col, a);
            }
            ENDCG
        }
    }
}
