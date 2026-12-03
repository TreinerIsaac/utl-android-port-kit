Shader "Unlit/TextureZWriteOn"
{
    Properties
    {
        _Texture ("Texture", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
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

            sampler2D _Texture;
            float4 _Texture_ST;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uvT : TEXCOORD0; float2 uvM : TEXCOORD1; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvT = TRANSFORM_TEX(v.uv, _Texture);
                o.uvM = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 c = tex2D(_Texture, i.uvT) * tex2D(_MainTex, i.uvM);
                if (_Color.r + _Color.g + _Color.b > 0.02) c.rgb *= _Color.rgb;
                return fixed4(c.rgb, 1.0);
            }
            ENDCG
        }
    }
}
