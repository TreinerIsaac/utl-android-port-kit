Shader "ASE/Ch01_sky" {
Properties {
		_Color ("Color", Vector) = (1,0,0.989954,1)
		_Multiply ("Multiply", Float) = 3
		_Power ("Power", Float) = 3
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

            half4 _Color;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                half4 col = i.color;
				col.rgb = lerp(half3(0.45, 0.72, 0.98), _Color.rgb, saturate(i.color.r));
				return col;
            }
            ENDCG
        }
    }
    Fallback "Mobile/Diffuse"
}
