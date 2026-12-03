Shader "ASE/Ch02_groundFloorGlow"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color0 ("Color 0", Color) = (0.28, 0.96, 0.65, 1)
        _Color1 ("Color 1", Color) = (0.0, 1.0, 0.47, 1)
        _GlowEdgeCOlor ("GlowEdgeCOlor", Color) = (0.0, 1.0, 0.62, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Back
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvS : TEXCOORD1; fixed4 color : COLOR; };
            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _TextureSample0; float4 _TextureSample0_ST;
            fixed4 _Color0; fixed4 _Color1; fixed4 _GlowEdgeCOlor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvS = TRANSFORM_TEX(v.uv, _TextureSample0);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv) * tex2D(_TextureSample0, i.uvS);
                fixed3 gcol = (_GlowEdgeCOlor.r + _GlowEdgeCOlor.g + _GlowEdgeCOlor.b > 0.02)
                    ? _GlowEdgeCOlor.rgb
                    : ((_Color1.r + _Color1.g + _Color1.b > 0.02) ? _Color1.rgb : fixed3(0.0, 1.0, 0.62));
                fixed a = tex.a * (i.color.a > 0.01 ? i.color.a : 1.0);
                return fixed4(tex.rgb * gcol * a, a);
            }
            ENDCG
        }
    }
}
