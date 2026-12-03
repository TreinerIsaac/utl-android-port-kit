Shader "ASE/Panel_Turret"
{
    Properties
    {
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _TintColor ("TintColor", Color) = (1,1,1,1)
        _FillColor ("FillColor", Color) = (1,1,1,0)
        _RChannel_Fill ("RChannel_Fill", Color) = (1,1,1,0)
        _HitFlash ("HitFlash", Range(0,1)) = 0
        _FlashColor ("FlashColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _TextureSample0;
            float4 _TextureSample0_ST;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TintColor;
            fixed4 _FillColor;
            half _HitFlash;
            fixed4 _FlashColor;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv0 : TEXCOORD0; float2 uv : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 col = tex2D(_TextureSample0, i.uv0) * tex2D(_MainTex, i.uv);
                fixed3 c = col.rgb;
                if (_Color.r + _Color.g + _Color.b > 0.02) c *= _Color.rgb;
                if (_TintColor.r + _TintColor.g + _TintColor.b > 0.02) c *= _TintColor.rgb;
                c = lerp(c, _FillColor.rgb, saturate(_FillColor.a));
                c = lerp(c, _FlashColor.rgb, saturate(_HitFlash));
                return fixed4(c, 1.0);
            }
            ENDCG
        }
    }
}
