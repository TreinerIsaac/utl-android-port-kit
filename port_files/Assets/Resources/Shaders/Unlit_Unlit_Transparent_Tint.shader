Shader "Unlit/Unlit_Transparent_Tint"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Texture ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Color0 ("Color0", Color) = (1,1,1,1)
        _TintColor ("TintColor", Color) = (1,1,1,1)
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

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _TextureSample0;
            float4 _TextureSample0_ST;
            sampler2D _Texture;
            float4 _Texture_ST;
            fixed4 _Color;
            fixed4 _TintColor;
            fixed _Opacity;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uv0 : TEXCOORD1;
                float2 uvTex : TEXCOORD2;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.uvTex = TRANSFORM_TEX(v.uv, _Texture);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 col = tex2D(_MainTex, i.uv) * tex2D(_TextureSample0, i.uv0) * tex2D(_Texture, i.uvTex);
                if (_Color.r + _Color.g + _Color.b > 0.02) col.rgb *= _Color.rgb;
                if (_TintColor.r + _TintColor.g + _TintColor.b > 0.02) col.rgb *= _TintColor.rgb;
                if (i.color.r + i.color.g + i.color.b > 0.02) col.rgb *= i.color.rgb;
                fixed alphaMult = _Opacity;
                if (_Color.a > 0.01) alphaMult *= _Color.a;
                if (i.color.a > 0.01) alphaMult *= i.color.a;
                col.a *= alphaMult;
                return col;
            }
            ENDCG
        }
    }
}