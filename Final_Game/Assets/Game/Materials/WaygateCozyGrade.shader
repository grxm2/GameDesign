Shader "Hidden/Waygate Isles/Cozy Grade"
{
    // Post effect for the built-in pipeline: soft bloom + a warm, nostalgic grade
    // (white balance, split toning, milky lifted blacks, gentle vignette and film grain).
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float4 _Threshold;        // x threshold, y knee, z knee*2, w 0.25/knee
    float _BloomIntensity;
    float3 _WhiteBalance;
    float _Saturation, _Contrast;
    float3 _ShadowTint, _HighlightTint;
    float _SplitAmount;
    float3 _FadeColor;
    float _Fade;
    float3 _VignetteColor;
    float _Vignette, _Grain;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    half3 Box4(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-d, d).xxyy;
        half3 s = tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb
                + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb;
        return s * 0.25;
    }

    half4 FragPrefilter(v2f i) : SV_Target
    {
        half3 c = Box4(i.uv, 1);
        half b = max(c.r, max(c.g, c.b));
        half soft = clamp(b - _Threshold.x + _Threshold.y, 0, _Threshold.z);
        soft = soft * soft * _Threshold.w;
        half contribution = max(soft, b - _Threshold.x) / max(b, 1e-4);
        return half4(c * contribution, 1);
    }

    half4 FragDown(v2f i) : SV_Target { return half4(Box4(i.uv, 1), 1); }
    half4 FragUp(v2f i) : SV_Target { return half4(Box4(i.uv, 0.5), 1); }

    float Hash(float2 p)
    {
        return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
    }

    half4 FragComposite(v2f i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity;
        c *= _WhiteBalance;

        #ifndef UNITY_COLORSPACE_GAMMA
        half3 g = LinearToGammaSpace(saturate(c));
        #else
        half3 g = saturate(c);
        #endif

        half lum = dot(g, half3(0.299, 0.587, 0.114));
        g = lerp(lum.xxx, g, _Saturation);
        g = (g - 0.5) * _Contrast + 0.5;
        // split toning: cool lavender shadows, warm peach highlights
        g += (_ShadowTint - 0.5) * _SplitAmount * (1 - lum);
        g += (_HighlightTint - 0.5) * _SplitAmount * lum;
        // milky, faded blacks
        g = lerp(g, _FadeColor + g * (1 - _FadeColor), _Fade);
        // soft vignette tinted towards warm brown
        float2 d = (i.uv - 0.5) * float2(_ScreenParams.x / _ScreenParams.y, 1);
        float v = smoothstep(0.45, 1.05, length(d) * 1.1);
        g = lerp(g, g * _VignetteColor, v * _Vignette);
        // fine film grain
        float n = Hash(i.uv * _ScreenParams.xy + frac(_Time.y * 7.13) * 91.7) - 0.5;
        g += n * _Grain;
        g = saturate(g);

        #ifndef UNITY_COLORSPACE_GAMMA
        return half4(GammaToLinearSpace(g), 1);
        #else
        return half4(g, 1);
        #endif
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragPrefilter
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragDown
            ENDCG }
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragUp
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment FragComposite
            #pragma multi_compile __ UNITY_COLORSPACE_GAMMA
            ENDCG }
    }
}
