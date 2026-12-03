Shader "ASE/GemDeathPoof"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Color0 ("Color0", Color) = (1,1,1,0)
        _Fill ("Fill", Color) = (1,1,1,0)
        _FillColor ("FillColor", Color) = (1,1,1,0)
        _Opacity ("Opacity", Range(0,1)) = 1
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
            fixed4 _Color;
            fixed4 _Color0;
            fixed4 _Fill;
            fixed4 _FillColor;
            fixed _Opacity;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wn : TEXCOORD1;
                float3 vd : TEXCOORD2;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.vd = normalize(WorldSpaceViewDir(v.vertex));
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                // GemDeathPoof_Gem.mat has no texture and relies on mesh vertex color (guarded against black (0,0,0))
                fixed3 vc = (i.color.r + i.color.g + i.color.b > 0.02) ? i.color.rgb : fixed3(1.0, 1.0, 1.0);
                fixed3 baseCol = (_Color.r + _Color.g + _Color.b > 0.02) ? _Color.rgb : fixed3(1.0, 1.0, 1.0);
                fixed3 rgb = tex.rgb * vc * baseCol;
                if (_Color0.a > 0.01 && (_Color0.r + _Color0.g + _Color0.b > 0.02))
                    rgb = lerp(rgb, _Color0.rgb, saturate(_Color0.a * 0.65));
                half ndv = saturate(dot(normalize(i.wn), normalize(i.vd)));
                rgb *= (0.72 + 0.28 * ndv);
                rgb = lerp(rgb, _Fill.rgb, saturate(_Fill.a));
                rgb = lerp(rgb, _FillColor.rgb, saturate(_FillColor.a));
                fixed alpha = saturate(_Opacity);
                if (alpha <= 0.01) discard;
                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
}
