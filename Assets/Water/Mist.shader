Shader "Hidden/Sea/Mist"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SeaNoise.cginc"
            sampler2D _MainTex;
            float4 _View;
            half4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv - .5;
                float2 p = _View.xy + uv*_View.zw;
                float t = _Time.y;
                float2 drift = p*float2(.084,.15) - t*float2(.032,.016);
                float veil = seaNoise(drift);
                veil = .56*veil + .3*seaNoise(drift*2.4+veil+t*.018)
                     + .14*seaNoise(drift*6.2 + veil - t*.04);
                float edge = smoothstep(.035,.46,dot(uv,uv));
                float fog = smoothstep(.31,.77,veil)*(.20+.41*edge);
                half4 scene = tex2D(_MainTex,i.uv);
                float luma = dot(scene.rgb,float3(.213,.715,.072));
                float3 cold = lerp(scene.rgb,luma.xxx,.14)*float3(.79,.94,1.02);
                cold = lerp(cold,float3(.17,.254,.283),fog);
                cold *= 1-edge*(.57+.045*sin(t*1.14));
                return half4(cold,scene.a);
            }
            ENDCG
        }
    }
}
