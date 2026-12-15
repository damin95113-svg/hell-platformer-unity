// The light buffer laid over the scenery: everything drawn before this quad is multiplied by ambient + lamps (1 = unchanged, up to 2).
// The quad covers the camera's view, so its uv is the buffer's uv. Light falls in steps on the world's pixel grid (_Steps, 0 = smooth).
Shader "Hell/Shade"
{
    Properties { _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend DstColor SrcColor // dst * src * 2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _HellLight; float _Steps;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.world = mul(unity_ObjectToWorld, v.vertex).xy; return o; }
            float bayer(float2 p)
            {
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int x = (int)fmod(abs(p.x), 4), y = (int)fmod(abs(p.y), 4);
                return (m[x + y * 4] + .5) / 16;
            }
            half4 frag(v2f i) : SV_Target
            {
                half3 l = tex2D(_HellLight, i.uv).rgb;
                if (_Steps > 0)
                {
                    half top = max(l.r, max(l.g, l.b));
                    half q = floor(top * _Steps + bayer(floor(i.world))) / _Steps;
                    l *= q / max(top, 1e-4);
                }
                return half4(min(l, 2) * .5, 1);
            }
            ENDCG
        }
    }
}
