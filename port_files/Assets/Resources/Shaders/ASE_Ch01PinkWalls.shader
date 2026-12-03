Shader "ASE/Ch01PinkWalls"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
        _WallTex ("WallTex", 2D) = "white" {}
        _RoofTex ("RoofTex", 2D) = "white" {}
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
                float2 uvMain : TEXCOORD0;
                float2 uvWall : TEXCOORD1;
                float2 uvRoof : TEXCOORD2;
                float topMask : TEXCOORD3;
            };

            sampler2D _MainTex; float4 _MainTex_ST;
            sampler2D _WallTex; float4 _WallTex_ST;
            sampler2D _RoofTex; float4 _RoofTex_ST;
            fixed4 _Color;

            v2f vert(appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uvMain = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvWall = TRANSFORM_TEX(v.uv, _WallTex);
                o.uvRoof = TRANSFORM_TEX(v.uv, _RoofTex);
                float3 wn = UnityObjectToWorldNormal(v.normal);
                o.topMask = smoothstep(0.45, 0.78, wn.y);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target {
                fixed3 mainCol = tex2D(_MainTex, i.uvMain).rgb;
                fixed3 wallCol = tex2D(_WallTex, i.uvWall).rgb;
                fixed3 roofCol = tex2D(_RoofTex, i.uvRoof).rgb;

                // If _WallTex is unassigned (defaults to pure white 1,1,1), fall back to _MainTex
                bool hasWall = (wallCol.r + wallCol.g + wallCol.b) < 2.98;
                fixed3 sideRgb = hasWall ? wallCol : mainCol;
                bool hasRoof = (roofCol.r + roofCol.g + roofCol.b) < 2.98;
                fixed3 topRgb = hasRoof ? roofCol : sideRgb;

                fixed3 tint = ((_Color.r + _Color.g + _Color.b) > 0.02) ? _Color.rgb : fixed3(1,1,1);
                fixed3 finalCol = lerp(sideRgb, topRgb, i.topMask) * tint;
                return fixed4(finalCol, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Mobile/Unlit (Supports Lightmap)"
}
