Shader "Sea/Wake"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SeaNoise.cginc"
            struct Particle
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };
            Varyings vert(Particle v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.color = v.color;
                o.uv = 2*v.uv-1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 bead = (floor(i.uv*5)+.5)/5;
                float r = dot(bead,bead);
                float2 p = (floor(i.world*48)+.5)/48;
                float grain = seaNoise(p*23 + _Time.y*.65);
                float lace = seaNoise(p*float2(12,17) + grain*.85 - _Time.y*.36);
                float rim = r + .62*(lace-.5) + .38*(grain-.5);
                float coverage = (1-smoothstep(.04,.98,rim))*(.3+.7*smoothstep(.2,.8,grain));
                i.color.a *= floor(coverage*4+.5)/4;
                i.color.rgb *= grain > .58 ? float3(1.14,1.15,1.12) :
                    (grain > .34 ? float3(.79,1,1.04) : float3(.48,.75,.88));
                return i.color;
            }
            ENDCG
        }
    }
}
