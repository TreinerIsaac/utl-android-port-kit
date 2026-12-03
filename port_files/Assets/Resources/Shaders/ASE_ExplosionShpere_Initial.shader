Shader "ASE/ExplosionShpere_Initial" {
	Properties {
		_Noise_Texture ("Noise_Texture", 2D) = "white" {}
		_NoiseColor ("NoiseColor", Vector) = (0.9757375,1,0,0)
		_NoiseColor2 ("NoiseColor2", Vector) = (0.9757375,1,0,0)
		_Tip_Color ("Tip_Color", Vector) = (0,0,0,0)
		_Panner_Speed ("Panner_Speed", Vector) = (0,0,0,0)
		_Texture_Tiling ("Texture_Tiling", Vector) = (2,2,0,0)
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

			sampler2D _Noise_Texture;
			float4 _Noise_Texture_ST;

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _Noise_Texture);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_Noise_Texture, i.uv);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
