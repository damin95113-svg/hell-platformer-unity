// A sprite burning away in blotches: it chars, a hot rim eats through it, then nothing is left. Vertex alpha = how much is left (0-1).
Shader "Hell/Burn"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.col = v.color; return o; }
            float hash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float2 px = floor(i.uv * _MainTex_TexelSize.zw);
                float n = saturate((noise(px / 9) * .6 + noise(px / 3.5 + 17) * .4 - .2) / .6);
                float there = i.col.a * 1.2 - n;
                if (there <= 0) return 0;
                float gone = step(i.col.a, .995), rim = (1 - saturate(there / .09)) * gone;
                c.rgb *= lerp(1, lerp(.12, 1, saturate((there - .05) / .45)), gone);
                c.rgb = lerp(c.rgb, float3(1, .62, .22), rim);
                return c;
            }
            ENDCG
        }
    }
}
