// Céu de sonho para as fases: degradê de três cores, estrelas, nebulosa, nuvens e um astro (sol ou lua).
// Tudo procedural, sem texturas. Usado como skybox (RenderSettings.skybox).
Shader "Dreamscape/Dream Sky"
{
    Properties
    {
        _Top ("Topo", Color) = (0.1, 0.2, 0.5, 1)
        _Horizon ("Horizonte", Color) = (0.9, 0.7, 0.5, 1)
        _Bottom ("Baixo", Color) = (0.05, 0.05, 0.08, 1)
        _HorizonSharp ("Nitidez do horizonte", Range(0.5, 8)) = 2.5
        _Stars ("Estrelas", Range(0, 2)) = 0
        _Nebula ("Nebulosa", Color) = (0, 0, 0, 0)
        _Clouds ("Nuvens", Color) = (1, 1, 1, 0)
        _CloudScale ("Escala das nuvens", Range(0.5, 6)) = 2
        _SunDir ("Direção do astro", Vector) = (0.3, 0.4, 0.8, 0)
        _SunColor ("Cor do astro", Color) = (1, 0.9, 0.7, 1)
        _SunSize ("Tamanho do astro", Range(0, 0.2)) = 0.04
        _SunGlow ("Halo do astro", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Top, _Horizon, _Bottom, _Nebula, _Clouds, _SunDir, _SunColor;
            float _HorizonSharp, _Stars, _CloudScale, _SunSize, _SunGlow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash3(i), hash3(i + float3(1,0,0)), f.x),
                                 lerp(hash3(i + float3(0,1,0)), hash3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0,0,1)), hash3(i + float3(1,0,1)), f.x),
                                 lerp(hash3(i + float3(0,1,1)), hash3(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            float fbm(float3 p)
            {
                float a = 0.5, s = 0.0;
                for (int k = 0; k < 5; k++) { s += a * noise3(p); p = p * 2.03 + 11.7; a *= 0.5; }
                return s;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                float up = pow(saturate(y), 1.0 / _HorizonSharp);
                float down = pow(saturate(-y), 0.6);
                float3 col = lerp(_Horizon.rgb, _Top.rgb, up);
                col = lerp(col, _Bottom.rgb, down);

                // nebulosa: manchas coloridas suaves no alto
                if (_Nebula.a > 0.001)
                {
                    float n = fbm(d * 2.2 + float3(3.1, 0.0, 1.7));
                    float m = smoothstep(0.45, 0.85, n) * saturate(y * 1.5 + 0.3);
                    col += _Nebula.rgb * m * _Nebula.a;
                }

                // estrelas: pontos fixos numa grade 3D, piscando pouco
                if (_Stars > 0.001)
                {
                    float3 g = d * 180.0;
                    float3 cell = floor(g);
                    float h = hash3(cell);
                    float3 c = cell + 0.5 + (float3(hash3(cell + 7.1), hash3(cell + 3.3), hash3(cell + 5.7)) - 0.5) * 0.7;
                    float dist = length(g - c);
                    float star = smoothstep(0.35, 0.0, dist) * step(0.965, h);
                    float tw = 0.7 + 0.3 * sin(_Time.y * (1.0 + h * 3.0) + h * 40.0);
                    col += star * tw * _Stars * saturate(y * 4.0 + 0.4) * float3(1.0, 0.95, 0.9);
                }

                // nuvens: camada achatada acima do horizonte
                if (_Clouds.a > 0.001)
                {
                    float3 p = float3(d.x / (abs(y) + 0.15), 0.0, d.z / (abs(y) + 0.15)) * _CloudScale * 0.5;
                    p.x += _Time.y * 0.01;
                    float n = fbm(p + 4.0);
                    float cl = smoothstep(0.5, 0.78, n) * smoothstep(-0.05, 0.25, abs(y));
                    float3 lit = _Clouds.rgb * (0.85 + 0.3 * fbm(p * 2.0 + 9.0));
                    col = lerp(col, lit, cl * _Clouds.a);
                }

                // astro com halo
                float3 sd = normalize(_SunDir.xyz);
                float sdot = dot(d, sd);
                float disk = smoothstep(cos(_SunSize), cos(_SunSize * 0.85), sdot);
                float halo = pow(saturate(sdot), 64.0) * 0.6 + pow(saturate(sdot), 8.0) * 0.25;
                col += _SunColor.rgb * (disk * 3.0 + halo * _SunGlow);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
