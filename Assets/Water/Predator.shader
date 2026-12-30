Shader "Sea/Predator"
{
    Properties { _MainTex ("Predators", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SeaNoise.cginc"
            sampler2D _MainTex;
            float _HitUntil;
            float4 _Region, _Stroke, _Tint, _Bite, _Death, _Jaw;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float2 local : TEXCOORD2;
                float depth : TEXCOORD3;
            };

            Varyings vert(appdata_img v)
            {
                Varyings o;
                float t = _Stroke.x;
                float orca = step(1.5,_Stroke.z);
                float flip = _Stroke.y;
                float u = v.texcoord.x;
                float h = (v.texcoord.y-.5)*_Region.w/_Region.z;
                // Integrate the tangent along the spine to keep each section's length
                // during a stroke. Fish yaw the tail, cetaceans pitch their flukes.
                float reach = max(0,.72-u);
                float2 spine = float2(max(u,.72)-.5,0);
                float angle = 0;
                [unroll] for (int j=0; j<6; j++)
                {
                    float d = reach*(j+.5)/6;
                    angle = (.76+.34*abs(_Bite.y))*d*sin(t-6.1*d)+.32*d*_Bite.z;
                    angle *= 1-.92*_Death.y;
                    spine -= float2(cos(angle),sin(angle))*(reach/6);
                }
                float2 axis = lerp(float2(.55,.835),float2(.96,-.28),orca);
                float3 p = float3(spine.x-h*sin(angle)*axis.x,spine.y*axis);
                p.y += h*cos(angle*axis.x);
                p.z -= .04*saturate(1-10*h*h)*sin(UNITY_PI*u);
                // Rotate each jaw around the corner of the mouth, leaving the gills fixed.
                float fish = step(.5,_Stroke.z)-orca;
                float hinge = lerp(.84-.055*fish-.035*orca,_Jaw.x,_Jaw.w);
                float seam = lerp(.48-.087*fish+.013*orca,_Jaw.y,_Jaw.w);
                float lower = 1-smoothstep(seam-.045,seam+.02,v.texcoord.y);
                float gape = _Bite.x*lerp(.52+.22*fish+.14*orca,_Jaw.z,_Jaw.w)-.08+.036*sin(t*.71);
                float rotation = lerp(.22,-.86,lower)*gape*smoothstep(hinge-.025,hinge+.062,u);
                float2 pivot = float2(hinge-.5,(seam-.5)*_Region.w/_Region.z);
                float sn = sin(rotation), cs = cos(rotation);
                p.xy = pivot + mul(float2x2(cs,-sn,sn,cs),p.xy-pivot);
                p.y += .038*_Bite.z*(u-.5);
                p.y = flip*(p.y+.009*sin(t*.47+u*3));
                // Keep the much larger jaw on the waterline as the back rises.
                p.y += .043*_Bite.y*(.18+.82*u)*(1-_Jaw.w*smoothstep(.57,.94,u));
                p.y -= flip*pivot.y*_Jaw.w*smoothstep(.3,.93,u);
                // Keep a rounded silhouette as the flank rolls through edge-on.
                float bank = _Death.x*(.91+.09*u);
                float width = length(float2(cos(bank),.52*sin(bank)));
                p.y = p.y*width + .058*sin(bank)*sin(UNITY_PI*u);
                o.depth = p.z;
                o.local = v.texcoord;
                o.uv = _Region.xy + v.texcoord*_Region.zw;
                o.position = UnityObjectToClipPos(float4(p,1));
                o.world = mul(unity_ObjectToWorld,float4(p,1)).xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = tex2D(_MainTex,i.uv)*_Tint;
                if (_Death.x > 1.36)
                {
                    float2 reverseUV = _Region.xy + float2(i.local.x,1-i.local.y)*_Region.zw;
                    c = lerp(c,tex2D(_MainTex,reverseUV)*_Tint,smoothstep(1.36,1.79,_Death.x));
                }
                float edge = min(min(i.local.x,1-i.local.x),min(i.local.y,1-i.local.y));
                c.a *= smoothstep(0,.013,edge);
                clip(c.a-.012);
                if (_Time.y < _HitUntil) return half4(1,1,1,c.a);
                float t = _Time.y;
                float2 p = i.world;
                float swell = sin(.62*p.x+1.19*p.y-1.65*t+.54*sin(.83*p.x-.47*p.y+.46*t));
                float chop = seaNoise(p*float2(5,11)+float2(.68,-.91)*t);
                float height = i.local.y+.074*swell+.14*(chop-.5)-i.depth;
                float submerged = 1-smoothstep(.12,.47,height+.19*_Bite.y-_Bite.w*.92);
                float sheen = 1-smoothstep(.008,.045,abs(chop-.52));
                c.rgb = lerp(c.rgb*1.08,c.rgb*float3(.27,.56,.67)+float3(.014,.059,.082),submerged);
                c.rgb += float3(.15,.43,.57)*sheen*(.045+.15*submerged);
                c.a *= (1-.48*submerged)*(1-.68*_Bite.w);
                c.rgb *= lerp(1,float3(.48,.73,.81),_Death.z);
                c.a *= 1-_Death.z;
                return c;
            }
            ENDCG
        }
    }
}
