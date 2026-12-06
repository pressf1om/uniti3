Shader "LastDescent/NightVeil"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            fixed4 Fragment(v2f_img input) : SV_Target
            {
                float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,input.uv));
                float edge = 1 - smoothstep(2.6,5.1,depth);
                fixed4 original=tex2D(_MainTex,input.uv);
                return fixed4(original.rgb*edge,1);
            }
            ENDCG
        }
    }
}
