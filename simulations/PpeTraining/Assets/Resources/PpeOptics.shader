Shader "VR Academy/PPE Optics"
{
    Properties
    {
        _Color ("Optical tint", Color) = (0.58, 0.8, 0.84, 0.27)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color;
            samplerCUBE _PpeWorkshopReflection;

            struct OpticsFragment
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            OpticsFragment vert(appdata_base input)
            {
                OpticsFragment output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }

            fixed4 frag(OpticsFragment input) : SV_Target
            {
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - input.world);
                half3 normal = normalize(input.normal);
                normal *= dot(normal, eye) < 0 ? -1 : 1;
                half edge = pow(1 - saturate(dot(normal, eye)), 4);
                half3 reflection = texCUBElod(_PpeWorkshopReflection, float4(reflect(-eye, normal), 0.85)).rgb;
                reflection = reflection / (1 + reflection);
                half sheen = saturate(dot(reflection, half3(0.3, 0.59, 0.11)));
                return fixed4(lerp(_Color.rgb, reflection, sheen * 0.82 + edge * 0.15),
                    saturate(_Color.a * 0.55 + edge * 0.65 + sheen * 0.32));
            }
            ENDCG
        }
    }
}
