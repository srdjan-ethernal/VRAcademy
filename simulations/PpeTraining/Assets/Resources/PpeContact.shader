Shader "VR Academy/PPE Contact"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-5" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 offset = (input.uv - 0.5) * 2;
                half contact = saturate(1 - dot(offset, offset));
                return fixed4(0.03, 0.06, 0.06, contact * contact * 0.51);
            }
            ENDCG
        }
    }
}
