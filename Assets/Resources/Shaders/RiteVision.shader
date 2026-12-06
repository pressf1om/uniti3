Shader "LastDescent/RiteVision"
{
    Properties
    {
        _MainTex ("Source",2D) = "white" {}
        _Aspect ("Aspect ratio",Float) = 1.777
        _Phase ("Reveal",Float) = 0
        _Strength ("Strength",Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            float _Aspect, _Phase, _Strength;

            float Line(float2 p,float2 a,float2 b)
            {
                float2 v=b-a;
                return length(p-a-v*saturate(dot(p-a,v)/dot(v,v)));
            }

            float Stroke(float distance,float width)
            {
                float core=1-smoothstep(width*.7,width,distance);
                return core+(1-smoothstep(width,width*5,distance))*.23;
            }

            float Grow(float phase,float offset,float duration)
            {
                return smoothstep(offset,offset+duration,phase);
            }

            fixed4 Fragment(v2f_img input) : SV_Target
            {
                float2 p=(input.uv-.5)*float2(_Aspect,1);
                p.y -= .035;
                float radius=length(p);
                float angle=atan2(p.y,p.x);
                float phase=_Phase;

                // The rim comes in in broken arcs. The centre is the last thing to resolve.
                float rim=Stroke(abs(radius-.425),.0019) * Grow(phase,.03,.45);
                rim*=smoothstep(.52,.89,abs(sin(angle*5+.44)));
                float rings=Stroke(abs(radius-.327),.0010)*Grow(phase,.19,.4);
                rings+=Stroke(abs(radius-.372),.0014)*smoothstep(.18,.75,abs(cos(angle*8)))*Grow(phase,.26,.43);
                float notch=sin(angle*24);
                float rays=Stroke(abs(radius-.388),.013)*smoothstep(.987,.999,notch)*Grow(phase,.37,.26)*.44;

                float area=floor((angle+3.141593)/.392699+.5);
                float heading=area*.392699-3.141593;
                float2 q=float2(dot(p,float2(cos(heading),sin(heading)))-.387,
                              dot(p,float2(-sin(heading),cos(heading))));
                float bias=frac(area*.618034)*.33;
                float runeDist=min(Line(q,float2(-.021,.008),float2(.022,-.008)),
                                   Line(q,float2(-.011,-.016),float2(.009,.017)));
                runeDist=min(runeDist,Line(q,float2(.008,.015),float2(.024,.007)));
                float runes=Stroke(runeDist,.00165)*Grow(phase,.18+bias,.24);

                float sealEdge=Line(p,float2(-.274,-.155),float2(0,.284));
                sealEdge=min(sealEdge,Line(p,float2(0,.284),float2(.274,-.155)));
                sealEdge=min(sealEdge,Line(p,float2(.274,-.155),float2(-.274,-.155)));
                float seal=Stroke(sealEdge,.0016)*Grow(phase,.39,.35);
                seal+=Stroke(Line(p,float2(0,-.251),float2(0,.188)),.00115)*Grow(phase,.50,.26);

                float2 eye=p-float2(0,.006);
                float curve=max(length(eye-float2(0,.075))-.115,length(eye+float2(0,.075))-.115);
                float pupil=abs(length(eye)-.023);
                float core=(Stroke(abs(curve),.0018)+Stroke(pupil,.00139))*Grow(phase,.62,.29);
                float pulse=lerp(.88,1.0,sin(_Time.y*1.25)*.5+.5);
                float total=rim*.72+rings*.47+rays+runes*.85+seal*.71+core*.92;
                fixed3 hue=lerp(fixed3(.42,.51,.79),fixed3(.83,.92,1),saturate(phase*.85+core*.3));
                return fixed4(hue,saturate(total*_Strength*pulse));
            }
            ENDCG
        }
    }
}
