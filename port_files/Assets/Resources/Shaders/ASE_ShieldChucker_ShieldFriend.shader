Shader "ASE/ShieldChucker_ShieldFriend" {
	Properties {
		_TextureSample0 ("Texture Sample 0", 2D) = "white" {}
		_VertextOffset ("Vertext Offset", Range(0, 1)) = 0.4591528
		_Opacity ("Opacity", Range(0, 1)) = 1
		[HideInInspector] _texcoord2 ("", 2D) = "white" {}
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] __dirty ("", Float) = 1
	}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		LOD 100
		Blend SrcAlpha OneMinusSrcAlpha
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
			half _Opacity;

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _TextureSample0);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_TextureSample0, i.uv);
				col.a *= _Opacity;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
