// Live video with the screen region replaced by the rendered window image.
// Every output pixel is undistorted and sent through the homography "camera image -> window texture".
Shader "FishTank/Composite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Camera", 2D) = "black" {}
        _WindowTex ("Window", 2D) = "black" {}
        _Blend ("Blend", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CameraModel.cginc"
            sampler2D _MainTex, _WindowTex;
            float4x4 _CameraToWindow;
            float _Blend;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 video = tex2D(_MainTex, i.uv);
                float3 h = mul((float3x3)_CameraToWindow, float3(UvToNormalized(i.uv), 1));
                float2 uv = h.xy / h.z;
                fixed4 window = tex2D(_WindowTex, uv);
                // Coverage: distance to the nearest screen edge in output pixels.
                float2 edge = min(uv, 1 - uv) / max(fwidth(uv), 1e-6);
                float inside = saturate(min(edge.x, edge.y) + 0.5);
                return fixed4(lerp(video.rgb, window.rgb, inside * _Blend), 1);
            }
            ENDCG
        }
    }
}
