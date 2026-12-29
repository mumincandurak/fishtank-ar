// OpenCV camera model; the values come from CameraCalibration.Apply.
float4 _CamF; // fx fy cx cy
float4 _CamD; // k1 k2 p1 p2
float4 _CamS; // width height k3 -

float2 DistortNormalized(float2 p)
{
    float r2 = dot(p, p), radial = 1 + r2 * (_CamD.x + r2 * (_CamD.y + r2 * _CamS.z));
    return p * radial + float2(2 * _CamD.z * p.x * p.y + _CamD.w * (r2 + 2 * p.x * p.x),
                               _CamD.z * (r2 + 2 * p.y * p.y) + 2 * _CamD.w * p.x * p.y);
}

// Texture coordinate (origin bottom left) to normalised camera coordinates without distortion.
float2 UvToNormalized(float2 uv)
{
    float2 px = float2(uv.x, 1 - uv.y) * _CamS.xy - 0.5; // OpenCV: the first pixel centre is (0, 0)
    float2 p0 = (px - _CamF.zw) / _CamF.xy, p = p0;
    for (int i = 0; i < 6; i++) p += p0 - DistortNormalized(p);
    return p;
}
