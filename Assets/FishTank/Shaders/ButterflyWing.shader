// Two-sided cutout wing with soft light from both sides and a little glow.
Shader "FishTank/ButterflyWing"
{
    Properties
    {
        _MainTex ("Wing", 2D) = "white" {}
        _Glow ("Glow", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Wing addshadow
        sampler2D _MainTex;
        half _Glow;
        struct Input { float2 uv_MainTex; };

        // Thin wings let light through, so both faces are lit alike.
        half4 LightingWing(SurfaceOutput s, half3 lightDir, half atten)
        {
            half light = 0.35 + 0.65 * abs(dot(s.Normal, lightDir));
            return half4(s.Albedo * _LightColor0.rgb * light * atten, 1);
        }

        void surf(Input i, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, i.uv_MainTex);
            clip(c.a - 0.5);
            o.Albedo = c.rgb;
            o.Emission = c.rgb * _Glow;
        }
        ENDCG
    }
}
