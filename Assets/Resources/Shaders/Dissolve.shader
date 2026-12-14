// The summoning circle: black ink with a soft red light, forming out of nothing in blotches with a glowing rim.
// Sheet channels: R = ink, G = light falling off around it, B = inside the circle. Vertex alpha = how much of it is there (0-1).
// The light is computed above 1 (HDR) and rolled off, so it blooms softly without a post effect.
// The noise is fixed to the cell (CELL px, one fx_circle frame), so the turning runes do not drag it along.
Shader "Hell/Dissolve"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #define CELL 128.0
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.col = v.color; return o; }
            float hash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float2 px = floor(i.uv * _MainTex_TexelSize.zw); px.x = fmod(px.x, CELL);
                float n = noise(px / 11) * .6 + noise(px / 4 + 17) * .4;
                n = saturate((n - .2) / .6);
                float there = i.col.a * 1.16 - n; // above 0: formed; just above: the burning rim
                if (there <= 0) return 0;
                float rim = (1 - saturate(there / .16)) * step(i.col.a, .995);
                float pulse = .85 + .15 * sin(_Time.y * 4);
                float light = c.g * c.g * (1 - c.r) * pulse + rim * max(c.g, .25 * c.b) * 1.6;
                float3 hdr = float3(2.1, .10, .07) * light + float3(2.2, .55, .2) * rim * c.g;
                return fixed4((1 - exp(-hdr)) * i.col.rgb, max(c.r, c.b * .5) * saturate(there / .05));
            }
            ENDCG
        }
    }
}
