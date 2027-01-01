// The glass of the mirror: the picture from the mirror's own camera, or plain dark glass while nobody looks.
Shader "Iron/Mirror"
{
    Properties { _MainTex("Picture", 2D) = "black" {} _Lit("On", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float _Lit;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; return o; }
            float4 Frag(O i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float3 dark = lerp(float3(.03, .04, .05), float3(.10, .12, .14), i.uv.y); return float4(lerp(dark, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb * float3(.95, .98, 1), _Lit), 1); }
            ENDHLSL
        }
    }
}
