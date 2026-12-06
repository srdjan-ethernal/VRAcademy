Shader "VR Academy/PPE Surface"
{
    Properties
    {
        _Color ("Equipment color", Color) = (1, 1, 1, 1)
        _Gloss ("Gloss", Range(0, 1)) = 0
        _Metal ("Metalness", Range(0, 1)) = 0
        _Emission ("Emission", Range(0, 1)) = 0
        _Albedo ("Surface", 2D) = "white" {}
        _SurfaceNormal ("Relief", 2D) = "bump" {}
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _TextureScale ("Pattern scale", Float) = 1
        _TextureMix ("Pattern strength", Range(0, 1)) = 0
        _Relief ("Relief strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_local __ PPE_TEXTURED
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            half _Gloss, _Metal, _Emission, _TextureMix, _TextureScale, _Relief;
            sampler2D _Albedo, _SurfaceNormal, _RoughnessMap;
            samplerCUBE _PpeWorkshopReflection;

            struct Output
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                UNITY_FOG_COORDS(2)
                SHADOW_COORDS(3)
            };

            Output vert(appdata_base v)
            {
                Output output;
                output.pos = UnityObjectToClipPos(v.vertex);
                output.normal = UnityObjectToWorldNormal(v.normal);
                output.worldPosition = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(output, output.pos);
                TRANSFER_SHADOW(output)
                return output;
            }

            fixed4 frag(Output input) : SV_Target
            {
                half3 normal = normalize(input.normal);
                float3 world = input.worldPosition;
                half3 albedo = _Color.rgb;
                half roughness = lerp(0.87, 0.18, _Gloss);
                #if defined(PPE_TEXTURED)
                    half3 face = abs(normal);
                    bool horizontal = face.y > max(face.x, face.z);
                    bool side = !horizontal && face.x > face.z;
                    float2 uv = (horizontal ? world.xz : side ? world.zy : world.xy) * _TextureScale;
                    half3 grain = tex2D(_Albedo, uv).rgb;
                    albedo *= lerp(half3(1, 1, 1), grain * 2.18, _TextureMix);
                    roughness = lerp(roughness, tex2D(_RoughnessMap, uv).r, 0.76);
                    half2 relief = (tex2D(_SurfaceNormal, uv).rg * 2 - 1) * _Relief;
                    half3 axis = side ? half3(0, 0, 1) : half3(1, 0, 0);
                    half3 tangent = normalize(axis - normal * dot(axis, normal));
                    half3 bitangent = cross(normal, tangent);
                    half3 up = horizontal ? half3(0, 0, 1) : half3(0, 1, 0);
                    normal = normalize(normal + relief.x * tangent + relief.y * bitangent * sign(dot(bitangent, up)));
                #endif
                half3 light = normalize(_WorldSpaceLightPos0.xyz);
                half3 eye = normalize(_WorldSpaceCameraPos.xyz - world);
                half3 halfVector = normalize(light + eye);
                half nL = saturate(dot(normal, light));
                half nV = max(0.002, saturate(dot(normal, eye)));
                half nH = saturate(dot(normal, halfVector));
                half vH = saturate(dot(eye, halfVector));
                UNITY_LIGHT_ATTENUATION(attenuation, input, input.worldPosition);

                // GGX highlights and filtered HDR reflections separate steel, plastic and rubber.
                half a2 = max(0.002, roughness * roughness * roughness * roughness);
                half d = nH * nH * (a2 - 1) + 1;
                half distribution = a2 / max(0.005, 3.14159 * d * d);
                half k = (roughness + 1) * (roughness + 1) * 0.125;
                half visibility = 0.25 / max(0.035, (nL * (1 - k) + k) * (nV * (1 - k) + k));
                half3 f0 = lerp(half3(0.04, 0.04, 0.04), albedo, _Metal);
                half3 fresnel = f0 + (1 - f0) * pow(1 - vH, 5);
                half3 env = texCUBElod(_PpeWorkshopReflection, float4(reflect(-eye, normal), roughness * 6.5)).rgb;
                env = env / (1 + env);
                half3 reflectance = f0 + (1 - f0) * pow(1 - nV, 5) * 0.42;

                half windowFill = lerp(0.79, 1.16, smoothstep(-5.5, 3.7, world.z));
                float lampX = frac(world.x / 4.12 + 0.5) - 0.5;
                half stripFill = exp2(-6.0 * lampX * lampX - 0.54 * abs(world.z - 0.4));
                half sky = 0.27 + 0.19 * saturate(normal.y);
                half3 bounce = half3(0.88, 0.96, 1.03) * sky * windowFill
                    + half3(1.04, 0.99, 0.88) * stripFill * (0.06 + saturate(normal.y) * 0.19);
                half3 direct = _LightColor0.rgb * nL * attenuation * 0.88;
                half3 lit = albedo * (bounce + direct * 0.75) * (1 - _Metal * 0.75)
                    + direct * min(distribution * visibility, 2.3) * fresnel
                    + env * reflectance * (0.48 + 0.56 * _Metal);
                fixed4 color = fixed4(lit + _Color.rgb * _Emission, _Color.a);
                UNITY_APPLY_FOG(input.fogCoord, color);
                return color;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
