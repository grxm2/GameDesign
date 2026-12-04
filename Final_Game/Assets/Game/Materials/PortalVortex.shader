// The dimensional surface of an exit portal. A quad in the gate's own plane, shaped by a mask baked
// from the frame mesh (R = signed distance to the frame's inner edge), so the light always meets the
// stones with no gap. Three layers at different fake depths (parallax from the view direction) give
// the hole real depth: a receding light tunnel, a spiral of arms and twinkling motes on the surface.
// Times come from _PortalTime (unscaled) so it keeps moving while the game is paused.
Shader "SkyIsle/Portal Vortex"
{
    Properties
    {
        _Mask ("Mask (R signed distance, G aura)", 2D) = "gray" {}
        _ColorRim ("Rim", Color) = (0.85, 1, 0.92, 1)
        _ColorMid ("Mid", Color) = (0.45, 0.9, 0.7, 1)
        _ColorDeep ("Deep", Color) = (0.04, 0.18, 0.16, 1)
        _ColorCore ("Core", Color) = (1, 1, 0.95, 1)
        _Center ("Centre uv (xy) / hole half size m (zw)", Vector) = (0.5, 0.5, 1, 1.5)
        _Size ("Quad size m", Vector) = (3, 4, 0, 0)
        _Range ("Mask range m", Float) = 1
        _Open ("Open", Float) = 1
        _Surge ("Surge", Float) = 0
        _Pulse ("Pulse", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _Mask;
            float4 _ColorRim, _ColorMid, _ColorDeep, _ColorCore, _Center, _Size;
            float _Range, _Open, _Surge, _Pulse, _PortalTime;

            struct V2F
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 view : TEXCOORD1;
            };

            V2F Vert(appdata_base v)
            {
                V2F o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                if (unity_OrthoParams.w > 0.5)
                    o.view = mul((float3x3)unity_WorldToObject, UNITY_MATRIX_V[2].xyz); // towards the camera
                else
                    o.view = ObjSpaceViewDir(v.vertex);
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
                float4 m = tex2D(_Mask, i.uv);
                float s = (m.r - 0.5) * 2.0 * _Range;          // metres inside the frame edge (+)
                float t = _PortalTime;
                float surge = _Surge;
                float halfH = max(_Center.w, 0.3);

                float2 p = (i.uv - _Center.xy) * _Size.xy;      // metres from the centre
                float3 v = normalize(i.view);
                float2 par = -v.xy / max(abs(v.z), 0.35);       // lateral shift per metre of depth
                par *= min(1.0, 0.55 / max(length(par), 1e-3)); // seen edge-on the core must stay inside the arch
                float graze = 1.0 - abs(v.z);

                // Opening bloom (puzzle-locked gates open from the centre).
                float2 q0 = p / float2(max(_Center.z, 0.3), halfH);
                float open = smoothstep(_Open * 1.7, _Open * 1.7 - 0.35, length(q0));

                // 1. Deep tunnel, 1.6 m behind the surface: streaks and rings flowing inwards.
                float2 qd = (p + par * 1.6) / halfH;
                float rd = length(qd);
                float ad = atan2(qd.y, qd.x);
                float flow = t * (0.75 + surge * 3.2);
                float tz = 0.42 / (rd + 0.07) - flow;
                float sw = ad + tz * 0.32;
                float st = sin(sw * 9.0 + tz * 2.0) * 0.5 + 0.5;
                float st2 = sin(sw * 5.0 - tz * 3.1 + 1.7) * 0.5 + 0.5;
                float tunnel = pow(st * st2, 1.4) * (0.55 + 0.9 * Noise(float2(tz * 1.4, 7.3)));
                float rings = pow(sin(tz * 2.6) * 0.5 + 0.5, 7.0);
                float far = smoothstep(0.02, 0.85, rd);
                float core = exp(-rd * rd * 16.0);
                float halo = exp(-rd * rd * 3.0);

                // 2. Spiral arms, 0.55 m behind.
                float2 qm = (p + par * 0.55) / halfH;
                float rm = length(qm);
                float am = atan2(qm.y, qm.x);
                float arms = sin(am * 3.0 - log(rm + 0.03) * 4.5 + t * (1.8 + surge * 5.0)) * 0.5 + 0.5;
                arms = smoothstep(0.45, 1.0, arms) * smoothstep(0.04, 0.45, rm) * (1.0 - smoothstep(0.9, 1.4, rm));

                // 3. Motes twinkling on the surface itself.
                float2 cellP = p * 9.0 + float2(0.0, t * 0.35);
                float2 cell = floor(cellP);
                float h = Hash(cell);
                float2 fp = frac(cellP) - 0.5 - (float2(Hash(cell + 3.1), Hash(cell + 7.7)) - 0.5) * 0.5;
                float tw = step(0.86, h) * pow(saturate(sin(t * 2.6 + h * 40.0)), 6.0) * smoothstep(0.16, 0.0, length(fp));

                // Dark tunnel walls between the bright rim and the far light give the hole its depth.
                float3 col = _ColorDeep.rgb * (0.6 + 0.7 * far);
                col = lerp(col, _ColorMid.rgb, saturate(tunnel * 0.75 + rings * 0.4) * far);
                col += _ColorMid.rgb * arms * 0.55;
                col += _ColorMid.rgb * halo * 0.45;
                col += lerp(_ColorMid.rgb, _ColorRim.rgb, 0.4) * graze * graze * 0.45; // glancing sheen
                col += _ColorCore.rgb * core * (1.25 + surge * 0.9);

                // Light hugging the frame: a tight bright seam plus a softer inner glow.
                float inner = max(s, 0.0);
                float rimTight = exp(-inner / 0.06);
                float rimWide = exp(-inner / 0.32);
                float shimmer = 0.85 + 0.15 * sin(t * 3.0 + (p.x + p.y) * 6.0);
                col += _ColorRim.rgb * (rimTight * 1.35 + rimWide * 0.5) * shimmer * (1.0 + surge * 0.8);
                col += _ColorRim.rgb * tw * 1.6;
                col *= 1.0 + saturate(_Pulse) * 0.45 + surge * 0.15;

                float shape = smoothstep(-0.15, -0.07, s);        // reaches under the stones: no gap
                float alpha = shape * open * lerp(0.95, 1.0, saturate(rimWide + core));
                col += _ColorRim.rgb * (1.0 - open) * shape * exp(-abs(length(q0) - _Open * 1.7 + 0.15) / 0.06) * 2.0;
                return float4(col * alpha, alpha);
            }
            ENDCG
        }
    }
}
