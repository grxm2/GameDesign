Shader "SkyIsle/Ruins Sandstorm"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(appdata_full vertex)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex.vertex);
                output.uv = vertex.texcoord.xy * 2.0 - 1.0;
                output.color = vertex.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half grain = saturate(1.0h - dot(input.uv, input.uv));
                return half4(input.color.rgb, input.color.a * grain);
            }
            ENDCG
        }
    }
}
