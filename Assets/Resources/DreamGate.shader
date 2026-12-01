Shader "Dreamscape/DreamGate"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Vertex
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Vertex input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float t = _Time.y;
                // Uma silhueta de arco com laterais retas e topo arredondado.
                float2 arch = float2(abs(p.x), max(0.0, abs(p.y) - 0.40) * 2.0);
                float edge = length(arch) - 0.79;
                float inside = 1.0 - smoothstep(-0.02, 0.005, edge);
                float rim = exp(-abs(edge) * 42.0);
                float halo = exp(-abs(edge) * 11.0);

                float2 flow = p * float2(1.0, 1.35);
                float angle = atan2(flow.y, flow.x + 0.0001);
                float radius = length(flow);
                float silk = sin(23.0 * radius - 4.0 * angle + t * 2.0 +
                                 1.7 * sin(3.0 * angle + t * 0.5));
                float ribbons = pow(saturate(silk * 0.5 + 0.5), 5.0);
                float light = ribbons * (0.54 + 0.18 * sin(p.y * 5.0 - t));
                half3 violet = half3(0.08, 0.045, 0.23);
                half3 cyan = half3(0.21, 0.88, 1.12);
                half3 gold = half3(1.65, 0.89, 0.42);
                half3 color = violet * inside + cyan * (light * inside + halo * 0.18) + gold * rim;
                float alpha = saturate(inside * 0.95 + halo * 0.52);
                alpha *= 1.0 - smoothstep(0.90, 1.0, max(abs(p.x), abs(p.y)));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
