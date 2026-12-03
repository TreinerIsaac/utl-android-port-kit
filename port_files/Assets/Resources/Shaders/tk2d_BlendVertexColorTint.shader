Shader "tk2d/Custom/BlendVertexColorTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TintColor ("TintColor", Color) = (1,1,1,0)
        _FillColor ("FillColor", Color) = (1,1,1,0)
        _node_693 ("Fill Amount", Range(0,1)) = 0
        _FillAmount ("Fill Amount Alt", Range(0,1)) = 0
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        LOD 100
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TintColor;
            fixed4 _FillColor;
            fixed _node_693;
            fixed _FillAmount;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed alpha = tex.a * i.color.a * _Color.a;
                fixed3 rgb = tex.rgb * i.color.rgb * _Color.rgb;
                // Multiplicative tint from _TintColor (safe when _TintColor is white (1,1,1,1) on RR reward mats!)
                rgb *= lerp(fixed3(1.0, 1.0, 1.0), _TintColor.rgb, saturate(_TintColor.a));
                // White/tint flash strictly INSIDE sprite alpha via _node_693 / _FillAmount / _FillColor.a
                fixed fill = saturate(max(_node_693, _FillAmount));
                fixed3 flashCol = (_FillColor.a > 0.01) ? _FillColor.rgb : fixed3(1.0, 1.0, 1.0);
                rgb = lerp(rgb, flashCol, saturate(max(fill, _FillColor.a)));
                return fixed4(rgb, alpha);
            }
            ENDCG
        }
    }
}
