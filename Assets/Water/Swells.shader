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
                float3 phase = float3(dot(p,float2(.62,1.19)),dot(p,float2(-.96,2.1)),
                                      dot(p,float2(1.25,4.4))) - t*float3(1.65,2.22,3.1);
                // The primary crest also drives WaterContact spray.
                phase.x += .54*sin(dot(p,float2(.83,-.47))+t*.46);
                phase.yz += depth*3 + bend*2.1 + chop*float2(.45,1.05);
                float h = dot(sin(phase),float3(.5,.31,.19));
                float slope = dot(cos(phase),float3(.34,.32,.34)) + .66*(chop-.5) + .38*(ripple-.5);
                float3 sea = lerp(float3(.007,.043,.071),float3(.026,.192,.222),
                                  saturate(.12+.46*depth+(.28*h+.24*slope)*lerp(.26,1,_Weather.z)));
                float glint = pow(saturate(.6+.4*slope),15);
                float gust = seaGust(t);
                float foam = smoothstep(.70-.12*gust,.88,h+.32*(chop-.5)+.23*(ripple-.5))
                           * (1-smoothstep(.04,.46,abs(slope+.15)));
                sea += float3(.15,.31,.33)*glint*(.24+.76*ripple);
                sea += float3(.43,.62,.68)*foam*(.32+.94*ripple)*_Weather.z*_Weather.z;
                sea += float3(.38,.28,.11)*glint*_Weather.w;
                sea += float3(.46,.69,1)*seaLightning(t)*(.08+.76*glint+.38*foam);
                float shore = coastField(p);
                sea += saturate(shore*2)*float3(.012,.13,.115);
                return half4(breakingSurf(sea,p,shore,t),1);
            }
            ENDCG
        }
    }
}
