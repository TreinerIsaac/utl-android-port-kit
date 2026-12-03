Shader "ASE/GroundDisc"
{
    Properties
    {
        _ColorDisc ("ColorDisc", Color) = (0,0,0,0.24)
        _power ("power", Float) = 1
        _multi ("multi", Float) = 1
        _alpha ("alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorDisc;
            half _alpha;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                float2 d = i.uv * 2.0 - 1.0;
                float radial = saturate(1.0 - dot(d, d));
                fixed a = saturate(radial * max(_ColorDisc.a, 0.24) * (_alpha > 0.01 ? _alpha : 1.0));
                return fixed4(_ColorDisc.rgb, a);
            }
            ENDCG
        }
    }
}
