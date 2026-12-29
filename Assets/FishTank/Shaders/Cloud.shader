// Soft cloud on stacked flat layers. Vertex colour: r = seed, g = brightness (0 for the ground shadow), a = opacity.
Shader "FishTank/Cloud"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Noise.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            v2f vert (appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv * 2.2 + i.color.r * 91.7;
                float n = fbm(q + 0.6 * fbm(q * 1.7));
                float body = saturate(1 - dot(i.uv, i.uv)) * (0.25 + 1.3 * n);
                float alpha = smoothstep(0.3, 0.75, body) * i.color.a;
                float3 light = lerp(float3(0.62, 0.68, 0.76), float3(1, 1, 1), saturate(body * 1.3)) * i.color.g;
                return fixed4(light, alpha);
            }
            ENDCG
        }
    }
}
