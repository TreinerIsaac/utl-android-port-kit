Shader "Shader Forge/RadialMask"
{
    Properties
    {
        _node_107 ("node_107", 2D) = "white" {}
        _FillColor ("FillColor", Color) = (0.93,0.75,1,1)
        _BaseColor ("BaseColor", Color) = (0.19,0.06,0.32,1)
        _Thickness ("Thickness", Range(0,1)) = 0.5
        _Cutoff ("Cutoff", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _node_107;
            float4 _node_107_ST;
            fixed4 _FillColor;
            fixed4 _BaseColor;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _node_107);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 t = tex2D(_node_107, i.uv);
                fixed3 tint = (_FillColor.r + _FillColor.g + _FillColor.b > 0.02) ? _FillColor.rgb : _BaseColor.rgb;
                if (i.color.r + i.color.g + i.color.b > 0.02) tint *= i.color.rgb;
                fixed a = saturate(t.a);
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(t.rgb * tint, a);
            }
            ENDCG
        }
    }
}
