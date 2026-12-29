#ifndef FISHTANK_NOISE
#define FISHTANK_NOISE
float hash21 (float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x * 7.31);
}
float valueNoise (float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
}
float fbm (float2 p)
{
    float sum = 0, amplitude = 0.5;
    for (int i = 0; i < 4; i++) { sum += amplitude * valueNoise(p); p = p * 2.03 + 17.1; amplitude *= 0.5; }
    return sum / 0.9375;
}
#endif
