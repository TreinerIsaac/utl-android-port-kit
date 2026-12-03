Shader "ASE/Lapis_waterFist_pool"
{
    Properties
    {
        _RippleTex ("RippleTex", 2D) = "white" {}
        _Color_Base ("Color_Base", Color) = (0.47,0.87,1,1)
        _WaveColor ("WaveColor", Color) = (0.76,0.97,1,1)
        _RippleSpeed ("RippleSpeed", Vector) = (0,-1.65,0,0)
        _Float0 ("Float0", Float) = 1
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

            sampler2D _RippleTex;
            float4 _RippleTex_ST;
            fixed4 _Color_Base;
            fixed4 _WaveColor;
            float4 _RippleSpeed;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _RippleTex) + _RippleSpeed.xy * _Time.y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed w = tex2D(_RippleTex, i.uv).r;
                fixed3 rgb = lerp(_Color_Base.rgb, _WaveColor.rgb, saturate(w));
                return fixed4(rgb, 1.0);
            }
            ENDCG
        }
    }
}
