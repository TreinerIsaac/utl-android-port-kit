Shader "ASE/Computer_Monitor_2"
{
    Properties
    {
        _Maintex ("Maintex", 2D) = "white" {}
        _ScanlineTex ("ScanlineTex", 2D) = "white" {}
        _SpeedScanline ("SpeedScanline", Vector) = (0,-1,0,0)
        _Tiling ("Tiling", Vector) = (1,1.59,0,0)
        _Multiply ("Multiply", Float) = 0.19
        _VertexPaint_Texture ("VertexPaint_Texture", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "IgnoreProjector"="True" }
        Cull Back
        ZWrite On
        Blend SrcAlpha One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Maintex; float4 _Maintex_ST;
            sampler2D _ScanlineTex; float4 _ScanlineTex_ST;
            float4 _SpeedScanline;
            float4 _Tiling;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvS : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _Maintex);
                float2 tl = (abs(_Tiling.x) + abs(_Tiling.y) > 0.01) ? _Tiling.xy : float2(1,1);
                o.uvS = TRANSFORM_TEX(v.uv, _ScanlineTex) * tl + _SpeedScanline.xy * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_Maintex, i.uv);
                fixed3 scan = tex2D(_ScanlineTex, i.uvS).rgb;
                fixed a = col.a * (i.color.a > 0.01 ? i.color.a : 1.0);
                return fixed4(col.rgb * (0.75 + scan * 0.35), a);
            }
            ENDCG
        }
    }
}
