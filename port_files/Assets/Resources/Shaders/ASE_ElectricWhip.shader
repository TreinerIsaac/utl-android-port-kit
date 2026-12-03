Shader "ASE/ElectricWhip"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _MainTex_02 ("MainTex_02", 2D) = "white" {}
        _TimeScale ("TimeScale", Float) = 50
        _Alpha ("Alpha", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Front
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _MainTex_02; float4 _MainTex_02_ST;
            float _TimeScale;
            fixed _Alpha;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv1 : TEXCOORD0; float2 uv2 : TEXCOORD1; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float t = _Time.x * _TimeScale * 0.25;
                o.uv1 = TRANSFORM_TEX(v.uv, _MainTex) + float2(t, 0);
                o.uv2 = TRANSFORM_TEX(v.uv, _MainTex_02) - float2(t * 0.7, 0);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c1 = tex2D(_MainTex, i.uv1);
                fixed4 c2 = tex2D(_MainTex_02, i.uv2);
                fixed3 rgb = saturate(c1.rgb + c2.rgb * 0.6);
                fixed a = saturate(max(c1.a, c2.a) * _Alpha);
                if (i.color.r + i.color.g + i.color.b > 0.02) rgb *= i.color.rgb;
                if (i.color.a > 0.01) a *= i.color.a;
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
