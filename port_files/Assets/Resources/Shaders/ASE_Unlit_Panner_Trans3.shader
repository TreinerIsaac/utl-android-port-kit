Shader "ASE/Unlit_Panner_Trans3"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color ("Color", Color) = (1,0.45,0.55,0.85)
        _Color0 ("Color0", Color) = (1,0.45,0.55,0.85)
        _TintColor ("TintColor", Color) = (1,0.45,0.55,0.85)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One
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
            fixed4 _Color0;
            fixed4 _TintColor;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uv0 : TEXCOORD1;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + float2(0.0, _Time.y * 1.2);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0) + float2(0.0, _Time.y * 1.2);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 t = tex2D(_MainTex, i.uv) * tex2D(_TextureSample0, i.uv0);
                fixed3 tint = _Color.rgb;
                if (_Color0.r + _Color0.g + _Color0.b > 0.05) tint *= _Color0.rgb;
                if (_TintColor.r + _TintColor.g + _TintColor.b > 0.05) tint *= _TintColor.rgb;
                // Evita que vertex color preto (0,0,0) apague o efeito
                fixed3 vc = (i.color.r + i.color.g + i.color.b > 0.05) ? i.color.rgb : fixed3(1,1,1);
                return fixed4(t.rgb * tint * vc, t.a * _Color.a * i.color.a);
            }
            ENDCG
        }
    }
}
