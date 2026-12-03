// Ink wipe between story panels: the old panel (on a UI RawImage) burns away along a noisy front that sweeps
// right to left, with a glowing gold edge and a darkened "scorched paper" rim just behind it.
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
            float _Progress, _Edge, _Aspect;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * i.color;
                float2 nuv = float2(i.uv.x * _Aspect, i.uv.y) * 0.9;
                float n = tex2D(_Noise, nuv).r * 0.65 + tex2D(_Noise, nuv * 3.1 + 0.37).r * 0.35;
                // front sweeps from the right edge to the left, broken up by the noise
                float v = saturate(n * 0.5 + i.uv.x * 0.5);
                float threshold = lerp(1.0 + _Edge, -_Edge, _Progress);
                float d = v - threshold;              // > 0: old panel still there
                float keep = smoothstep(0.0, 0.006, -d);
                float edge = 1.0 - smoothstep(0.0, _Edge, -d);
                col.rgb *= lerp(0.35, 1.0, smoothstep(_Edge * 0.4, _Edge * 2.2, -d)); // scorched rim
                col.rgb = lerp(col.rgb, _EdgeColor.rgb * 1.8, edge * edge * 0.9);
                col.a *= keep;
                return col;
            }
            ENDCG
        }
    }
}
