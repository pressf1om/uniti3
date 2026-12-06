Shader "LastDescent/AlpineSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            struct Output { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Output Vertex(float4 p : POSITION)
            {
                Output o;
                o.position=UnityObjectToClipPos(p);
                o.direction=p.xyz;
                return o;
            }
            fixed4 Fragment(Output o):SV_Target
            {
                float3 d=normalize(o.direction);
                float altitude=smoothstep(0,.72,d.y);
                float3 sky=lerp(float3(.66,.75,.81),float3(.20,.37,.56),altitude);
                float sun=pow(max(0,dot(d,normalize(float3(-.51,.38,.77)))),110);
                return fixed4(sky+sun*float3(.23,.20,.13),1);
            }
            ENDCG
        }
    }
}
