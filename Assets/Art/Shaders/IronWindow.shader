// Car and aircraft windows: you look through them, and they shine at the edges.
Shader "Iron/Window"
{
    Properties { _Tint("Tint", Color) = (.03,.05,.06,.16) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); return o; }
            float4 Frag(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.wp); float f = pow(1 - abs(dot(n, v)), 4); float3 r = reflect(-v, n); float3 sky = lerp(float3(.30, .32, .34), float3(.55, .70, .90), saturate(r.y * 1.5 + .3));
                float s = pow(saturate(dot(r, _MainLightPosition.xyz)), 260) * 4; float a = saturate(_Tint.a + f * .55); return float4(_Tint.rgb * _Tint.a + sky * f * .55 + s * _MainLightColor.rgb, a);
            }
            ENDHLSL
        }
    }
}
