Shader "Sea/Swells"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Surf.cginc"
            struct Varyings { float4 position : SV_POSITION; float2 world : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = seaPixel(i.world);
                float depth = seaNoise(p*.16 + t*.035);
                float bend = seaNoise(p*float2(.58,.85) - t*.15);
                float chop = seaNoise(p*float2(1.7,4.2) - float2(.36,.88)*t);
                float ripple = seaNoise(p*float2(2.8,12) + float2(.48,-1.35)*t);
                // Crossing swells with shorter, steeper wind waves.
                float3 phase = float3(dot(p,float2(.62,1.19)),dot(p,float2(-.96,2.1)),
                                      dot(p,float2(1.25,4.4))) - t*float3(1.65,2.22,3.1);
                // The primary crest also drives WaterContact spray.
                phase.x += .54*sin(dot(p,float2(.83,-.47))+t*.46);
                phase.yz += depth*3 + bend*2.1 + chop*float2(.45,1.05);
                float h = dot(sin(phase),float3(.5,.31,.19));
                float slope = dot(cos(phase),float3(.34,.32,.34)) + .66*(chop-.5) + .38*(ripple-.5);
                // Deep blue troughs and stepped turquoise wave faces.
                float level = saturate(.17+.46*depth+(.28*h+.24*slope)*lerp(.48,1,_Weather.z));
                float band = floor(level*8+.5)/8;
                float3 sea = lerp(float3(.009,.051,.104),float3(.022,.215,.265),band);
                sea += float3(.018,.064,.055)*step(.70,band);
                // Break reflections into short horizontal streaks along lit slopes.
                float shine = .58*slope+.78*ripple+.22*chop;
                float glint = .08*step(.91,shine)+.23*step(1.09,shine)+.48*step(1.27,shine);
                float gust = seaGust(t);
                float foam = smoothstep(.70-.12*gust,.88,h+.32*(chop-.5)+.23*(ripple-.5))
                           * (1-smoothstep(.04,.46,abs(slope+.15)));
                foam = floor(saturate(foam*(.32+.94*ripple))*4+.5)/4;
                sea += float3(.19,.42,.49)*glint;
                sea += float3(.50,.72,.74)*foam*_Weather.z*_Weather.z;
                sea += float3(.38,.28,.11)*glint*_Weather.w*(1-_VoyageSky.x);
                float twilight = _VoyageSky.y + _VoyageSky.z;
                if (_VoyageSky.x + twilight > 0)
                {
                    // Sky positions are relative to the camera, wave facets stay in world space.
                    float2 d = (p-_WorldSpaceCameraPos.xy)/unity_OrthoParams.y;
                    float aspect = unity_OrthoParams.x/unity_OrthoParams.y;
                    d.y -= .27;
                    float rough = .35+.65*_Weather.z;
                    d.x += ((ripple-.5)*.045+(chop-.5)*.074)*rough;
                    float glitter = smoothstep(.44,.9,ripple*.72+chop*.24+slope*.28);
                    if (twilight > 0)
                    {
                        float sunset = step(_VoyageSky.y,_VoyageSky.z);
                        float2 sun = d-float2(lerp(-.135,.3,sunset)*aspect,.045);
                        float spread = .09+.14*saturate(-sun.y)+.04*rough;
                        float trail = exp2(-sun.x*sun.x/(spread*spread)-abs(sun.y)*2.9);
                        float glow = exp2(-48*dot(sun,sun));
                        float core = 1-smoothstep(.047,.079,length(sun*float2(1,.94)));
                        float3 gold = lerp(float3(1,.64,.19),float3(1,.29,.067),sunset);
                        float sparkle = trail*(.08+1.6*glitter+.68*glint)+.31*glow;
                        sea += (gold*sparkle+float3(1,.8,.41)*core*(.7+ripple))
                             * twilight*(.42+.58*_Weather.w);
                    }
                    d.x -= _VoyageSky.w*aspect;
                    float disc = 1-smoothstep(.046,.065,length(d*float2(1,.88)));
                    float halo = exp2(-65*dot(d,d));
                    float width = .085+.13*saturate(-d.y)+.07*rough;
                    float path = exp2(-d.x*d.x/(width*width)-abs(d.y)*3.2);
                    float silver = disc*(.44+.72*ripple)+.24*halo+path*(.06+1.4*glitter);
                    sea += float3(.62,.85,1)*silver*_VoyageSky.x*(1-twilight)*(.52+.48*_Weather.w);
                }
                sea += float3(.46,.69,1)*seaLightning(t)*(.08+.76*glint+.38*foam);
                float shore = coastField(p);
                sea += floor(saturate(shore*2)*6+.5)/6*float3(.016,.16,.12);
                return half4(breakingSurf(sea,p,shore,t),1);
            }
            ENDCG
        }
    }
}
