Shader "ASE/WeaponDissolve" {
	Properties {
		_MainTex ("MainTex", 2D) = "white" {}
		[PerRendererData] _FillColor ("FillColor", Vector) = (1,1,1,0)
		_DissolveTex ("DissolveTex", 2D) = "white" {}
		[PerRendererData] _TintColor ("TintColor", Vector) = (1,1,1,0)
		_Fill ("Fill", Vector) = (1,1,1,0)
		[PerRendererData] _EnviroColor ("EnviroColor", Vector) = (1,1,1,0)
		_OpacityMask ("OpacityMask", Range(0, 1)) = 0
		_Opacity ("Opacity", Range(0, 1)) = 0
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] _texcoord2 ("", 2D) = "white" {}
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

			sampler2D _MainTex;
			float4 _MainTex_ST;
			half4 _TintColor;
			half4 _FillColor;
			half4 _EnviroColor;
			half _Opacity;

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				half4 col = tex2D(_MainTex, i.uv);
				if (_TintColor.a > 0.001) { col.rgb *= _TintColor.rgb; }
				col.rgb = lerp(col.rgb, _FillColor.rgb, saturate(_FillColor.a));
				col.a *= _Opacity;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
