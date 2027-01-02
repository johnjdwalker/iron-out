// The sky: blue above, pale near the hills, a sun and soft clouds.
Shader "Iron/Sky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Geometry+450" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "IronNoise.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.d = v.p.xyz; o.cs = TransformObjectToHClip(v.p.xyz); return o; }
            float4 Frag(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.d); float h = saturate(d.y); float3 c = lerp(float3(.62, .76, .90), float3(.10, .27, .62), pow(h, .55));
                float s = saturate(dot(d, _MainLightPosition.xyz)); c += float3(1, .85, .6) * (pow(s, 900) * 6 + pow(s, 12) * .18);
                float2 u = d.xz / (h + .16) * 1.5; float n = Noise3(float3(u, 1)) * .55 + Noise3(float3(u * 2.3, 4)) * .30 + Noise3(float3(u * 5.1, 9)) * .15; c = lerp(c, float3(.96, .97, 1), smoothstep(.50, .74, n) * .85 * smoothstep(.02, .22, h));
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
