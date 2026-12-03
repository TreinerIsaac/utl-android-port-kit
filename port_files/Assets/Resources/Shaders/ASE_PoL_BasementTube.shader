Shader "ASE/PoL_BasementTube"
{
    Properties
    {
        _ColorMain ("ColorMain", Color) = (1,0,0.72,0.27)
        _HighlightColor ("HighlightColor", Color) = (1,0.63,0.84,1)
        _StrokeColor ("StrokeColor", Color) = (0.47,0,0.23,0)
        _Fresnel_Power ("Fresnel_Power", Float) = 40
        _Fresnel_Multiply ("Fresnel_Multiply", Float) = 12
        _DotPower ("DotPower", Float) = 80
        _DotMultiply ("DotMultiply", Float) = 1.03
        _Opacity ("Opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorMain;
            fixed4 _HighlightColor;
            float _Fresnel_Power;
            float _Fresnel_Multiply;
            fixed _Opacity;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wd : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wd = WorldSpaceViewDir(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float ndv = saturate(abs(dot(normalize(i.wn), normalize(i.wd))));
                float fresnel = saturate(pow(1.0 - ndv, max(1.0, _Fresnel_Power * 0.1)) * saturate(_Fresnel_Multiply * 0.15));
                fixed3 mc = (_ColorMain.r + _ColorMain.g + _ColorMain.b > 0.02) ? _ColorMain.rgb : fixed3(1,0,0.72);
                fixed3 hc = (_HighlightColor.r + _HighlightColor.g + _HighlightColor.b > 0.02) ? _HighlightColor.rgb : fixed3(1,0.63,0.84);
                fixed3 rgb = lerp(mc, hc, fresnel);
                fixed a = saturate(max(_ColorMain.a, 0.25) + fresnel * 0.45) * (_Opacity > 0.01 ? _Opacity : 1.0);
                return fixed4(rgb, saturate(a));
            }
            ENDCG
        }
    }
}
