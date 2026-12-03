Shader "ASE/Ch01_GroundDisc_Colorable" {
Properties {
		_DiscColor ("DiscColor", Vector) = (1,1,1,1)
		_ColorHigh ("ColorHigh", Vector) = (0,0.4356611,1,0)
		_ColorHighMulti ("ColorHighMulti", Range(0, 2)) = 1
		_ColorHighPower ("ColorHighPower", Float) = 0
		_ColorLow ("ColorLow", Vector) = (1,0,0,0)
		_ColorLowMulti ("ColorLowMulti", Range(0, 2)) = 1
		_ColorLowPower ("ColorLowPower", Float) = 1
		_VertColorConstrast ("VertColorConstrast", Float) = 1.2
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

            half4 _ColorHigh;
			half4 _ColorLow;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                half4 tex = half4(1,1,1,1);
				half t = saturate(i.color.r * tex.r);
				half4 col = lerp(_ColorLow, _ColorHigh, t);
				col.rgb *= lerp(half3(0.65, 0.65, 0.7), half3(1,1,1), i.color.g);
				col.a = 1.0;
				return col;
            }
            ENDCG
        }
    }
    Fallback "Mobile/Diffuse"
}
