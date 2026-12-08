Shader "Hidden/Echoes/PracticePaper"
{
    Properties { _EchoesPaperMotion ("Time, reveal, distance, placement", Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _EchoesPaperMotion, _EchoesAir;
            struct Vertex { float4 vertex : POSITION; float4 color : COLOR; };
            struct Paper { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 sheet : TEXCOORD1; float3 ink : COLOR; };

            Paper vert(Vertex v)
            {
                Paper o;
                o.sheet=v.vertex.xyz;
                float depth=mul(unity_ObjectToWorld,v.vertex).z-_EchoesPaperMotion.z-_EchoesPaperMotion.w;
                float edge=sin(v.vertex.z*.51+v.vertex.x*.42+_EchoesPaperMotion.x*.83);
                float top=saturate(v.vertex.y*.12);
                float peel=smoothstep(0,1,_EchoesPaperMotion.y*1.6-max(0,depth)*.023);
                v.vertex.x+=top*(.067*edge+sign(v.vertex.x)*peel*2.65);
                v.vertex.z+=v.vertex.y*peel*.30;
                v.vertex.y-=top*peel*peel*.88;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ink=v.color.rgb;
                return o;
            }

            float4 frag(Paper i, fixed side : VFACE) : SV_Target
            {
                float weave=sin(i.sheet.x*74+i.sheet.y*2.1+i.sheet.z*23)*sin(i.sheet.y*64+i.sheet.z*10);
                float fibre=sin(i.sheet.x*15.6+i.sheet.y*19.1+i.sheet.z*7.3);
                float leafLight=saturate(i.sheet.y*.078);
                float3 ink=i.ink*(.82+.20*leafLight+.037*weave+.037*fibre);
                if(side<0) ink*=.90;
                ink+=float3(.127,.111,.062)*(.19+.60*leafLight);
                float mist=1-exp(-length(_WorldSpaceCameraPos-i.world)*.029);
                return float4(lerp(ink,_EchoesAir.rgb,mist*.91),1);
            }
            ENDCG
        }
    }
}
