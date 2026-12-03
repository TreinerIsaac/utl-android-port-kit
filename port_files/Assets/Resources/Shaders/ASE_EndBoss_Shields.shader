Shader "ASE/EndBoss_Shields"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _NoiseTex ("NoiseTex", 2D) = "white" {}
        _HighlightTex ("HighlightTex", 2D) = "white" {}
        _MainTexAmount ("MainTexAmount", Float) = 0.4
        _MainTexSpeed_X ("MainTexSpeed_X", Float) = 0
        _MainTexSpeed_Y ("MainTexSpeed_Y", Float) = 0.3
        _NoiseTexSpeed_X ("NoiseTexSpeed_X", Float) = 0
        _NoiseTexSpeed_Y ("NoiseTexSpeed_Y", Float) = 0.3
        _Opacity ("Opacity", Range(0,1)) = 1
        _DissolveAmount ("DissolveAmount", Range(0,1)) = 1
        _Color ("Color", Color) = (0.0,0.70,1.0,1)
        _Color0 ("Color0", Color) = (0.04,1.0,0.0,1)
        _Color2 ("Color2", Color) = (0.0,0.70,1.0,1)
        _Color_Fill ("Color_Fill", Color) = (1,0.9,0.33,0)
        _EnviroColor ("EnviroColor", Color) = (1,1,1,1)
        _FillColor ("FillColor", Color) = (1,1,1,0)
        _HitFlash ("HitFlash", Range(0,1)) = 0
        _FlashColor ("FlashColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Overlay" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _NoiseTex; float4 _NoiseTex_ST;
            float _MainTexSpeed_X; float _MainTexSpeed_Y;
            float _NoiseTexSpeed_X; float _NoiseTexSpeed_Y;
            fixed _Opacity;
            fixed4 _Color; fixed4 _Color2; fixed4 _EnviroColor; fixed4 _FillColor;
            half _HitFlash; fixed4 _FlashColor;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvN : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + float2(_MainTexSpeed_X, _MainTexSpeed_Y) * _Time.y;
                o.uvN = TRANSFORM_TEX(v.uv, _NoiseTex) + float2(_NoiseTexSpeed_X, _NoiseTexSpeed_Y) * _Time.y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                fixed n = tex2D(_NoiseTex, i.uvN).r;
                fixed3 tint = (_Color2.r + _Color2.g + _Color2.b > 0.02) ? _Color2.rgb
                            : ((_Color.r + _Color.g + _Color.b > 0.02) ? _Color.rgb : fixed3(0.2, 0.75, 1.0));
                if (_EnviroColor.r + _EnviroColor.g + _EnviroColor.b > 0.05) tint *= _EnviroColor.rgb;
                fixed a = saturate(col.a * (0.45 + n * 0.55) * saturate(_Opacity));
                fixed3 c = col.rgb * tint * a;
                c = lerp(c, _FillColor.rgb * a, saturate(_FillColor.a));
                c = lerp(c, _FlashColor.rgb * a, saturate(_HitFlash));
                return fixed4(c, a);
            }
            ENDCG
        }
    }
}
