Shader "ASE/Ch02_VertexPaintAndTexture"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _Texture ("Texture", 2D) = "white" {}
        _TextureSample0 ("TextureSample0", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Back
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uv0 : TEXCOORD1;
                float topMask : TEXCOORD2;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _Texture;
            sampler2D _TextureSample0; float4 _TextureSample0_ST;
            fixed4 _Color;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uv0 = TRANSFORM_TEX(v.uv, _TextureSample0);
                float3 wn = UnityObjectToWorldNormal(v.normal);
                o.topMask = smoothstep(0.55, 0.85, wn.y);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed4 tex = tex2D(_MainTex, i.uv) * tex2D(_Texture, i.uv) * tex2D(_TextureSample0, i.uv0);
                fixed3 tint = ((_Color.r + _Color.g + _Color.b) > 0.02) ? _Color.rgb : fixed3(1,1,1);
                fixed3 sideCol = tex.rgb * tint;

                // Use meaningful vertex color on horizontal caps/margins if non-black, non-white, and non-flat-gray;
                // otherwise blend to matching alien-moon deep blue-indigo cap to hide UV gray border padding.
                fixed vcSum = i.color.r + i.color.g + i.color.b;
                fixed vcMax = max(i.color.r, max(i.color.g, i.color.b));
                fixed vcMin = min(i.color.r, min(i.color.g, i.color.b));
                bool vcUseful = (vcSum > 0.05) && (vcSum < 2.85) && ((vcMax - vcMin) > 0.04);
                fixed3 capCol = vcUseful ? (i.color.rgb * tint) : fixed3(0.24, 0.25, 0.54);

                // Meshes with m_Normals: 0 have wn.y == 0 (topMask == 0); recover cap mask from v.color.a
                // and #8c8e8b gray UV margin detection paired with meaningful vertex color.
                half alphaMask = smoothstep(0.15, 0.75, i.color.a);
                half grayDist = max(abs(tex.r - 0.549), max(abs(tex.g - 0.557), abs(tex.b - 0.545)));
                half grayMargin = (1.0 - smoothstep(0.025, 0.075, grayDist)) * (vcUseful ? 1.0 : 0.0);
                half blendMask = saturate(max(i.topMask, max(alphaMask, grayMargin)));

                fixed3 finalCol = lerp(sideCol, capCol, blendMask);
                return fixed4(finalCol, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Unlit (Supports Lightmap)"
}
