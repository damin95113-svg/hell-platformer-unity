// The camera's last step (Look.OnRenderImage): bloom, the grade of the floor's theme, vignette, hurt edge, flash, the iris between rooms.
// The grade is already a split tone: _Shadow (cool) and _High (warm) blend by luminance.
Shader "Hell/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _B1, _B2, _B3; float4 _MainTex_TexelSize;
        float4 _Dir, _Shadow, _High, _Lift, _Flash, _Iris, _Grain; // _Iris: centre uv, radius in screen heights, aspect; _Grain: amount, seed
        float _Thresh, _Bloom, _Sat, _Vig, _Hurt, _Aberr, _Px;
        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
        // what is bright enough to bleed, at half size
        half4 pre(v2f i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * .5;
            half3 c = (tex2D(_MainTex, i.uv + d).rgb + tex2D(_MainTex, i.uv - d).rgb + tex2D(_MainTex, i.uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, i.uv + float2(-d.x, d.y)).rgb) * .25;
            half top = max(c.r, max(c.g, c.b));
            return half4(c * (max(0, top - _Thresh) / max(top, 1e-4)), 1);
        }
        half4 blur(v2f i) : SV_Target
        {
            float2 d = _Dir.xy * _MainTex_TexelSize.xy;
            half3 c = tex2D(_MainTex, i.uv).rgb * .227027;
            c += (tex2D(_MainTex, i.uv + d * 1.384615).rgb + tex2D(_MainTex, i.uv - d * 1.384615).rgb) * .316216;
            c += (tex2D(_MainTex, i.uv + d * 3.230769).rgb + tex2D(_MainTex, i.uv - d * 3.230769).rgb) * .070270;
            return half4(c, 1);
        }
        half4 comp(v2f i) : SV_Target
        {
            float2 uv = i.uv, q = uv - .5;
            half3 c = half3(tex2D(_MainTex, uv + q * _Aberr).r, tex2D(_MainTex, uv).g, tex2D(_MainTex, uv - q * _Aberr).b);
            c += (tex2D(_B1, uv).rgb * .45 + tex2D(_B2, uv).rgb * .35 + tex2D(_B3, uv).rgb * .3) * _Bloom;
            half l = dot(c, half3(.299, .587, .114));
            c = lerp(l.xxx, c, _Sat);
            half t = smoothstep(0, .8, l);
            c = c * lerp(_Shadow.rgb, _High.rgb, t) + _Lift.rgb * (1 - t);
            half v = smoothstep(.38, .95, length(q * float2(1.1, 1.25)));
            c *= 1 - _Vig * v;
            c += half3(.6, .02, .08) * _Hurt * v;
            // film grain, one value per world pixel so the art stays crisp; out of the highlights, so shots stay clean (hash without sine: Dave Hoskins)
            float3 g = frac(floor(uv * float2(_Iris.w, 1) * _Px).xyx * .1031 + _Grain.y * float3(1, 1.7, 2.3));
            g += dot(g, g.yzx + 33.33);
            c += (frac((g.x + g.y) * g.z) - .5) * _Grain.x * (1 - t);
            c = lerp(c, _Flash.rgb, _Flash.a);
            float2 e = floor((uv - _Iris.xy) * float2(_Iris.w, 1) * _Px) / _Px; // the iris closes on the world's pixel grid
            c *= step(length(e), _Iris.z);
            return half4(saturate(c), 1);
        }
        ENDCG
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment pre
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment comp
            ENDCG }
    }
}
