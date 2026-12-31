// What the calibrated camera would film: desk, base board, monitor and the four markers.
Shader "Hidden/FishTank/SimulatedCamera"
{
    Properties { _Markers ("Markers", 2D) = "white" {} _Screen ("Screen", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "CameraModel.cginc"
            sampler2D _Markers, _Screen;
            float4x4 _CameraToW; // rotation
            float4 _Eye, _ScreenSize; // screen: width height, w = show the window image
            float4 _MarkerAt[4]; // centre x y, height z, side
            float4 _MarkerTurn[4]; // cos, sin of the marker angle, slope x y
            float _Noise, _Seed;

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21) + _Seed); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float3 Shade(float2 uv)
            {
                float3 d = mul((float3x3)_CameraToW, float3(UvToNormalized(uv), 1));
                if (d.z > -1e-3) return 0.55; // above the horizon: a plain wall
                float2 p = _Eye.xy - d.xy * _Eye.z / d.z;
                float3 c = lerp(float3(0.50, 0.36, 0.22), float3(0.60, 0.45, 0.29), 0.5 + 0.5 * sin(p.y * 0.35 + 3 * sin(p.x * 0.01)));
                float2 size = _ScreenSize.xy * 0.5;
                if (all(abs(p) < size + float2(65, 45))) c = float3(0.72, 0.70, 0.66);
                if (all(abs(p) < size + 8)) c = 0.04;
                if (all(abs(p) < size)) c = _ScreenSize.w > 0 ? tex2Dlod(_Screen, float4(p / _ScreenSize.xy + 0.5, 0, 0)).rgb : float3(0.55, 0.60, 0.66);
                for (int i = 0; i < 4; i++)
                {
                    float3 m = _MarkerAt[i].xyz;
                    float side = _MarkerAt[i].w;
                    float2 t = _MarkerTurn[i].xy, s = _MarkerTurn[i].zw, from = _Eye.xy - m.xy;
                    float2 e = from + d.xy * (m.z + dot(s, from) - _Eye.z) / (d.z - dot(s, d.xy)); // plane with the slope s
                    e += s * dot(s, e) * (sqrt(1 + dot(s, s)) - 1) / max(dot(s, s), 1e-9); // length on the slope
                    float2 q = float2(t.x * e.x + t.y * e.y, t.x * e.y - t.y * e.x) / side + 0.5;
                    if (all(q > -0.13 && q < 1.13)) c = 0.88;
                    if (all(q > 0 && q < 1)) c = lerp(0.05, 0.88, tex2Dlod(_Markers, float4((q.x + i) / 4, q.y, 0, 0)).r);
                }
                return c * (1.05 - 0.0004 * length(p - float2(120, 80)));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 c = 0;
                for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++)
                    c += Shade(i.uv + (float2(x, y) - 1) / 3 / _CamS.xy) / 9;
                float2 px = floor(i.uv * _CamS.xy);
                float n = Hash(px) + Hash(px + 17.3) + Hash(px + 41.7) - 1.5; // standard deviation 0.5
                return fixed4(saturate(c + n * 2 * _Noise), 1);
            }
            ENDCG
        }
    }
}
