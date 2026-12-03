Shader "ASE/StarBurst" {
Properties {
		_ColorTint ("ColorTint", Vector) = (1,0.7144089,0,0)
		_CircularMask ("CircularMask", Range(0, 1)) = 0
		_RayPower ("RayPower", Range(0, 50)) = 7
		_RayMultiply ("RayMultiply", Range(0, 50)) = 3
		_MainTex ("MainTex", 2D) = "white" {}
		_RaySpeed01_X ("RaySpeed01_X", Float) = 0.1
		_RaySpeed01_Y ("RaySpeed01_Y", Float) = 0.1
		_RaySpeed02_X ("RaySpeed02_X", Float) = -0.1
		_RaySpeed02_Y ("RaySpeed02_Y", Float) = -0.1
		_Opacity ("Opacity", Range(0, 1)) = 1
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] __dirty ("", Float) = 1
	}
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        LOD 100
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
			float4 _MainTex_ST;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                half4 col = tex2D(_MainTex, i.uv) * i.color;
                // Evita flash branco sólido cobrindo a tela na estrela de defesa
                col.a *= 0.28;
                return col;
            }
            ENDCG
        }
    }
}
