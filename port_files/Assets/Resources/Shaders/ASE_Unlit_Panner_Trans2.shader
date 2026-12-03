Shader "ASE/Unlit_Panner_Trans2"
{
    Properties
    {
        _Texture_Red ("Texture_Red", 2D) = "white" {}
        _Texture_Green ("Texture_Green", 2D) = "white" {}
        _PannerSpeed_Red ("PannerSpeed_Red", Vector) = (1,0,0,0)
        _PannerSpeed_Green ("PannerSpeed_Green", Vector) = (0.8,0,0,0)
        _Color_Red ("Color_Red", Color) = (1,0.85,0.94,1)
        _Color_Green ("Color_Green", Color) = (0.41,0.04,0.21,1)
        _Opacity ("Opacity", Range(0,1)) = 1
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

            sampler2D _Texture_Red;
            float4 _Texture_Red_ST;
            sampler2D _Texture_Green;
            float4 _Texture_Green_ST;
            float4 _PannerSpeed_Red;
            float4 _PannerSpeed_Green;
            fixed4 _Color_Red;
            fixed4 _Color_Green;
            fixed _Opacity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uvR : TEXCOORD0; float2 uvG : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvR = TRANSFORM_TEX(v.uv, _Texture_Red) + _PannerSpeed_Red.xy * _Time.y;
                o.uvG = TRANSFORM_TEX(v.uv, _Texture_Green) + _PannerSpeed_Green.xy * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 r = tex2D(_Texture_Red, i.uvR);
                fixed4 g = tex2D(_Texture_Green, i.uvG);
                fixed3 rgb = r.rgb * _Color_Red.rgb + g.rgb * _Color_Green.rgb;
                fixed a = saturate(max(r.a * _Color_Red.a, g.a * _Color_Green.a) * _Opacity);
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
