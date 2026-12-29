// Translucent, two-sided vertex-coloured membrane for the sports tents.
Shader "FishTank/Membrane"
{
    Properties { _Alpha ("Alpha", Range(0, 1)) = 0.78 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade
        struct Input { float4 color : COLOR; };
        half _Alpha;
        void surf(Input i, inout SurfaceOutput o)
        {
            o.Albedo = i.color.rgb;
            o.Emission = i.color.rgb * 0.15;
            o.Alpha = _Alpha;
        }
        ENDCG
    }
}
