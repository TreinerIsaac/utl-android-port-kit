Shader "ASE/Ch02_Tree" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		_RedXAmount ("RedXAmount", Range(-1, 1)) = 0
		_REDYAmount ("REDYAmount", Range(-1, 1)) = 0
		_RedZAmount ("RedZAmount", Range(-1, 1)) = 0
		_GreenXAmount ("GreenXAmount", Range(-1, 1)) = 0
		_GreenYAmount ("GreenYAmount", Range(-1, 1)) = 0
		_GreenZAmount ("GreenZAmount", Range(-1, 1)) = 0
		_BlueXAmount ("BlueXAmount", Range(-1, 1)) = 0
		_BlueYAmount ("BlueYAmount", Range(-1, 1)) = 0
		_BlueZAmount ("BlueZAmount", Range(-1, 1)) = 0
		_NoiseTex ("NoiseTex", 2D) = "white" {}
		_Speed01 ("Speed01", Vector) = (0,0,0,0)
		_Speed02 ("Speed02", Vector) = (0,0,0,0)
		_Speed03 ("Speed03", Vector) = (0,0,0,0)
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] __dirty ("", Float) = 1
	}
	SubShader {
		Tags { "Queue"="Geometry" "RenderType"="Opaque" }
		LOD 100
		ZWrite On
		Cull Back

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

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_MainTex, i.uv);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
