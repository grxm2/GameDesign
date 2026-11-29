Shader "Waygate Isles/Soft Cloud"
{
    // Fluffy, softly lit cloud: bright cream tops, lavender undersides, wrap lighting
    // and a light rim so the puffs read soft instead of plastic. Fogs into the sky.
    Properties
    {
        _Top ("Top", Color) = (1, 0.98, 0.94, 1)
        _Bottom ("Underside", Color) = (0.84, 0.82, 0.93, 1)
        _Rim ("Rim", Color) = (1, 1, 1, 1)
        _RimPower ("Rim power", Range(0.5, 6)) = 2.2
        _RimStrength ("Rim strength", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            fixed4 _Top, _Bottom, _Rim;
            half _RimPower, _RimStrength;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                // Cartoon two-tone: white where the light and sky reach, lavender in the folds.
                float wrap = dot(n, normalize(_WorldSpaceLightPos0.xyz)) * 0.5 + 0.5;
                float lit = max(smoothstep(0.40, 0.50, wrap), smoothstep(0.45, 0.62, n.y));
                fixed3 col = lerp(_Bottom.rgb, _Top.rgb, lit);
                // orthographic-friendly view direction: towards the camera
                float3 toCam = normalize(UNITY_MATRIX_V[2].xyz);
                float rim = smoothstep(1 - 0.35 / _RimPower, 1, 1 - saturate(dot(n, toCam))) * _RimStrength;
                col = lerp(col, _Rim.rgb, rim * lit);
                fixed4 c = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
