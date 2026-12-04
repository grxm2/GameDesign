// Full-screen "inside the portal" view for a UI RawImage. An iris (_Open, in screen heights) grows
// from the portal's place on screen with a bright rim; inside, a light tunnel flows towards the
// centre. _Warp stretches it into speed streaks and _Flash washes it to the cloud colour.
Shader "SkyIsle/Portal Tunnel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _ColorRim ("Rim", Color) = (0.85, 1, 0.92, 1)
        _ColorMid ("Mid", Color) = (0.45, 0.9, 0.7, 1)
        _ColorDeep ("Deep", Color) = (0.04, 0.18, 0.16, 1)
        _ColorCore ("Core", Color) = (1, 1, 0.95, 1)
        _FlashColor ("Flash", Color) = (0.95, 0.975, 0.985, 1)
        _Center ("Centre uv", Vector) = (0.5, 0.5, 0, 0)
        _Aspect ("Aspect", Float) = 1.7778
        _Open ("Open", Float) = 0
        _Phase ("Phase", Float) = 0
        _Warp ("Warp", Float) = 0
        _Flash ("Flash", Float) = 0
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _ColorRim, _ColorMid, _ColorDeep, _ColorCore, _FlashColor, _Center;
            float _Aspect, _Open, _Phase, _Warp, _Flash, _Fade, _PortalTime;

            struct V2F
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            V2F Vert(appdata_full v)
            {
                V2F o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + 1);
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float4 Frag(V2F i) : SV_Target
            {
                float2 p = (i.uv - _Center.xy) * float2(_Aspect, 1.0);
                float r = length(p);
                float a = atan2(p.y, p.x);
                float warp = _Warp;

                float tz = 0.32 / (r + 0.03) - _Phase;
                float sw = a + tz * 0.3 * (1.0 - warp * 0.8);
                float st = sin(sw * 9.0 + tz * 2.0) * 0.5 + 0.5;
                float st2 = sin(sw * 5.0 - tz * 3.1 + 1.7) * 0.5 + 0.5;
                float tunnel = pow(st * st2, 1.4) * (0.55 + 0.9 * Noise(float2(tz * 1.4, 7.3)));
                float rings = pow(sin(tz * 2.6) * 0.5 + 0.5, 7.0);
                float far = smoothstep(0.0, 0.7, r);
                float core = exp(-r * r * lerp(9.0, 3.0, warp));

                // Speed streaks: thin radial lines that lengthen with the warp.
                float k = a * 38.0 + sin(a * 11.0) * 2.0;
                float lane = floor(k / 6.2831853 * 6.0);
                float streak = pow(saturate(sin(k) * 0.5 + 0.5), lerp(40.0, 5.0, warp));
                streak *= smoothstep(0.08, 0.5, r) * (0.4 + 0.6 * Noise(float2(lane, tz * lerp(1.5, 0.25, warp))));

                // Spiral arms nearer the eye.
                float arms = sin(a * 3.0 - log(r + 0.03) * 4.5 + _Phase * 1.6) * 0.5 + 0.5;
                arms = smoothstep(0.5, 1.0, arms) * smoothstep(0.05, 0.4, r) * (1.0 - warp * 0.7);

                float3 col = _ColorDeep.rgb * (0.7 + 0.6 * far);
                col = lerp(col, _ColorMid.rgb, saturate(tunnel * 0.85 + rings * 0.4) * far * (1.0 - warp * 0.4));
                col += _ColorMid.rgb * arms * 0.5;
                col += _ColorRim.rgb * streak * (0.35 + warp * 1.8);
                col += _ColorCore.rgb * core * (1.2 + warp * 2.2);

                // Motes drifting past.
                float2 cellP = p * 14.0 + float2(_PortalTime * 0.2, 0.0);
                float2 cell = floor(cellP);
                float h = Hash(cell);
                float tw = step(0.9, h) * pow(saturate(sin(_PortalTime * 2.4 + h * 40.0)), 5.0) * smoothstep(0.18, 0.0, length(frac(cellP) - 0.5));
                col += _ColorRim.rgb * tw * (1.0 - warp);

                // The iris: we pass through the portal's own rim.
                float inside = smoothstep(_Open, _Open - 0.035, r);
                float rim = exp(-abs(r - _Open) / 0.03) * step(0.0001, _Open) * (1.0 - smoothstep(1.2, 1.5, _Open));
                col += _ColorRim.rgb * rim * 2.2;
                float alpha = saturate(inside + rim);

                col = lerp(col, _FlashColor.rgb, _Flash);
                alpha = lerp(alpha, 1.0, _Flash) * _Fade;
                return float4(col, alpha);
            }
            ENDCG
        }
    }
}
