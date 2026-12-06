Shader "LastDescent/AlpineTerrain"
{
    Properties
    {
        _SnowTex ("Snow albedo", 2D) = "white" {}
        _RockTex ("Rock albedo", 2D) = "gray" {}
        _RockNormal ("Rock normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 180
        CGPROGRAM
        #pragma surface Surface Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _SnowTex, _RockTex, _RockNormal;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        void Surface(Input input, inout SurfaceOutputStandard output)
        {
            float3 n = normalize(WorldNormalVector(input,float3(0,0,1)));
            float3 w = abs(n);
            w *= w*w;
            w /= max(.001,w.x+w.y+w.z);
            float3 p = input.worldPos;
            fixed3 rock = tex2D(_RockTex,p.zy*.055).rgb*w.x + tex2D(_RockTex,p.xz*.055).rgb*w.y
                + tex2D(_RockTex,p.xy*.055).rgb*w.z;
            fixed3 snow = tex2D(_SnowTex,p.xz*.082).rgb;
            float grit = tex2D(_RockTex,p.xz*.023).g;
            float accumulation = smoothstep(.37,.74,n.y+(grit-.51)*.26);
            output.Albedo=lerp(rock*fixed3(.77,.82,.92),snow*fixed3(.84,.91,.99),accumulation);
            fixed3 details=UnpackNormal(tex2D(_RockNormal,p.xz*.055));
            output.Normal=normalize(lerp(float3(0,0,1),details,(1-accumulation)*.34));
            output.Smoothness=.17+accumulation*.10;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
