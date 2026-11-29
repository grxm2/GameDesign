Shader "Waygate Isles/Sky Dome"
{
    // Pastel gradient sky with painted, layered cumulus banks rising from below and hanging
    // from above. Each bank is a row of overlapping puffs lit from the upper left with a soft
    // two-tone (white tops, lavender undersides), drifting slowly at different speeds.
    Properties
    {
        _Upper ("Upper sky", Color) = (0.95, 0.82, 0.70, 1)
        _Horizon ("Horizon haze", Color) = (0.90, 0.93, 0.85, 1)
        _Lower ("Lower sky", Color) = (0.55, 0.77, 0.75, 1)
        _Cloud ("Cloud light", Color) = (1, 0.98, 0.95, 1)
        _CloudShade ("Cloud shade", Color) = (0.80, 0.80, 0.92, 1)
        _CloudAmount ("Cloud opacity", Range(0, 1)) = 0.9
        _CloudOffset ("Cloud layout", Float) = 0
        _CloudSpeed ("Cloud drift", Float) = 0.01
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            float3 _Upper, _Horizon, _Lower, _Cloud, _CloudShade;
            float _CloudAmount, _CloudOffset, _CloudSpeed;

            v2f vert(float4 vertex : POSITION)
            {
                v2f result;
                result.position = UnityObjectToClipPos(vertex);
                result.screen = ComputeScreenPos(result.position);
                return result;
            }

            float Hash(float n) { return frac(sin(n * 127.1 + 11.7) * 43758.5453); }

            // One octave of puffs along a baseline. p is in bank units, base is the baseline height.
            void Puffs(float2 p, float base, float size, float seed, float soft, float keep,
                       inout float alpha, inout float light)
            {
                float2 q = p / size;
                float cell = floor(q.x);
                for (int k = -1; k <= 1; k++)
                {
                    float c = cell + k;
                    if (Hash(c * 3.3 + seed) > keep) continue;   // leave gaps between puffs
                    float h = Hash(c + seed);
                    float r = lerp(0.62, 1.0, h);   // always overlap neighbours: no loose discs
                    float2 centre = float2(c + 0.5 + (Hash(c * 1.7 + seed) - 0.5) * 0.7, base / size + (h - 0.5) * 0.18);
                    float2 d = q - centre;
                    float dist = length(d);
                    float inside = smoothstep(0, soft / size, r - dist);
                    if (inside > 0)
                    {
                        float2 n = d / max(dist, 1e-4);
                        float lit = dot(n, normalize(float2(-0.45, 0.9))) * 0.5 + 0.5;
                        lit = lerp(lit, 1, smoothstep(0.75, 1, dist / r) * 0.35); // brighter rims
                        alpha = max(alpha, inside);
                        light = max(light, lit * inside);
                    }
                }
            }

            // A bank of cloud: big puffs + smaller puffs on top + a solid body below the baseline.
            float4 Bank(float2 uv, float aspect, float base, float scale, float seed, float speed, float soft, bool hanging)
            {
                float2 p = float2(uv.x * aspect, hanging ? 1 - uv.y : uv.y) * scale;
                p.x += seed * 3.1 + _CloudOffset + _Time.y * speed;
                float b = base * scale;
                float alpha = 0, light = 0;
                Puffs(p, b, 1.0, seed, soft, 1.0, alpha, light);
                Puffs(p + float2(0.37, 0), b + 0.55, 0.6, seed + 17.3, soft, 0.55, alpha, light);
                float body = smoothstep(0, soft, b - p.y);
                alpha = max(alpha, body);
                light = max(light, 0.22 * body);
                if (hanging) light = lerp(light, 0.5, 0.35);
                return float4(light, alpha, 0, 0);
            }

            float3 Layer(float3 sky, float4 bank, float3 lightCol, float3 shadeCol, float opacity)
            {
                float t = smoothstep(0.38, 0.62, bank.x);   // soft two-tone, painterly
                float3 col = lerp(shadeCol, lightCol, t);
                return lerp(sky, col, bank.y * opacity);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                // The orthographic game camera has parallel rays, so work in viewport space.
                float2 uv = input.screen.xy / input.screen.w;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float y = uv.y;
                float3 sky = lerp(_Lower, _Horizon, smoothstep(0, 0.6, y));
                sky = lerp(sky, _Upper, smoothstep(0.55, 1, y));

                float a = _CloudAmount;
                float s = _CloudSpeed;
                // back to front: far banks are small and melt into the sky, near banks are big and bright
                float3 farLight = lerp(_Cloud, sky, 0.5), farShade = lerp(_CloudShade, sky, 0.6);
                sky = Layer(sky, Bank(uv, aspect, 0.33, 4.8, 1.0, s * 0.5, 0.08, false), farLight, farShade, a * 0.45);
                float3 midLight = lerp(_Cloud, sky, 0.15), midShade = lerp(_CloudShade, sky, 0.15);
                sky = Layer(sky, Bank(uv, aspect, 0.06, 3.6, 13.0, s * 0.6, 0.04, true), midLight, midShade, a * 0.8);
                sky = Layer(sky, Bank(uv, aspect, 0.2, 2.7, 9.0, s * 0.8, 0.03, false), midLight, midShade, a * 0.9);
                sky = Layer(sky, Bank(uv, aspect, 0.06, 2.1, 21.0, s * 1.2, 0.025, false), _Cloud, _CloudShade, a);
                return fixed4(sky, 1);
            }
            ENDCG
        }
    }
}
