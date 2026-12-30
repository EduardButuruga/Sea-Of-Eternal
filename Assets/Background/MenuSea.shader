Shader "SeaOfEternal/MenuSea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sunset", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _MenuTime;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            // The light and horizon coordinates are relative to the sunset illustration.
            half4 frag(Varyings input) : SV_Target
            {
                float2 grid = float2(640, 360);
                float2 uv = (floor(input.uv * grid) + 0.5) / grid;
                float t = floor(_MenuTime * 15) / 15;
                half4 c = tex2D(_MainTex, uv);
                float2 p = uv * float2(1672, 941);

                if (uv.y < 0.29)
                {
                    float depth = smoothstep(0, 0.09, 0.29 - uv.y);
                    float swell = sin(p.y * 0.16 + t * 2.2 + sin(p.x * 0.025 + t));
                    float ripple = sin(p.y * 0.53 - t * 3.3 + p.x * 0.054);
                    float crest = saturate(swell * 0.6 + ripple * 0.55);
                    float reflection = saturate(1 - abs(uv.x - 0.754) * 11);
                    c.rgb *= 1 + depth * 0.19 * swell;
                    c.rgb += lerp(float3(0.04,0.27,0.36), float3(1,0.62,0.16), reflection)
                        * depth * pow(crest, 6) * (0.32 + reflection);
                }

                float2 delta = p - float2(1535, 484);
                float pulse = pow(0.5 + 0.5 * cos(t * 1.6), 5);
                float beam = saturate(1 - abs(delta.y + delta.x * sin(t * 1.6) * 0.12)
                    / (4 + abs(delta.x) * 0.09));
                c.rgb += float3(1,0.61,0.21) * (0.38 * pulse * beam * saturate(1 - abs(delta.x)/330)
                    + (0.25 + pulse) * saturate(1 - length(delta)/35));

                // Wing tips follow the flap while the flock glides across the horizon.
                float2 flock = float2(frac(t / 38 + 0.38) * 1900 - 100, 435 + sin(t * 0.52) * 16);
                if (abs(p.x - flock.x) < 120 && abs(p.y - flock.y) < 85)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float2 bird = p - flock - float2(-i * 22, sin(i * 4.0) * 21 + i * 6);
                        float x = abs(bird.x) / (11 - i);
                        float wing = x * (4 + sin(t * 5 + i * 1.7) * 6) - 5*x*x;
                        float silhouette = saturate(2.2 - x - abs(bird.y - wing)) * saturate(9 - 9*x);
                        c.rgb = lerp(c.rgb, float3(0.012,0.025,0.055), silhouette);
                    }
                }
                return c * input.color;
            }
            ENDCG
        }
    }
}
