Shader "Unlit/TransparentColor_Add"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _FillColor ("FillColor", Color) = (0,0,0,0)
        _opacity ("opacity", Range(0,1)) = 1
        _Opacity ("Opacity", Range(0,1)) = 1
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

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _TextureSample0;
            float4 _TextureSample0_ST;
            fixed4 _Color;
            fixed4 _FillColor;
            fixed _opacity;
            fixed _Opacity;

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
                fixed4 t0 = tex2D(_MainTex, i.uv0);
                fixed4 t1 = tex2D(_TextureSample0, i.uv1);
                fixed4 c = t0 * t1 * _Color;
                c.rgb = lerp(c.rgb, _FillColor.rgb, saturate(_FillColor.a));
                fixed op = saturate(_opacity * _Opacity);
                return fixed4(c.rgb, saturate(c.a * op));
            }
            ENDCG
        }
    }
}
