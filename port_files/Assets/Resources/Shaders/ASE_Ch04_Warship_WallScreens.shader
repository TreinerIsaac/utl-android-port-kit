Shader "ASE/Ch04_Warship_WallScreens"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _Noisetex ("Noisetex", 2D) = "white" {}
        _LilBandSpeed ("LilBandSpeed", Vector) = (0,0.4,0,0)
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
            sampler2D _Noisetex;
            float4 _Noisetex_ST;
            float4 _LilBandSpeed;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvN : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvN = TRANSFORM_TEX(v.uv, _Noisetex) + _LilBandSpeed.xy * _Time.y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 c = tex2D(_MainTex, i.uv).rgb;
                fixed n = tex2D(_Noisetex, i.uvN).r;
                return fixed4(c * (0.85 + n * 0.25), 1.0);
            }
            ENDCG
        }
    }
}
