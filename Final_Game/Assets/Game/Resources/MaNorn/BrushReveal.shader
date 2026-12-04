// UI shader for the MaNorn studio card: a picture is "painted in" by brush strokes.
// _Mask.r holds the moment (0..1) the brush reaches each pixel; everything with mask < _Progress is painted.
// The paint just behind the brush front is wet: a touch brighter and slightly see-through, like fresh ink.
// Lives in Resources so it is included in builds and Shader.Find works.
Shader "SkyIsle/BrushReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Mask ("Stroke timing", 2D) = "black" {}
        _Progress ("Progress", Range(0, 1.1)) = 0
        _Soft ("Edge softness", Range(0.001, 0.1)) = 0.012
        _Wet ("Wet edge", Range(0, 1)) = 0.35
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

            sampler2D _MainTex, _Mask;
            fixed4 _Color;
            float _Progress, _Soft, _Wet;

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
                float m = tex2D(_Mask, i.uv).r;
                float d = _Progress - m;                       // > 0 painted, < 0 not yet
                float paint = smoothstep(-_Soft, _Soft, d);
                float wet = 1.0 - smoothstep(0.0, 0.06, d);    // just behind the front
                col.rgb = lerp(col.rgb, col.rgb * 1.15 + 0.08, wet * _Wet * paint);
                col.a *= paint * (1.0 - wet * _Wet * 0.35);
                return col;
            }
            ENDCG
        }
    }
}
