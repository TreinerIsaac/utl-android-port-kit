Shader "ASE/LightDoor"
{
    Properties
    {
        _NoiseTex ("NoiseTex", 2D) = "white" {}
        _ColorAll ("ColorAll", Color) = (1,1,1,1)
        _LightDoorColor ("LightDoorColor", Color) = (0.7,0.5,1,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _BaseGlowAmount ("BaseGlowAmount", Range(0,2)) = 0.6
        _BaseGlowPower ("BaseGlowPower", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _NoiseTex;
            float4 _NoiseTex_ST;
            fixed4 _ColorAll;
            fixed4 _LightDoorColor;
            fixed _Opacity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _NoiseTex) + float2(0.0, _Time.y * 0.25);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 n = tex2D(_NoiseTex, i.uv);
                fixed3 tint = _LightDoorColor.rgb;
                if (_ColorAll.r + _ColorAll.g + _ColorAll.b > 0.02) tint *= _ColorAll.rgb;
                fixed a = saturate((0.35 + n.r * 0.65) * _Opacity * max(_LightDoorColor.a, 0.4));
                return fixed4(tint * (0.65 + n.rgb * 0.55), a);
            }
            ENDCG
        }
    }
}
