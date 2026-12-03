Shader "ASE/Ch04_Warship_Hallway_WallSiloutte"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _MainTex_Yellow ("MainTex_Yellow", 2D) = "white" {}
        _VignetteMask ("VignetteMask", 2D) = "white" {}
        _Vignette_Color ("Vignette_Color", Color) = (0.28,0.1,0.36,1)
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

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _VignetteMask;
            float4 _VignetteMask_ST;
            fixed4 _Vignette_Color;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvV : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvV = TRANSFORM_TEX(v.uv, _VignetteMask);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 c = tex2D(_MainTex, i.uv).rgb;
                fixed mask = tex2D(_VignetteMask, i.uvV).r;
                fixed3 vig = (_Vignette_Color.r + _Vignette_Color.g + _Vignette_Color.b > 0.02) ? _Vignette_Color.rgb : fixed3(1,1,1);
                return fixed4(lerp(c * vig, c, mask), 1.0);
            }
            ENDCG
        }
    }
}
