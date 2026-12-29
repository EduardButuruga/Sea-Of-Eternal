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
                float2 p = i.world;
                float depth = seaNoise(p*.16 + t*.035);
                float bend = seaNoise(p*float2(.58,.85) - t*.15);
                float chop = seaNoise(p*float2(1.7,4.2) - float2(.36,.88)*t);
                float ripple = seaNoise(p*float2(5,14) + float2(.7,-1.6)*t);
                // Crossing swells with shorter, steeper wind waves.
                float3 phase = float3(dot(p,float2(.59,1.52)),dot(p,float2(-1.32,2.7)),
                                      dot(p,float2(1.6,5.8))) - t*float3(1.9,2.58,3.65);
                phase += depth*4 + bend*2.7 + chop*float3(.25,.55,1.2);
                float h = dot(sin(phase),float3(.5,.31,.19));
                float slope = dot(cos(phase),float3(.34,.32,.34)) + .66*(chop-.5) + .38*(ripple-.5);
                float3 sea = lerp(float3(.003,.018,.036),float3(.014,.133,.153),
                                  saturate(.12+.46*depth+.28*h+.24*slope));
                float glint = pow(saturate(.64+.36*slope),12);
                float foam = smoothstep(.71,.86,h+.39*(chop-.5)+.27*(ripple-.5)) * (1-smoothstep(.04,.38,abs(slope+.15)));
                sea += float3(.18,.36,.39)*(glint*(.24+.76*ripple)+foam*(.56+.84*ripple));
                float shore = coastField(p);
                sea += saturate(shore*2)*float3(.012,.13,.115);
                return half4(breakingSurf(sea,p,shore,t),1);
            }
            ENDCG
        }
    }
}
