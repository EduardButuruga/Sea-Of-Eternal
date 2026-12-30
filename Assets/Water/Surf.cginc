#include "SeaNoise.cginc"
sampler2D _Coast;
float4 _Map;

// Keep both sides of the shoreline on the same world-space pixel grid.
float2 seaPixel(float2 world)
{
    return (floor(world*32)+.5)/32;
}

// Both materials sample the same field across the waterline.
float coastField(float2 p)
{
    float2 uv = (p-_Map.xy)*_Map.zw;
    float broad = tex2Dlod(_Coast,float4(uv,0,5.25)).r;
    float mid = tex2Dlod(_Coast,float4(uv,0,4.35)).r;
    float fine = tex2Dlod(_Coast,float4(uv,0,2.7)).r;
    float shore = broad*.35 + mid*.36 + fine*.29;
    if (shore < .32 || shore > .95) return shore;

    // Ignore narrow gaps between beach tiles without clipping the incoming foam.
    float2 dx = float2(1.05*_Map.z,0);
    float2 dy = float2(0,1.05*_Map.w);
    float nearSea = min(min(tex2Dlod(_Coast,float4(uv+dx,0,2)).r,
                            tex2Dlod(_Coast,float4(uv-dx,0,2)).r),
                        min(tex2Dlod(_Coast,float4(uv+dy,0,2)).r,
                            tex2Dlod(_Coast,float4(uv-dy,0,2)).r));
    return lerp(shore,1,smoothstep(.32,.54,shore)*smoothstep(.06,.68,nearSea));
}

float surfPhase(float2 p, float t)
{
    return t*1.72 + 1.65*seaNoise(p*.36 + t*.038) + .36*sin(dot(p,float2(.8,.65))-t*.57);
}

// Continuous run-up and slower drainage. The sand darkens behind the moving edge.
float swashFront(float2 p, float t)
{
    float phase = surfPhase(p,t);
    return .57 - .165*cos(phase+.24*(1-cos(phase)));
}

float3 breakingSurf(float3 base, float2 p, float shore, float t)
{
    if (shore < .002 || shore > .94) return base;
    float phase = surfPhase(p,t);
    float front = swashFront(p,t);
    float eddy = seaNoise(p*2.35 - float2(t*.28,t*.19));
    float2 drift = float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
    float bubbles = .65*seaNoise(drift*11 + eddy - t*.43)
                  + .35*seaNoise(p*23 + eddy*2 + t*.65);
    float fingers = seaNoise(drift*1.28 + eddy*.36 + t*.13);
    float d = front-shore + (fingers-.5)*.135 + (eddy-.5)*.085 + (bubbles-.5)*.045;
    float flood = smoothstep(-.036,.078,d);
    float impact = .5+.5*sin(phase+.36);
    float lip = 1-smoothstep(.002,.063+.022*impact,abs(d));
    float lace = smoothstep(.34,.81,bubbles*.84+eddy*.32);
    float froth = flood*(1-smoothstep(.05,.21+.16*impact,d));
    // The following crest approaches while the previous sheet is still receding.
    float crest = cos(phase-7.5*shore+3.1+(eddy-.5)*.55);
    float breaker = smoothstep(.6,.995,crest)*smoothstep(.01,.22,shore)
                  * (1-smoothstep(.33,.56,shore));
    float3 shallow = lerp(float3(.16,.122,.079),float3(.025,.182,.194),flood);
    float seam = 1-smoothstep(.045,.215,abs(shore-.5));
    base = lerp(base,shallow,seam*.86);
    base = lerp(base,float3(.044,.21,.206),flood*smoothstep(.51,.68,shore)*.62);
    float foam = lip*(.42+.44*impact)*(.34+.87*bubbles)
               + froth*lace*(.46+.47*impact) + breaker*(.18+.59*lace);
    float coverage = floor(saturate(foam)*5+.5)/5;
    float3 spray = foam > .64 ? float3(.84,.98,1) :
                   (foam > .32 ? float3(.45,.84,.89) : float3(.20,.59,.65));
    return lerp(base,spray,coverage*lerp(.55,1,_Weather.z));
}
