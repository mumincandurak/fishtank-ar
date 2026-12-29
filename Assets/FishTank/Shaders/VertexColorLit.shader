// Lambert lighting with the colour from mesh vertices. Procedural noise gives the uneven look of aerial photos:
// _Mottle = strength on hard surfaces; (1 - vertex alpha) = how much a surface is dry, patchy grass.
Shader "FishTank/VertexColorLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _DryColor ("Dry grass", Color) = (0.56,0.47,0.31,1)
        _Mottle ("Mottle", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0
        #include "Noise.cginc"
        fixed4 _Color, _DryColor;
        half _Mottle;
        struct Input { float4 color : COLOR; float3 worldPos; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 c = IN.color.rgb * _Color.rgb;
            if (_Mottle > 0)
            {
                float2 p = IN.worldPos.xy;
                float grass = 1 - IN.color.a;
                float patches = fbm(p / 70), clumps = fbm(p / 11 + 40), grain = valueNoise(p / 1.7);
                c = lerp(c, _DryColor.rgb, grass * 0.75 * smoothstep(0.42, 0.68, patches));
                c *= 1 + grass * ((clumps - 0.5) * 0.9 + (grain - 0.5) * 0.3);
                c *= 1 + _Mottle * ((clumps - 0.5) * 0.5 + (grain - 0.5) * 0.25);
            }
            o.Albedo = c;
        }
        ENDCG
    }
    FallBack "VertexLit"
}
