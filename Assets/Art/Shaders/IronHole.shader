// A dark round bullet hole with a bright scratched rim.
Shader "Iron/Hole"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(v.p.xyz); o.uv = v.uv * 2 - 1; return o; }
            float4 Frag(O i) : SV_Target { float a = atan2(i.uv.y, i.uv.x), r = length(i.uv) * (1 + .12 * sin(a * 5) + .08 * sin(a * 11 + 1)); float rim = smoothstep(.45, .55, r); return float4(lerp(.004, .20, rim).xxx, 1 - smoothstep(.62, .92, r)); }
            ENDHLSL
        }
    }
}
