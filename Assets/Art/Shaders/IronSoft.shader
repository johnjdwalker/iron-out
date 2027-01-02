// Smoke (round and soft) and tire marks (flat).
Shader "Iron/Soft"
{
    Properties { _Round("Round and soft", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "IronNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Round;
            CBUFFER_END
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(v.p.xyz); o.c = v.c; o.uv = v.uv; return o; }
            float4 Frag(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float a = i.c.a; if (_Round > .5) { float2 d = i.uv * 2 - 1; float n = Noise3(float3(i.uv * 4, i.c.a * 2)) * .55 + .6; a *= saturate((1 - length(d)) * 1.7 * n); } else a *= smoothstep(0, .18, i.uv.y) * smoothstep(0, .18, 1 - i.uv.y);
                return float4(i.c.rgb, a);
            }
            ENDHLSL
        }
    }
}
