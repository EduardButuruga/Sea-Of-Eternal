Shader "Sea/WindCanvas"
{
    Properties { _MainTex ("Ship", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "SeaNoise.cginc"
        sampler2D _MainTex;
        float4 _Size, _Tint, _LampsUV, _Sinking, _Region, _MainTex_TexelSize;
        float _Mirror, _Fleet, _Livery, _HitUntil;

        half4 shipColor(float2 uv)
        {
            half4 color = tex2D(_MainTex,uv);
            if (_Fleet > .5)
            {
                color.a = smoothstep(.31,.82,color.a);
                float navy = smoothstep(.001,.019,color.b-color.r);
                float gold = smoothstep(.18,.65,color.r)*saturate((color.r-color.b)*3);
                if (_Livery > 1.5)
                {
                    color.rgb = lerp(color.rgb, color.b*float3(2.45,.24,.14), navy);
                    color.rgb += float3(.65,.085,.005)*gold;
                }
                else if (_Livery > .5)
                {
                    float value = dot(color.rgb,float3(.31,.55,.14));
                    color.rgb = value*float3(.45,1.56,1.36) + float3(.04,.9,.65)*gold;
                    color.rgb += navy*float3(.004,.064,.04);
                }
                else color.rgb *= float3(1.13,1.17,1.22);
            }
            return color * _Tint;
        }
        ENDCG

        // Composite the reflected ship and additive lamp trails before the hull.
        Pass
        {
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            // A ship already drawn closer to the water must occlude later reflections.
            Stencil { Ref 128 ReadMask 128 Comp NotEqual }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            sampler2D _SeaCoastMask, _PierMask;
            float4 _SeaCoastMap, _PierMap;
            float _Swell;
            struct Reflection
            {
                float4 position : SV_POSITION;
                float2 world : TEXCOORD0;
                float4 lamps : TEXCOORD1;
                float scale : TEXCOORD2;
                float2 hull : TEXCOORD3;
            };

            float2 lampPosition(float2 uv)
            {
                float2 local = (uv-.5)*float2(_Mirror,-1)*_Size.xy;
                return mul(unity_ObjectToWorld,float4(local,0,1)).xy;
            }

            Reflection vert(appdata_img v)
            {
                Reflection o;
                float2 a = lampPosition(_LampsUV.xy);
                float2 b = lampPosition(_LampsUV.zw);
                o.lamps = float4(a,b);
                o.scale = length(unity_ObjectToWorld._m00_m10);
                float2 center = unity_ObjectToWorld._m03_m13;
                float2 lo = center-float2(.66*_Size.x,1.23*_Size.y)*o.scale;
                float2 hi = center+float2(.66*_Size.x,-.4*_Size.y)*o.scale;
                if (_VoyageSky.x > 0)
                {
                    lo = min(lo,min(a,b)-float2(.75,2.25)*o.scale);
                    hi = max(hi,max(a,b)+float2(.75,0)*o.scale);
                }
                o.world = lerp(lo,hi,v.texcoord*(1-step(.6,_Sinking.x)));
                // Mirror across a horizontal waterline so a rolling deck tilts the other way.
                float waterline = center.y-.465*_Size.y*o.scale;
                float2 reflected = float2(o.world.x,waterline+(waterline-o.world.y)/.68);
                float2 local = mul((float2x2)unity_WorldToObject,reflected-center);
                o.hull = .5+local/_Size.xy;
                o.position = UnityWorldToClipPos(float3(o.world,unity_ObjectToWorld._m23));
                return o;
            }

            half4 frag(Reflection i) : SV_Target
            {
                float2 p = (floor(i.world*32)+.5)/32;
                float2 coast = (p-_SeaCoastMap.xy)*_SeaCoastMap.zw;
                float wet = 1-smoothstep(.08,.55,tex2D(_SeaCoastMask,coast).r);
                float2 pier = (p-_PierMap.xy)*_PierMap.zw;
                if (all(pier > 0) && all(pier < 1))
                    wet *= 1-tex2Dlod(_PierMask,float4(pier,0,0)).a;
                float t = _Time.y;
                float warp = seaChop(p,t)-.5;
                float ripple = seaRipple(p,t);
                // The same chop and ripples as Swells. Distortion grows away from the keel.
                float height = saturate(i.hull.y);
                float amplitude = (.014+.17*_Swell)*(.3+.7*height);
                float2 uv = i.hull + amplitude*float2(1.46*warp+ripple-.5,.54*(ripple-.5)-.38*warp);
                float inside = all(uv>=0) && all(uv<=1) ? 1 : 0;
                uv = saturate(uv);
                if (_Fleet > .5)
                {
                    uv.x = .5+(uv.x-.5)*_Mirror;
                    uv = (_Region.xy+clamp(uv*_Region.zw,.5,_Region.zw-.5))*_MainTex_TexelSize.xy;
                }
                half4 hull = shipColor(uv);
                float visibility = (1-smoothstep(.57,1,height))*(.55-.24*height);
                float breaks = smoothstep(.16,.76,ripple+.25*warp);
                float opacity = hull.a*inside*wet*visibility*(1-.64*_Swell*breaks)
                              * (1-smoothstep(0,.6,_Sinking.x));
                float3 reflected = hull.rgb*float3(.65,.77,.86)+float3(.004,.023,.042);
                float2 depth = (i.lamps.yw-p.y)/i.scale;
                float2 x = (p.x-i.lamps.xz)/i.scale + warp*(.16+.2*depth)*(.4+_Swell);
                float2 width = .09+.115*saturate(depth);
                float2 trail = exp2(-x*x/(width*width)-1.48*depth);
                trail *= smoothstep(.06,.32,depth)*(1-smoothstep(1.45,2.25,depth));
                float sparkle = .1+1.65*smoothstep(.29,.82,ripple+.28*warp);
                float fade = _VoyageSky.x*(1-saturate(_Sinking.x*3))*_Tint.a;
                float3 lamps = float3(1,.47,.085)*(trail.x+trail.y)*sparkle*wet*fade;
                return half4(reflected*opacity+lamps,opacity);
            }
            ENDCG
        }
        Pass
        {
            Stencil { Ref 128 WriteMask 128 Comp Always Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 _Yard, _Foot;
            float _Pressure;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 surface : TEXCOORD1;
                float cloth : TEXCOORD2;
                float2 world : TEXCOORD3;
                float2 deck : TEXCOORD4;
            };

            Varyings vert(appdata_img v)
            {
                Varyings o;
                float2 uv = v.texcoord;
                float x = .5 + (uv.x-.5)*_Mirror;
                float u = (x-_Yard.x)/(_Yard.z-_Yard.x);
                float top = lerp(_Yard.y,_Yard.w,saturate(u));
                float bottom = lerp(_Foot.x,_Foot.y,saturate(u));
                float h = (1-uv.y-top)/(bottom-top);
                float falloff = smoothstep(0,.27,h)*(1-smoothstep(.86,1.14,h));
                float panel = smoothstep(-.075,.13,u)*(1-smoothstep(.97,1.22,u));
                float cloth = falloff*panel;
                if (_Fleet > 1.5 && _Size.x > 3)
                {
                    float aft = smoothstep(.06,.14,x)*(1-smoothstep(.22,.29,x));
                    cloth += aft*smoothstep(.29,.44,1-uv.y)*(1-smoothstep(.51,.61,1-uv.y));
                }
                float t = _Time.y;
                float ripple = sin(9*u+3*h-5.3*t) + .43*sin(16*u-5*h-7.4*t);
                // Pressure bows the center out of the picture plane. Smaller folds travel towards the clew.
                float billow = sin(UNITY_PI*saturate(h)) * sin(UNITY_PI*saturate(u));
                float3 p = float3(v.vertex.xy*_Size.xy,0);
                p.z = -(.16+.075*_Pressure)*billow - cloth*.024*ripple;
                p.x += _Mirror*cloth*(.065*_Pressure + .013*ripple + .019*sin(4*t-5*h));
                p.y += cloth*(.026*_Pressure + .022*ripple*saturate(h));
                o.surface = p;
                o.world = mul(unity_ObjectToWorld,float4(p,1)).xy;
                o.cloth = cloth;
                o.deck = float2(x,1-uv.y);
                o.position = UnityObjectToClipPos(float4(p,1));
                o.uv = _Fleet > .5 ? (_Region.xy+float2(x,uv.y)*_Region.zw)*_MainTex_TexelSize.xy : uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 color = shipColor(i.uv);
                float3 n = normalize(cross(ddx(i.surface),ddy(i.surface)));
                n *= sign(n.z);
                float light = dot(n,float3(-.48,.61,.63))-.63;
                color.rgb *= 1 + .52*i.cloth*light;
                if (_VoyageSky.x > 0)
                {
                    float2 a = (i.deck-_LampsUV.xy)*_Size.xy;
                    float2 b = (i.deck-_LampsUV.zw)*_Size.xy;
                    float r2 = min(dot(a,a),dot(b,b));
                    float flame = .94+.06*sin(_Time.y*6+i.world.x*3);
                    float lamp = _VoyageSky.x*flame*(1-saturate(_Sinking.x*3));
                    float glow = exp2(-25*r2);
                    float core = exp2(-360*r2);
                    color.rgb += float3(1,.45,.095)*lamp*(.65*glow+2.6*core);
                    color.a = max(color.a, lamp*(.28*glow+.72*core));
                }
                if (_Sinking.x > 0)
                {
                    float wave = .046*sin(5*i.world.x+3*_Time.y)+.023*sin(14*i.world.x-4*_Time.y);
                    float height = i.world.y - _Sinking.y + wave;
                    float wet = 1-smoothstep(-.16,.11,height);
                    color.rgb *= 1-.52*saturate(_Sinking.x*2);
                    color.rgb += float3(1,.24,.025)*_Sinking.z*saturate(1-height*.48);
                    color.rgb = lerp(color.rgb,float3(.038,.16,.19),wet*.76);
                    color.a *= smoothstep(-.37,.055,height);
                }
                clip(color.a-.01);
                if (_Time.y < _HitUntil) color.rgb = 1;
                return color;
            }
            ENDCG
        }
    }
}
