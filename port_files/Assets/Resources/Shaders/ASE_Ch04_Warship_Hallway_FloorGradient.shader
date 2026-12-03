Shader "ASE/Ch04_Warship_Hallway_FloorGradient"
{
    Properties
    {
        _GradientColor ("GradientColor", Color) = (1,0.49,0.68,0.46)
        _GradientColor_Yellow ("GradientColor_Yellow", Color) = (1,0.46,0,0)
        _MainTex ("MainTex", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _GradientColor;
            fixed4 _GradientColor_Yellow;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed4 gc = (_GradientColor.r + _GradientColor.g + _GradientColor.b > 0.02 || _GradientColor.a > 0.02)
                    ? _GradientColor : _GradientColor_Yellow;
                fixed a = saturate(tex.a * (1.0 - i.uv.y) * max(gc.a, 0.25));
                if (i.color.a > 0.01) a *= i.color.a;
                fixed3 rgb = gc.rgb * tex.rgb;
                if (i.color.r + i.color.g + i.color.b > 0.02) rgb *= i.color.rgb;
                return fixed4(rgb * a, a);
            }
            ENDCG
        }
    }
}
