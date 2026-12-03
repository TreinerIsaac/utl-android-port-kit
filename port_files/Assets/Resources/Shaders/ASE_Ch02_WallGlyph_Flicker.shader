Shader "ASE/Ch02_WallGlyph_Flicker"
{
    Properties
    {
        _MainColor ("MainColor", Color) = (0,1,0.27,1)
        _FlickerTex ("FlickerTex", 2D) = "white" {}
        _AlphaWidth ("AlphaWidth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _FlickerTex;
            float4 _FlickerTex_ST;
            fixed4 _MainColor;
            float _AlphaWidth;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _FlickerTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_FlickerTex, i.uv);
                fixed3 mc = (_MainColor.r + _MainColor.g + _MainColor.b > 0.02) ? _MainColor.rgb : fixed3(0,1,0.27);
                fixed pulse = 0.8 + 0.2 * sin(_Time.y * 5.0);
                fixed a = saturate(tex.a * pulse * saturate(_AlphaWidth));
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(tex.rgb * mc * a, a);
            }
            ENDCG
        }
    }
}
