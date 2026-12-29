#include "SeaNoise.cginc"
sampler2D _Coast;
float4 _Map;

// Both materials sample the same continuous field, with 0.5 at the waterline.
float coastField(float2 p)
{
    float2 uv = (p-_Map.xy)*_Map.zw;
    float broad = tex2Dlod(_Coast,float4(uv,0,5.25)).r;
    float mid = tex2Dlod(_Coast,float4(uv,0,4.35)).r;
    float fine = tex2Dlod(_Coast,float4(uv,0,2.7)).r;
    return broad*.45 + mid*.4 + fine*.15;
}

float3 breakingSurf(float3 base, float2 p, float shore, float t)
{
    if (shore < .002 || shore > .89) return base;
    float swell = seaNoise(p*.42 + t*.035);
    float eddy = seaNoise(p*2.7 - float2(t*.28,t*.19));
    float bubbles = seaNoise(p*13 + eddy - t*.43);
    float time = frac(t*.275 + .19*swell);
    // A steep incoming crest collapses into a broad wash, then drains back.
    float run = saturate(time/.63);
    float back = smoothstep(.63,1,time);
    float front = .04 + .68*(1-(1-run)*(1-run)) - .31*back;
    float d = front - shore + (eddy-.5)*.084 + (bubbles-.5)*.044;
    float impact = smoothstep(.21,.49,front);
    float lip = 1-smoothstep(.008,.04+.024*impact,abs(d));
    float lace = smoothstep(.31,.77,bubbles*.72+eddy*.48);
    float froth = smoothstep(-.02,.04,d)*(1-smoothstep(.04,.15+.22*impact,d));
    float strength = smoothstep(0,.14,time)*(1-smoothstep(.68,1,time))*smoothstep(.005,.15,shore);
    float flooded = smoothstep(-.02,.03,d)*smoothstep(.42,.54,shore)*strength;
    base = lerp(base,float3(.032,.19,.19),flooded*.69);
    float foam = lip*(.62+.38*bubbles) + froth*lace*(.36+.56*impact);
    return lerp(base,float3(.78,.96,.96),saturate(foam*strength));
}
