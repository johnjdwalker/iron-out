#ifndef IRON_NOISE
#define IRON_NOISE
float Hash3(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float Noise3(float3 x)
{
    x = float3(dot(x, float3(0, .8, .6)), dot(x, float3(-.8, .36, -.48)), dot(x, float3(-.6, -.48, .64))); // turned, so the grid never lines up with walls
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1,0,0)), f.x), lerp(Hash3(i + float3(0,1,0)), Hash3(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(Hash3(i + float3(0,0,1)), Hash3(i + float3(1,0,1)), f.x), lerp(Hash3(i + float3(0,1,1)), Hash3(i + 1), f.x), f.y), f.z);
}
// bends the normal by how fast a height changes across the surface
float3 BumpNormal(float3 n, float3 wp, float h, float k)
{
    float3 dx = ddx(wp), dy = ddy(wp); float3 a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a);
    float3 g = sign(det) * (ddx(h) * a + ddy(h) * b); return normalize(abs(det) * n - k * g + 1e-9 * n);
}
#endif
