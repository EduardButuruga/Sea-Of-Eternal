// Shared by whitecaps, wind streaks and the camera vignette.
float seaGust(float t)
{
    return .5 + .32*sin(t*1.14) + .18*sin(t*2.37+.8);
}

float seaHash(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// Offset each strike inside its own interval so flashes never cluster.
float seaLightning(float t)
{
    float cycle = floor(t/18);
    float age = t - cycle*18 - 4 - 7*seaHash(float2(cycle,3.7));
    return smoothstep(0,.055,age)*(1-smoothstep(.055,.68,age));
}

float seaNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(seaHash(i), seaHash(i+float2(1,0)), f.x),
                lerp(seaHash(i+float2(0,1)), seaHash(i+1), f.x), f.y);
}
