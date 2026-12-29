// Logo on a light rounded plate that looks set into the wood: dark rim, soft inner shadow, room light.
Shader "FishTank/InlaidLogo"
{
    Properties
    {
        _MainTex ("Logo (transparent)", 2D) = "white" {}
        _Plate ("Plate colour", Color) = (0.95,0.92,0.85,1)
        _Aspect ("Plate width / height", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Plate;
        float _Aspect;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            // Distance to a rounded rectangle, in units of the plate height (negative inside).
            float2 p = (IN.uv_MainTex - 0.5) * float2(_Aspect, 1), halfSize = float2(_Aspect, 1) * 0.5;
            const float radius = 0.12;
            float2 q = abs(p) - halfSize + radius;
            float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - radius;
            clip(-d);
            float2 uv = (IN.uv_MainTex - 0.5) * 1.18 + 0.5; // margin around the logo
            float inside = all(uv > 0 && uv < 1);
            fixed4 logo = tex2D(_MainTex, uv);
            float3 c = lerp(_Plate.rgb, logo.rgb, logo.a * inside);
            c *= lerp(1, 0.72, smoothstep(-0.07, -0.02, d));
            c = lerp(c, float3(0.16, 0.09, 0.04), smoothstep(-0.028, -0.02, d));
            o.Albedo = c;
            o.Emission = c * 0.35; // stays readable on the walls that face away from the sun
        }
        ENDCG
    }
}
