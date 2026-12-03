Shader "ASE/Pyrope_CloneTrans"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _TintColor ("TintColor", Color) = (1,1,1,1)
        _FillColor ("FillColor", Color) = (1,1,1,0)
        _Fill ("Fill", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite On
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
            fixed4 _Color;
            fixed _Opacity;
            fixed4 _TintColor;
            fixed4 _FillColor;
            fixed4 _Fill;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv1 = TRANSFORM_TEX(v.uv, _TextureSample0);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv0) * tex2D(_TextureSample0, i.uv1);
                fixed3 rgb = tex.rgb * _Color.rgb;
                if (_TintColor.r + _TintColor.g + _TintColor.b > 0.02)
                {
                    rgb *= lerp(fixed3(1.0, 1.0, 1.0), _TintColor.rgb, saturate(_TintColor.a));
                }
                rgb = lerp(rgb, _FillColor.rgb, saturate(_FillColor.a));
                rgb = lerp(rgb, _Fill.rgb, saturate(_Fill.a));
                fixed alpha = saturate(_Opacity);
                if (alpha <= 0.01) discard;
                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
}
