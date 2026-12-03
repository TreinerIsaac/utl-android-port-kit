Shader "ASE/Ch04_Warship_Hallway_FloorLight"
{
    Properties
    {
        _Main ("Main", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _Scale ("Scale", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Overlay" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Main;
            float4 _Main_ST;
            sampler2D _MainTex;
            float4 _MainTex_ST;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvM : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _Main);
                o.uvM = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 c = tex2D(_Main, i.uv) * tex2D(_MainTex, i.uvM);
                if (i.color.r + i.color.g + i.color.b > 0.02) c.rgb *= i.color.rgb;
                if (i.color.a > 0.01) c.a *= i.color.a;
                return c;
            }
            ENDCG
        }
    }
}
