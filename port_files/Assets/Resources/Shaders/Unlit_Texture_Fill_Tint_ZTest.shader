Shader "Unlit/Unlit_Texture_Fill_Tint_ZTest"
{
    Properties
    {
        _node_104 ("Texture", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _EnviroColor ("Enviro Color", Color) = (1,1,1,1)
        _TintColor ("TintColor", Color) = (1,1,1,0)
        _FillColor ("Fill Color", Color) = (1,1,1,0)
        _node_693 ("FillAmount", Range(0, 1)) = 0
        _FillAmount ("Fill Amount", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _node_104;
            float4 _node_104_ST;
            fixed4 _Color;
            fixed4 _EnviroColor;
            fixed4 _TintColor;
            fixed4 _FillColor;
            fixed _node_693;
            fixed _FillAmount;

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
                o.uv1 = TRANSFORM_TEX(v.uv, _node_104);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv0) * tex2D(_node_104, i.uv1);
                fixed3 env = max(_EnviroColor.rgb, fixed3(0.75, 0.75, 0.75));
                fixed3 rgb = tex.rgb * env;
                // Never multiply by _Color when _Color is (0,0,0) (e.g. Bismuth_Shield_Mat_Main uses _Color as fill color!)
                rgb = lerp(rgb, rgb * _TintColor.rgb, saturate(_TintColor.a));
                fixed fillAmt = saturate(max(_node_693, _FillAmount));
                fixed3 fillTarget = (_FillColor.a > 0.01) ? _FillColor.rgb : ((_Color.r + _Color.g + _Color.b > 0.02) ? _Color.rgb : fixed3(1.0, 1.0, 1.0));
                rgb = lerp(rgb, fillTarget, saturate(max(fillAmt, _FillColor.a)));
                return fixed4(rgb, 1.0);
            }
            ENDCG
        }
    }
}
