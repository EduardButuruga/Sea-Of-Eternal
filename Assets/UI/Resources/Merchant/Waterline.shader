Shader "Voyage/Chest Waterline"
{
    Properties { [PerRendererData] _MainTex ("Chest atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            fixed4 frag(v2f_img i) : SV_Target
            {
                // Four 48x36 cells. Keep the refracted sample inside its own sprite.
                float2 pixel = floor(i.uv * _MainTex_TexelSize.zw) + 0.5;
                float2 p = float2(fmod(pixel.x, 48), pixel.y) - float2(24, 18);
                float t = _Time.y;
                float depth = sin(p.x * 0.32 + t * 3) + sin(t * 2) - 1 - p.y;
                float shift = sin(p.y * 1.3 + t * 4) * saturate(depth) * 1.5;
                pixel.x += clamp(p.x + shift, -23.5, 23.5) - p.x;
                fixed4 color = tex2D(_MainTex, pixel * _MainTex_TexelSize.xy);
                if (depth > 0)
                {
                    color.rgb = lerp(color.rgb, float3(0.02, 0.42, 0.54), 0.53);
                    color.a *= 0.54 * saturate(1 - depth / 16);
                }

                float rim = abs(length(float2(p.x / (22 + sin(t * 3)), depth / 4)) - 1);
                float ripple = step(rim, 0.1) * step(-1, depth);
                float foam = max(ripple, step(abs(depth), 0.72) * color.a);
                foam *= 0.62 + 0.3 * sin(p.x * 0.54 - t * 3);
                color.rgb = lerp(color.rgb, float3(0.73, 1, 1), foam);
                color.a = max(color.a, foam);
                return color;
            }
            ENDCG
        }
    }
}
