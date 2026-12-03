Shader "ASE/Ch01CaveENtranceFloor"
{
    Properties
    {
        _Multiply ("Multiply", Float) = 1
        _Power ("Power", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 c = max(i.color.rgb, fixed3(0.08, 0.08, 0.08));
                return fixed4(c, 1.0);
            }
            ENDCG
        }
    }
}
