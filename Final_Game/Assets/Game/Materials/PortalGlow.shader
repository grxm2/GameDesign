// Additive light for the portal: aura around the frame (mode 0, from the baked mask's G channel),
// soft dots for particles and the ground pool (mode 1), an expanding shockwave ring (mode 2) and
// trails (mode 3, glow across the strip, fading along it).
Shader "SkyIsle/Portal Glow"
{
    Properties
    {
        _Mask ("Mask", 2D) = "gray" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Mode ("Mode", Float) = 1
        _Intensity ("Intensity", Float) = 1
        _Ring ("Ring radius", Float) = 0.6
        _Width ("Ring width", Float) = 0.05
        _Range ("Mask range m", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _Mask;
            float4 _Color;
            float _Mode, _Intensity, _Ring, _Width, _Range, _PortalTime;

            struct V2F
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            V2F Vert(appdata_full v)
            {
                V2F o;
                if (_Mode > 3.5)
                {
                    // Camera-facing halo around the object's origin (reads from any angle).
                    float3 origin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                    float2 scale = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21));
                    float4 view = mul(UNITY_MATRIX_V, float4(origin, 1.0)) + float4(v.vertex.xy * scale, 0.0, 0.0);
                    o.pos = mul(UNITY_MATRIX_P, view);
                    o.color = v.color;
                    // Fade out as the camera closes in, so it never fogs the whole screen.
                    float dist = unity_OrthoParams.w > 0.5 ? 100.0 : -view.z;
                    o.color.a *= saturate((dist - max(scale.x, 1.0) * 0.6) / max(scale.x, 1.0));
                }
                else
                {
                    o.pos = UnityObjectToClipPos(v.vertex);
                    o.color = v.color;
                }
                o.uv = v.texcoord.xy;
                return o;
            }

            float4 Frag(V2F i) : SV_Target
            {
                float val;
                if (_Mode < 0.5)
                {
                    float4 m = tex2D(_Mask, i.uv);
                    float s = (m.r - 0.5) * 2.0 * _Range;
                    val = m.g * (1.0 - 0.9 * smoothstep(-0.05, 0.3, s));
                    val *= 0.85 + 0.15 * sin(_PortalTime * 2.1 + i.uv.y * 9.0);
                }
                else if (_Mode < 1.5)
                {
                    float d = length(i.uv - 0.5) * 2.0;
                    val = pow(saturate(1.0 - d), 2.2);
                }
                else if (_Mode < 2.5)
                {
                    float d = length(i.uv - 0.5) * 2.0;
                    val = exp(-abs(d - _Ring) / max(_Width, 0.001)) * (1.0 - smoothstep(0.85, 1.0, d));
                }
                else if (_Mode < 3.5)
                {
                    float across = 1.0 - abs(i.uv.y * 2.0 - 1.0);
                    val = across * across;
                }
                else
                {
                    float d = length(i.uv - 0.5) * 2.0;
                    val = pow(saturate(1.0 - d), 2.6) * (0.9 + 0.1 * sin(_PortalTime * 1.7));
                }
                float3 c = _Color.rgb * i.color.rgb * (val * _Intensity * i.color.a * _Color.a);
                return float4(c, 0.0);
            }
            ENDCG
        }
    }
}
