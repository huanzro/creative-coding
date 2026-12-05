Shader "Hidden/Echoes/MazeExitLight"
{
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One One
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Ray
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Ray vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                float3 origin = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
                float2 eye = _WorldSpaceCameraPos.xz - origin.xz;
                float2 across = float2(-eye.y, eye.x) * rsqrt(max(.001, dot(eye,eye)));
                float3 worldPosition = origin + float3(across.x * vertex.x, vertex.y, across.y * vertex.x);
                Ray ray;
                ray.position = UnityWorldToClipPos(worldPosition);
                ray.uv = uv;
                return ray;
            }

            float4 frag(Ray ray) : SV_Target
            {
                float height = ray.uv.y;
                float offset = abs(ray.uv.x * 2 - 1);
                float core = exp2(-155 * offset * offset) * (.67 + .08 * sin(height * 52 - _Time.y * 1.8));
                float halo = pow(saturate(1 - offset / lerp(.38,.8,height)), 2.4) * .32;
                float ends = smoothstep(0,.013,height) * (1 - smoothstep(.68,1,height));
                float3 light = float3(1,.83,.47) * core + float3(.30,.65,1) * halo;
                return float4(light * ends, 1);
            }
            ENDCG
        }
    }
}
