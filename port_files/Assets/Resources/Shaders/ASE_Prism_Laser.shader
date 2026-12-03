Shader "ASE/Prism_Laser" {
	Properties {
		_BeamScale ("BeamScale", Float) = 1
		_TextureSample0 ("Texture Sample 0", 2D) = "white" {}
		_TextureSample1 ("Texture Sample 1", 2D) = "white" {}
		_Vector0 ("Vector 0", Vector) = (1,0,0,0)
		_Vector1 ("Vector 1", Vector) = (1,0,0,0)
		_Tint_Color ("Tint_Color", Vector) = (1,0,0,0)
		_BeamPower ("BeamPower", Float) = 2
		_BeamOpacity ("BeamOpacity", Range(0, 1)) = 0.6200889
		_Add_Texture ("Add_Texture", Range(0, 1)) = 0.5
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

			sampler2D _TextureSample0;
			float4 _TextureSample0_ST;

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _TextureSample0);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_TextureSample0, i.uv);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
