Shader "Ch01_Terminal_Poo"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _USpeed ("U Speed", Float) = 0.5
        _VSpeed ("V Speed", Float) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _USpeed;
            float _VSpeed;
            fixed4 _Tint;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex) + float2(_USpeed, _VSpeed) * _Time.y;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
                fixed3 tint = (_Tint.r + _Tint.g + _Tint.b > 0.02) ? _Tint.rgb : fixed3(1,1,1);
                fixed a = col.a * (_Tint.a > 0.01 ? _Tint.a : 1.0);
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(col.rgb * tint, saturate(a));
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
