Shader "Hidden/Echoes/GuideInk"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Color ("Ink", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        fixed4 _Color;

        struct Glyph
        {
            float4 position : SV_POSITION;
            float2 uv : TEXCOORD0;
            fixed4 color : COLOR;
        };

        Glyph vert(float4 vertex : POSITION, float2 uv : TEXCOORD0, fixed4 color : COLOR)
        {
            Glyph glyph;
            glyph.position = UnityObjectToClipPos(vertex);
            glyph.uv = uv;
            glyph.color = color * _Color;
            return glyph;
        }
        ENDCG

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment ink

            fixed4 ink(Glyph glyph) : SV_Target
            {
                return fixed4(glyph.color.rgb, glyph.color.a * tex2D(_MainTex, glyph.uv).a);
            }
            ENDCG
        }

        Pass
        {
            ColorMask A
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment mark

            fixed4 mark(Glyph glyph) : SV_Target
            {
                clip(tex2D(_MainTex, glyph.uv).a * glyph.color.a - .22);
                // The lens grades the letters as scenery without scattering their strokes.
                return fixed4(0, 0, 0, .5);
            }
            ENDCG
        }
    }
}
