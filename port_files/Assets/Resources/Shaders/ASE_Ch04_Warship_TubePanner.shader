Shader "ASE/Ch04_Warship_TubePanner"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _MainTex_Speed ("MainTex_Speed", Vector) = (0.25,0,0,0)
        _MainTex_Color ("MainTex_Color", Color) = (0.22,0.49,0.83,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Cull Back
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_Speed;
            fixed4 _MainTex_Color;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + _MainTex_Speed.xy * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 mc = (_MainTex_Color.r + _MainTex_Color.g + _MainTex_Color.b > 0.02)
                    ? _MainTex_Color.rgb : fixed3(0.22, 0.49, 0.83);
                fixed a = saturate(tex.a * (_MainTex_Color.a > 0.01 ? _MainTex_Color.a : 1.0));
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(tex.rgb * mc * a, a);
            }
            ENDCG
        }
    }
}
