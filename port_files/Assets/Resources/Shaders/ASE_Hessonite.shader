Shader "ASE/Hessonite" {
	Properties {
		[PerRendererData] _FillColor ("FillColor", Vector) = (0,0,0,0)
		[PerRendererData] _TintColor ("TintColor", Vector) = (0,0,0,0)
		[PerRendererData] _EnviroColor ("EnviroColor", Vector) = (1,1,1,0)
		_MainTex ("MainTex", 2D) = "white" {}
		[PerRendererData] _RimColor ("RimColor", Vector) = (1,0,0,0)
		[PerRendererData] _WeaponColor ("WeaponColor", Vector) = (1,0,0,0)
		_RimColorX ("RimColorX", Range(-1, 1)) = 0
		_RimColorY ("RimColorY", Range(-1, 1)) = 0
		_RimColorZ ("RimColorZ", Range(-1, 1)) = 0
		_RimColorMultiply ("RimColorMultiply", Float) = 0
		_RimColorPower ("RimColorPower", Float) = 0
		_TextureOffset ("TextureOffset", Vector) = (0,0,0,0)
		_TextureSample0 ("Texture Sample 0", 2D) = "white" {}
		_TextureSample1 ("Texture Sample 1", 2D) = "white" {}
		_TextureSample2 ("Texture Sample 2", 2D) = "white" {}
		_CapeSparklesSpeed ("CapeSparklesSpeed", Float) = 1
		[HideInInspector] _texcoord ("", 2D) = "white" {}
		[HideInInspector] _texcoord2 ("", 2D) = "white" {}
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
			half4 _TintColor;
			half4 _FillColor;
			half4 _EnviroColor;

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
				return col;
			}
			ENDCG
		}
	}
	Fallback "Mobile/Unlit (Supports Lightmap)"
}
