Shader "ASE/EndBoss_LightBeam"
{
    Properties
    {
        _RainbowTex ("RainbowTex", 2D) = "white" {}
        _NoiseText ("NoiseText", 2D) = "white" {}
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

            sampler2D _RainbowTex;
            float4 _RainbowTex_ST;
            sampler2D _NoiseText;
            float4 _NoiseText_ST;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uvR : TEXCOORD0; float2 uvN : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvR = TRANSFORM_TEX(v.uv, _RainbowTex);
                o.uvN = TRANSFORM_TEX(v.uv, _NoiseText) + float2(0.0, _Time.y * 0.8);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 rb = tex2D(_RainbowTex, i.uvR).rgb;
                fixed3 ns = tex2D(_NoiseText, i.uvN).rgb;
                return fixed4(rb * (0.5 + ns * 0.8), 1.0);
            }
            ENDCG
        }
    }
}
