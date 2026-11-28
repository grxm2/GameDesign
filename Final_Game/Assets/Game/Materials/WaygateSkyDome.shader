Shader "Waygate Isles/Sky Dome"
{
    Properties
    {
        _Upper ("Upper sky", Color) = (0.36, 0.55, 0.67, 1)
        _Horizon ("Horizon haze", Color) = (0.67, 0.77, 0.79, 1)
        _Lower ("Lower sky", Color) = (0.39, 0.53, 0.62, 1)
        _Cloud ("Cloud tint", Color) = (0.88, 0.9, 0.85, 1)
        _CloudAmount ("Cloud contrast", Range(0, 0.5)) = 0.23
        _CloudOffset ("Cloud layout", Float) = 0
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

            float3 _Upper, _Horizon, _Lower, _Cloud;
            float _CloudAmount, _CloudOffset;

            v2f vert(float4 vertex : POSITION)
            {
                v2f result;
                result.position = UnityObjectToClipPos(vertex);
                result.screen = ComputeScreenPos(result.position);
                return result;
            }

            float Cell(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(
                    lerp(Cell(cell), Cell(cell + float2(1, 0)), f.x),
                    lerp(Cell(cell + float2(0, 1)), Cell(cell + float2(1, 1)), f.x), f.y);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                // The orthographic game camera has parallel rays. Use the viewport
                // height so the same dome reads as a gradient from that camera too.
                float2 uv = input.screen.xy / input.screen.w;
                float y = uv.y;
                float3 sky = lerp(_Lower, _Horizon, smoothstep(0, 0.66, y));
                sky = lerp(sky, _Upper, smoothstep(0.58, 1, y));

                float2 p = uv * float2(2.8 * _ScreenParams.x / _ScreenParams.y, 10.2);
                p.x += _CloudOffset;
                p.y += Noise(p * 0.44) * 0.62;
                float cloud = 0.73 * Noise(p) + 0.27 * Noise(p * 2.04 + 3.7);
                float envelope = smoothstep(0.02, 0.24, y) * (1 - 0.6 * smoothstep(0.76, 0.98, y));
                cloud = smoothstep(0.42, 0.79, cloud) * envelope;
                float mist = smoothstep(0.16, 0.37, y) * (1 - smoothstep(0.45, 0.64, y));
                return fixed4(lerp(sky, _Cloud, cloud * _CloudAmount + mist * 0.07), 1);
            }
            ENDCG
        }
    }
}
