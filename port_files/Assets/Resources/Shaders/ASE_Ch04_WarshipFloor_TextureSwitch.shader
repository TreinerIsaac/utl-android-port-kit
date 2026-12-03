Shader "ASE/Ch04_WarshipFloor_TextureSwitch"
{
    Properties
    {
        _Maintex ("Maintex", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _MainTex_Yellow ("MainTex_Yellow", 2D) = "white" {}
        _ColorHigh ("ColorHigh", Color) = (1,1,1,0)
        _ColorLow ("ColorLow", Color) = (0.5,0.5,0.5,0)
        _ColorHigh_Orange ("ColorHigh_Orange", Color) = (1,1,1,0)
        _ColorLow_Orange ("ColorLow_Orange", Color) = (0.5,0.5,0.5,0)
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

            sampler2D _Maintex;
            float4 _Maintex_ST;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _MainTex_Yellow;
            float4 _MainTex_Yellow_ST;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvM : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _Maintex);
                o.uvM = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 c = tex2D(_Maintex, i.uv) * tex2D(_MainTex, i.uvM);
                return fixed4(c.rgb, 1.0);
            }
            ENDCG
        }
    }
}
