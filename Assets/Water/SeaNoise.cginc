// Rain, wind, swell and sunlight from SeaAtmosphere.
float4 _Weather;
// Night, dawn, sunset and the horizontal position of the moon relative to the camera.
float4 _VoyageSky;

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

// The camera schedules both materials and the delayed thunder together.
float _StrikeTime;
float seaLightning(float t)
{
    float age = t - _StrikeTime;
    return smoothstep(0,.055,age)*(1-smoothstep(.055,.68,age));
}

float seaNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f*f*(3-2*f);
    return lerp(lerp(seaHash(i), seaHash(i+float2(1,0)), f.x),
                lerp(seaHash(i+float2(0,1)), seaHash(i+1), f.x), f.y);
}

// Keep the water surface and the reflected sprites on the same wave field.
float seaChop(float2 p, float t)
{
    return seaNoise(p*float2(1.7,4.2)-float2(.36,.88)*t);
}

float seaRipple(float2 p, float t)
{
    return seaNoise(p*float2(2.8,12)+float2(.48,-1.35)*t);
}
