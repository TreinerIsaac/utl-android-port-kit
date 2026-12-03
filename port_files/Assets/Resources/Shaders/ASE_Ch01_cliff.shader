Shader "ASE/Ch01_cliff"
{
    Properties
    {
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _ColorDark ("ColorDark", Color) = (0.14, 0.18, 0.52, 1)
        _ColorShadow ("ColorShadow", Color) = (0.17, 0.27, 0.33, 1)
        _ColorBottom ("ColorBottom", Color) = (0, 0, 0, 0)
        _BaseMultiply ("BaseMultiply", Float) = 0.1
        _DarkCornerMultiply ("DarkCornerMultiply", Float) = 0.4
        _ShadowMulti ("ShadowMulti", Float) = 0.7
        _Color ("Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uvM : TEXCOORD1;
                float topMask : TEXCOORD2;
                float shadowMask : TEXCOORD3;
            };

            sampler2D _TextureSample0; float4 _TextureSample0_ST;
            sampler2D _MainTex; float4 _MainTex_ST;
            fixed4 _ColorDark;
            fixed4 _ColorShadow;
            fixed4 _ColorBottom;
            fixed4 _Color;
            float _ShadowMulti;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.uvM = TRANSFORM_TEX(v.uv, _MainTex);
                float3 wn = UnityObjectToWorldNormal(v.normal);
                o.topMask = smoothstep(0.35, 0.75, wn.y);
                o.shadowMask = saturate(v.color.r);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 texCol = tex2D(_TextureSample0, i.uv0).rgb * tex2D(_MainTex, i.uvM).rgb;
                fixed3 darkCol = ((_ColorDark.r + _ColorDark.g + _ColorDark.b) > 0.02)
                    ? _ColorDark.rgb
                    : fixed3(0.14, 0.18, 0.52);
                fixed3 shadCol = ((_ColorShadow.r + _ColorShadow.g + _ColorShadow.b) > 0.02)
                    ? _ColorShadow.rgb
                    : fixed3(0.17, 0.27, 0.33);
                fixed3 baseTint = lerp(shadCol, darkCol, saturate(0.45 + 0.55 * i.topMask));
                fixed3 rgb = texCol * lerp(baseTint, shadCol, i.shadowMask * saturate(_ShadowMulti));
                if ((_Color.r + _Color.g + _Color.b) > 0.02 && (_Color.r + _Color.g + _Color.b) < 2.95)
                {
                    rgb *= _Color.rgb;
                }
                return fixed4(rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Unlit (Supports Lightmap)"
}
