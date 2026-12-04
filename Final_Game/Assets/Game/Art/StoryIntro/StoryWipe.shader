// Transitions between story panels. The old panel (on a UI RawImage) leaves in one of several styles,
// picked per page turn with _Mode, each with a glowing gold edge:
//   0 Burn      - burns away along a noisy front, right to left, scorched paper rim (the original)
//   1 Iris      - a portal hole opens from the centre with a glowing ring
//   2 Slash     - diagonal stripes swipe away one after another
//   3 Puff      - soft cloud dissolve with a lilac glow
//   4 Blocks    - voxel squares pop away in a wave (matches the blocky kids)
//   5 Diamonds  - a grid of diamonds grows across the screen
//   6 Swirl     - the panel twists into a waygate swirl at the centre
//   7 Doors     - the panel splits down the middle and swings open like waygate doors
//   8 Star      - a cute five-point star opens from the centre, turning as it grows
Shader "SkyIsle/StoryWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Noise ("Noise", 2D) = "gray" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Edge ("Edge width", Range(0.01, 0.3)) = 0.07
        _EdgeColor ("Edge colour", Color) = (1, 0.78, 0.38, 1)
        _Aspect ("Screen aspect", Float) = 1.777
        _Mode ("Transition", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex, _Noise;
            fixed4 _Color, _EdgeColor;
            float _Progress, _Edge, _Aspect, _Mode;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // d > 0 : old panel still there, d < 0 : gone. Edge glow where d is near 0 on the gone side.
            fixed4 finish(fixed4 col, float d, float edgeW, float3 edgeCol, float scorch)
            {
                float keep = smoothstep(-0.004, 0.004, d);
                float edge = 1.0 - smoothstep(0.0, edgeW, abs(d));
                col.rgb *= lerp(1.0 - scorch, 1.0, smoothstep(0.0, edgeW * 2.5, d));
                col.rgb = lerp(col.rgb, edgeCol * 1.7, edge * edge * 0.9 * keep + edge * 0.6 * (1 - keep));
                col.a *= saturate(keep + edge * edge * 0.85);
                return col;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float p = _Progress;
                float2 asp = float2(_Aspect, 1.0);
                float2 c = (uv - 0.5) * asp;                       // centred, square units
                float mode = floor(_Mode + 0.5);
                float2 nuv = float2(uv.x * _Aspect, uv.y) * 0.9;
                float n = tex2D(_Noise, nuv).r * 0.65 + tex2D(_Noise, nuv * 3.1 + 0.37).r * 0.35;

                if (mode == 6)
                {
                    // swirl: twist the old picture around the centre while a hole opens
                    float r = length(c);
                    float ang = p * p * 6.0 * saturate(1.0 - r * 0.9);
                    float s = sin(ang), co = cos(ang);
                    float2 tw = float2(c.x * co - c.y * s, c.x * s + c.y * co);
                    uv = tw / asp + 0.5;
                }
                fixed4 col = tex2D(_MainTex, uv) * i.color;

                if (mode == 1)
                {
                    // iris: hole grows from the centre, a little wobble on the ring
                    float r = length(c);
                    float a = atan2(c.y, c.x);
                    float radius = p * 1.25 + 0.02 * sin(a * 9.0 + p * 12.0);
                    return finish(col, r - radius, 0.035, _EdgeColor.rgb, 0.3);
                }
                if (mode == 2)
                {
                    // diagonal slash stripes, each one a beat after the last
                    float diag = (uv.x * _Aspect + uv.y) / (_Aspect + 1.0);
                    float stripes = 7.0;
                    float k = floor(diag * stripes);
                    float local = frac(diag * stripes);
                    float t = saturate(p * 1.9 - k / stripes * 0.9);
                    return finish(col, local - t, 0.06, _EdgeColor.rgb, 0.2);
                }
                if (mode == 3)
                {
                    // soft cloud puff dissolve, lilac glow
                    float puff = n * 0.8 + 0.2 * (1.0 - length(c) * 0.6);
                    return finish(col, puff - p * 1.12 + 0.06, 0.09, float3(0.85, 0.72, 1.0), 0.0);
                }
                if (mode == 4)
                {
                    // voxel blocks pop away in a wave from left to right
                    float cells = 14.0;
                    float2 g = float2(uv.x * cells * _Aspect / 1.6, uv.y * cells);
                    float2 id = floor(g); float2 f = frac(g);
                    float order = id.x / (cells * _Aspect / 1.6) * 0.65 + hash(id) * 0.35;
                    float t = saturate((p * 1.3 - order * 0.95) * 3.2);          // 0 full block .. 1 gone
                    float2 q = abs(f - 0.5);
                    float box = max(q.x, q.y);                               // 0 centre .. 0.5 edge
                    return finish(col, (0.5 - box) - t * 0.52, 0.05, _EdgeColor.rgb, 0.25);
                }
                if (mode == 5)
                {
                    // diamond grid that grows across the screen (top-right to bottom-left)
                    float cells = 9.0;
                    float2 g = float2(uv.x * _Aspect, uv.y) * cells;
                    float2 f = frac(g) - 0.5;
                    float order = ((1.0 - uv.x) * 0.6 + uv.y * 0.4);
                    float size = saturate(p * 1.8 - order * 0.8) * 1.05;
                    float dia = abs(f.x) + abs(f.y);                         // 0 centre .. 1 corner
                    return finish(col, dia - size, 0.06, _EdgeColor.rgb, 0.2);
                }
                if (mode == 6)
                {
                    float r = length(c);
                    float a = atan2(c.y, c.x);
                    float radius = p * 1.15 + 0.05 * sin(a * 3.0 + r * 18.0 - p * 10.0);
                    return finish(col, r - radius, 0.05, float3(0.78, 0.6, 1.0), 0.35);
                }

                if (mode == 7)
                {
                    // waygate doors: each half slides out to its side with an eased push, gold seam light between
                    float e = p * p * (3.0 - 2.0 * p);
                    float shift = e * 0.55;
                    float x = uv.x;
                    float side = x < 0.5 ? -1.0 : 1.0;
                    float2 suv = float2(x - side * shift, uv.y);
                    fixed4 dc = tex2D(_MainTex, suv) * i.color;
                    // gone where the half has moved past its own centre seam
                    float d = side < 0 ? (0.5 - shift) - x : x - (0.5 + shift);
                    dc.rgb *= 1.0 - 0.25 * e * saturate(1.0 - abs(d) * 8.0);   // shadow on the door edge
                    float seam = saturate(1.0 - abs(x - 0.5) / max(0.001, shift)) * (1.0 - e);
                    fixed4 o = finish(dc, d, 0.02, _EdgeColor.rgb, 0.0);
                    // light spilling through the opening doorway (colour only, never the old picture)
                    if (d < 0) o = fixed4(_EdgeColor.rgb * 1.4, seam * 0.45);
                    return o;
                }
                if (mode == 8)
                {
                    // star iris: a five-point star opens from the centre, turning as it grows
                    float ang = atan2(c.y, c.x) + 1.5708 + p * 1.4;
                    float r = length(c);
                    float spike = pow(abs(cos(2.5 * ang)), 2.5);
                    float star = r / (0.5 + 0.5 * spike);               // 1 on the star outline of size 1
                    float radius = p * 1.35;
                    return finish(col, star - radius, 0.05, _EdgeColor.rgb, 0.25);
                }

                // 0: burn (the original ink wipe)
                float v = saturate(n * 0.5 + uv.x * 0.5);
                float threshold = lerp(1.0 + _Edge, -_Edge, p);
                float d = v - threshold;
                float keep = smoothstep(0.0, 0.006, -d);
                float edge = 1.0 - smoothstep(0.0, _Edge, -d);
                col.rgb *= lerp(0.35, 1.0, smoothstep(_Edge * 0.4, _Edge * 2.2, -d));
                col.rgb = lerp(col.rgb, _EdgeColor.rgb * 1.8, edge * edge * 0.9);
                col.a *= keep;
                return col;
            }
            ENDCG
        }
    }
}
