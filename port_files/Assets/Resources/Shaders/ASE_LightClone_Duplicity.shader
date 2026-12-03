Shader "ASE/LightClone_Duplicity"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _BaseColor ("BaseColor", Color) = (1,1,1,0)
        _InnerColor ("InnerColor", Color) = (1,1,1,0)
        _FillColor ("FillColor", Color) = (0,0,0,0)
        _TintColor ("TintColor", Color) = (1,1,1,0)
        _Opacity ("Opacity", Range(0,1)) = 0.88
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
            fixed4 _BaseColor;
            fixed4 _InnerColor;
            fixed4 _FillColor;
            fixed4 _TintColor;
            fixed _Opacity;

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
                o.uv0 = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv1 = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(WorldSpaceViewDir(v.vertex));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv0) * tex2D(_TextureSample0, i.uv1);
                fixed3 rgb = tex.rgb * _Color.rgb;
                if (_BaseColor.r + _BaseColor.g + _BaseColor.b > 0.02)
                {
                    fixed lum = dot(rgb, fixed3(0.3, 0.59, 0.11));
                    fixed3 cloneCol = lerp(_BaseColor.rgb * (0.45 + 0.75 * lum), rgb * _BaseColor.rgb * 1.25, 0.5);
                    rgb = lerp(rgb, cloneCol, 0.72);
                }
                if (_TintColor.a > 0.01 && (_TintColor.r + _TintColor.g + _TintColor.b > 0.02))
                {
                    rgb = lerp(rgb, rgb * _TintColor.rgb, saturate(_TintColor.a * 0.5));
                }
                half ndv = saturate(dot(normalize(i.worldNormal), normalize(i.viewDir)));
                half rim = pow(1.0 - ndv, 2.2) * 0.35;
                fixed3 rimCol = (_InnerColor.r + _InnerColor.g + _InnerColor.b > 0.02)
                    ? _InnerColor.rgb
                    : ((_BaseColor.r + _BaseColor.g + _BaseColor.b > 0.02) ? _BaseColor.rgb : fixed3(1.0, 1.0, 1.0));
                rgb = saturate(rgb + rimCol * rim);
                rgb = lerp(rgb, _FillColor.rgb, saturate(_FillColor.a));
                fixed alpha = saturate(_Opacity);
                if (alpha <= 0.01) discard;
                alpha = max(0.75, alpha);
                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
}
