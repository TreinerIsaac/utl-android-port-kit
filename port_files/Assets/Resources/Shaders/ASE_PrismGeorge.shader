Shader "ASE/PrismGeorge"
{
    Properties
    {
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Fresnel_Color ("Fresnel_Color", Color) = (0.68, 0.94, 1.0, 1.0)
        _Fresnel_Power ("Fresnel_Power", Float) = 0.33
        _Fresnel_Scale ("Fresnel_Scale", Float) = 0.74
        _Float0 ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        LOD 100
        Cull Off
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
            fixed4 _Fresnel_Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                float3 viewDir : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.uv1 = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(WorldSpaceViewDir(v.vertex));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 t0 = tex2D(_TextureSample0, i.uv0);
                fixed4 t1 = tex2D(_MainTex, i.uv1);
                fixed3 tint = ((_Color.r + _Color.g + _Color.b) > 0.02) ? _Color.rgb : fixed3(1,1,1);
                fixed3 rgb = t0.rgb * t1.rgb * tint;
                half ndv = saturate(dot(normalize(i.worldNormal), normalize(i.viewDir)));
                half rim = pow(1.0 - ndv, 3.8) * 0.12;
                fixed3 fresCol = ((_Fresnel_Color.r + _Fresnel_Color.g + _Fresnel_Color.b) > 0.01)
                    ? _Fresnel_Color.rgb
                    : fixed3(0.68, 0.94, 1.0);
                rgb = saturate(rgb + fresCol * rim);
                return fixed4(rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Unlit (Supports Lightmap)"
}
