Shader "LastDescent/Marker"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Point { float4 position : POSITION; fixed4 color : COLOR; };
            struct Pixel { float4 position : SV_POSITION; fixed4 color : COLOR; };
            Pixel vert(Point p)
            {
                Pixel o;
                o.position = UnityObjectToClipPos(p.position);
                o.color = p.color;
                return o;
            }
            fixed4 frag(Pixel p) : SV_Target { return p.color; }
            ENDCG
        }
    }
}
