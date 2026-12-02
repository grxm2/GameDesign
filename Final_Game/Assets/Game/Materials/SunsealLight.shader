Shader "SkyIsle/Sunseal Light"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(appdata_full vertex)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.color = vertex.color;
                output.uv = vertex.texcoord.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half core = saturate(1.0h - abs(input.uv.y * 2.0h - 1.0h));
                return half4(input.color.rgb * (0.8h + core * 1.8h), input.color.a * core);
            }
            ENDCG
        }
    }
}
