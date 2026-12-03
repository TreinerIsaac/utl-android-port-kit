Shader "ASE/ReflectorPanel"
{
    Properties
    {
        _Texture ("Texture", 2D) = "white" {}
        _TextureSample1 ("TextureSample1", 2D) = "white" {}
        _MainColor ("MainColor", Color) = (1,1,1,1)
        _PannerDirection ("PannerDirection", Vector) = (0.1,0,0,0)
        _Power ("Power", Float) = 2
        _TextureScale ("TextureScale", Float) = 0.3
        _Opacity ("Opacity", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Texture; float4 _Texture_ST;
            sampler2D _TextureSample1; float4 _TextureSample1_ST;
            fixed4 _MainColor;
            float4 _PannerDirection;
            float _TextureScale;
            fixed _Opacity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv1 : TEXCOORD0; float2 uv2 : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float sc = (_TextureScale > 0.01) ? _TextureScale : 1.0;
                o.uv1 = TRANSFORM_TEX(v.uv, _Texture) * sc + _PannerDirection.xy * _Time.y;
                o.uv2 = TRANSFORM_TEX(v.uv, _TextureSample1);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 t1 = tex2D(_Texture, i.uv1);
                fixed4 t2 = tex2D(_TextureSample1, i.uv2);
                fixed3 mc = (_MainColor.r + _MainColor.g + _MainColor.b > 0.02) ? _MainColor.rgb : fixed3(1,1,1);
                fixed a = saturate(t1.a * t2.a * (_Opacity > 0.01 ? _Opacity : 0.6));
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(t1.rgb * t2.rgb * mc, a);
            }
            ENDCG
        }
    }
}
