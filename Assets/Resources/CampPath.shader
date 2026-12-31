Shader "Island/CampPath"
{
    Properties {
        _MainTex ("Meadow", 2D) = "white" {}
        _Door ("Entrance XZ", Vector) = (3,1,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        float4 _Door;
        struct Input { float3 worldPos; };

        float segment(float2 p, float2 a, float2 b)
        {
            float2 v=b-a;
            return length(p-a-v*saturate(dot(p-a,v)/max(dot(v,v),.0001)));
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 p=IN.worldPos.xz;
            // Mirror the grass-only left strip of Ground01, avoiding its baked trail.
            float2 uv=p/9+.5;
            float2 second=float2(.03+.30*abs(frac(uv.y*1.73+.11)*2-1),uv.x);
            uv.x+=.034*sin(uv.y*13)+.02*sin(uv.y*22);
            uv.x=.025+.34*abs(frac(uv.x*1.45+.17)*2-1);
            fixed3 grass=tex2D(_MainTex,uv).rgb;
            fixed3 extra=tex2D(_MainTex,second).rgb;
            float detail=extra.g;
            grass=lerp(grass,extra,.38);
            float edge=(grass.g-.7)*.85+(detail-.7)*.45;
            // A4 fixed camp. Pass south of S1, north of T8, then turn to the steps.
            float2 bend=float2(1.98,.08);
            float2 turn=float2(_Door.x,.58);
            float d=segment(p,float2(.3,-4.8),float2(.72,-1.3));
            d=min(d,segment(p,float2(.72,-1.3),float2(1.05,-.35)));
            d=min(d,segment(p,float2(1.05,-.35),bend));
            d=min(d,segment(p,bend,float2(2.65,.24)));
            d=min(d,segment(p,float2(2.65,.24),turn));
            d=min(d,segment(p,turn,_Door.xy+float2(0,.48)));
            float path=1-smoothstep(.23,.45,d+edge);
            fixed3 soil=lerp(fixed3(.59,.38,.21),fixed3(1,.80,.55),saturate(grass.g*.7+detail*.35));
            o.Albedo=lerp(grass,soil,path);
            o.Smoothness=0;
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
