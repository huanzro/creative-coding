Shader "Hidden/Echoes/WorldLens"
{
    Properties
    {
        _MainTex ("Scene",2D)="black" {}
        _PaperStage ("Paper grove",2D)="black" {}
        _BackgroundBrightness ("Scenery brightness", Float) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _PaperStage;
            float4 _MainTex_TexelSize;
            float4 _Lens;
            // Actor UV and radii in units of output height. Brightness and radial gain stay independent.
            float4 _ProjectionProfile;
            float4 _ProjectionGrade;
            float _BackgroundBrightness;
            float _GradeWayfinding;
            // Reveal progress, enable, and the origin of the last practice light.
            float4 _PaperReveal;

            float4 sceneAt(float2 uv)
            {
                float4 forest=tex2D(_MainTex,uv);
                if (_PaperReveal.y<.5) return forest;
                float4 paper=tex2D(_PaperStage,uv);
                float phase=_PaperReveal.x;
                if(phase<=0) return paper;
                float distance=length((uv-_PaperReveal.zw)*float2(1.67,1));
                float radius=phase*1.60;
                float rough=.022*sin(uv.x*37+uv.y*19)+.017*sin(uv.y*66-uv.x*17);
                float edge=radius-distance+rough;
                float reveal=smoothstep(-.055,.068,edge)*smoothstep(0,.065,phase);
                reveal=lerp(reveal,1,smoothstep(.91,1,phase));
                float4 merged=lerp(paper,forest,reveal);
                float wave=exp(-edge*edge*355)*smoothstep(.012,.12,phase)*(1-smoothstep(.65,.98,phase));
                merged.rgb+=float3(.58,.30,.088)*wave*merged.a;
                return merged;
            }

            float sceneryCoverage(float alpha)
            {
                return lerp(saturate(alpha),saturate(alpha*2),_GradeWayfinding);
            }

            float3 highlights(float2 uv)
            {
                float4 tap=sceneAt(uv);
                // Scene alpha is 0 for the performer, .5 for wayfinding and its lettering, and 1 for other scenery.
                float guide=_GradeWayfinding * step(.25,tap.a)*step(tap.a,.75);
                float3 value=tap.rgb*lerp(1,_BackgroundBrightness,sceneryCoverage(tap.a));
                return max(0,value-.58) * smoothstep(.58,1.18,max(value.r,max(value.g,value.b))) * (1-guide);
            }
            float4 frag(v2f_img i):SV_Target
            {
                float2 uv=i.uv;
                float2 px=_MainTex_TexelSize.xy*float2(4.6,4.6);
                float4 scene=sceneAt(uv);
                float3 baseColor=scene.rgb;
                float3 bloom=highlights(uv+float2(px.x,0))+highlights(uv-float2(px.x,0))+
                    highlights(uv+float2(0,px.y))+highlights(uv-float2(0,px.y));
                bloom+=(highlights(uv+px*2)+highlights(uv-px*2)+highlights(uv+float2(px.x,-px.y)*2)+
                    highlights(uv+float2(-px.x,px.y)*2))*.58;
                baseColor += bloom*(.13+.045*_Lens.y);
                float2 q=(uv-.5)*float2(1.13,.90);
                float vignette=smoothstep(.18,.61,length(q));
                baseColor=baseColor/(.86+.24*baseColor);
                float grain = frac(sin(dot(floor(uv/_MainTex_TexelSize.xy),float2(12.9898,78.233)))*43758.5453)-.5;
                float3 color=(baseColor+grain*.008)*(1-vignette*(.31+_Lens.y*.035)*(1-_ProjectionGrade.y));
                float headroom=1-saturate(max(color.r,max(color.g,color.b)));
                float exposure=min(1,_ProjectionGrade.x)+max(0,_ProjectionGrade.x-1)*headroom*headroom;
                float2 fromActor=(uv-_ProjectionProfile.xy)*float2(_ProjectionGrade.w,1);
                float edge=smoothstep(_ProjectionProfile.z,_ProjectionProfile.z+_ProjectionProfile.w,length(fromActor));
                // Performers write zero coverage and keep their own level over the graded scenery.
                float coverage=sceneryCoverage(scene.a);
                float radial=lerp(1,lerp(_ProjectionGrade.z,1,edge),_ProjectionGrade.y*coverage);
                float backdrop=lerp(1,_BackgroundBrightness,coverage);
                return float4(saturate(color*exposure*radial*backdrop*_Lens.x),1);
            }
            ENDCG
        }
    }
}
