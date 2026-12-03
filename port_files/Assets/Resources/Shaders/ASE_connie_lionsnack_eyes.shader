Shader "ASE/connie_lionsnack_eyes"
{
    Properties
    {
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color_Tint ("Color_Tint", Color) = (1,0.88,0.31,1)
        _Tint_Slider ("Tint_Slider", Range(0,1)) = 0
        _StencilRefValue ("StencilRefValue", Float) = 30
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _TextureSample0; float4 _TextureSample0_ST;
            fixed4 _Color_Tint;
            fixed _Tint_Slider;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_TextureSample0, i.uv);
                fixed3 tc = (_Color_Tint.r + _Color_Tint.g + _Color_Tint.b > 0.02) ? _Color_Tint.rgb : fixed3(1,1,1);
                fixed3 rgb = lerp(col.rgb, col.rgb * tc, saturate(_Tint_Slider));
                fixed a = col.a * (i.color.a > 0.01 ? i.color.a : 1.0);
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
