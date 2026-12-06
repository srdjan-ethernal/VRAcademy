Shader "Hidden/VR Academy/PPE Contact Lighting"
{
    Properties { _MainTex ("Color", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex, _CameraDepthNormalsTexture;
            float4 _MainTex_TexelSize, _PpeProjection;

            float3 Position(float2 uv, float eyeDepth)
            {
                return float3((uv * 2 - 1) * _PpeProjection.xy, -1) * eyeDepth;
            }

            float Tap(float2 uv, float3 center, half3 normal)
            {
                half4 depthPacked = tex2D(_CameraDepthNormalsTexture, uv);
                float d = DecodeFloatRG(depthPacked.zw);
                float3 offset = Position(uv, d * _PpeProjection.z) - center;
                float extent = length(offset);
                float horizon = saturate((dot(normal, offset) - 0.015) / max(extent, 0.018));
                return horizon * (1 - smoothstep(0.025, 0.34, extent));
            }

            fixed4 frag(v2f_img input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv);
                float2 uv = input.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
                #endif
                half3 normal;
                float depth;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, normal);
                if (depth <= 0 || depth > 0.96) return color;
                float eye = depth * _PpeProjection.z;
                float3 center = Position(uv, eye);
                float2 pixel = abs(_MainTex_TexelSize.xy);
                float2 footprint = clamp(0.092 / (max(0.6, eye) * _PpeProjection.xy), pixel * 2, pixel * 24);
                half occ = Tap(uv + footprint * float2(1, 0.2), center, normal)
                    + Tap(uv + footprint * float2(-1, -0.2), center, normal)
                    + Tap(uv + footprint * float2(-0.27, 1), center, normal)
                    + Tap(uv + footprint * float2(0.27, -1), center, normal)
                    + Tap(uv + footprint * float2(0.46, 0.42), center, normal)
                    + Tap(uv + footprint * float2(-0.52, 0.41), center, normal)
                    + Tap(uv + footprint * float2(0.47, -0.43), center, normal)
                    + Tap(uv + footprint * float2(-0.45, -0.39), center, normal);
                color.rgb *= 1 - min(0.39, occ * 0.125);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
