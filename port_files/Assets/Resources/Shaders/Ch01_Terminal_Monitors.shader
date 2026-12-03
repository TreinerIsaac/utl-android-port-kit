Shader "Ch01_Terminal_Monitors"
{
    Properties
    {
        _Maintex ("Maintex", 2D) = "white" {}
        _MainTex ("MainTex", 2D) = "white" {}
        _ScanlineTex ("ScanlineTex", 2D) = "white" {}
        _SpeedScanline ("SpeedScanline", Vector) = (0,1,0,0)
        _Multiply ("Multiply", Float) = 1
        _VertexPaint_Texture ("VertexPaint_Texture", Float) = 0
        _Float0 ("Float0", Float) = 0.27
        _Color ("Color", Color) = (1,1,1,1)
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

            sampler2D _Maintex;
            float4 _Maintex_ST;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _ScanlineTex;
            float4 _ScanlineTex_ST;
            float4 _SpeedScanline;
            float _Multiply;
            float _VertexPaint_Texture;
            float _Float0;
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvS : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _Maintex);
                o.uvS = TRANSFORM_TEX(v.uv, _ScanlineTex) + _SpeedScanline.xy * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 mTex = tex2D(_Maintex, i.uv) * tex2D(_MainTex, i.uv);
                fixed4 scan = tex2D(_ScanlineTex, i.uvS);

                fixed cMax = max(i.color.r, max(i.color.g, i.color.b));
                fixed cMin = min(i.color.r, min(i.color.g, i.color.b));
                fixed cSum = i.color.r + i.color.g + i.color.b;
                bool hasColoredVert = (cSum > 0.05) && ((cMax - cMin) > 0.05 || cSum < 2.85);
                fixed3 holoTint = hasColoredVert ? i.color.rgb : fixed3(0.26, 0.84, 0.98);
                if ((_Color.r + _Color.g + _Color.b) > 0.02 && (_Color.r + _Color.g + _Color.b) < 2.95)
                {
                    holoTint *= _Color.rgb;
                }

                fixed3 baseRgb = mTex.rgb * holoTint;
                fixed scanMod = 0.72 + scan.r * 0.45;
                fixed alpha = saturate(mTex.a * ((i.color.a > 0.01) ? i.color.a : 1.0) * (0.72 + scan.a * 0.25) * 0.85);
                return fixed4(baseRgb * scanMod, alpha);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
