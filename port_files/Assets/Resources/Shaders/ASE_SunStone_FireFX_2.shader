Shader "ASE/SunStone_FireFX_2" {
	Properties {
		_Texture ("Texture", 2D) = "white" {}
		_Opacity ("Opacity", Range(0, 1)) = 1
		_Power ("Power", Range(0, 3)) = 3
		_Color1 ("Color 1", Vector) = (0,0,0,0)
		_Color2 ("Color 2", Vector) = (1,0.1497379,0,0)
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

			sampler2D _Texture;
			float4 _Texture_ST;
			half _Opacity;

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _Texture);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_Texture, i.uv);
				col *= i.color;
				col.a *= _Opacity;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
