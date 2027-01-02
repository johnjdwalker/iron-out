// Skin, muscle, bone and organs. Wounds are balls placed in the dummy's rest pose, so they stay put while he moves.
Shader "Iron/Flesh"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Smooth("Smoothness", Range(0,1)) = .5
        _Bump("Bump", Float) = .0006
        _BumpScale("Bump scale", Float) = 260
        [Enum(Skin,0,Muscle,1,Inside,2,Piece,3,Tunnel,4)] _Layer("Layer", Float) = 0
        _Bone("Bone", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IronNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Smooth, _Bump, _BumpScale, _Layer, _Cull, _Bone;
        CBUFFER_END
        #define MAXW 32
        float4 _Wounds[MAXW];   // rest position, radius
        float4 _WoundKind[MAXW]; // x: depth 0..1, y: bruise only
        float4 _WoundEnd[MAXW];  // where a shot came out, and how wide the tunnel is
        float4 _DentAt[4], _DentTo[4]; float _DentCount;   // pushed in: place and radius, depth
        float _WoundCount; static float hole, opened, broken;
        float4 _CutAt[4], _CutDown[4], _CutAxis[4]; float _CutCount, _Near; static float nearest;   // saw cuts: start and half width, direction and depth, along the limb and how far it reaches sideways
        float4 _Grow;   // an arm growing back: which side (0 is off), where it starts, how far this layer is, how far the fur is
        float Along(float3 r) { return .885 - r.y + (r.y < .14 ? .9 * max(0, r.z + .01) : 0); }
        float Grown(float3 r, float n)   // what is left before the edge of the layer, negative where there is nothing yet
        {
            float x = r.x * _Grow.x, mid = r.y > .52 ? lerp(.35, .238, saturate((r.y - .52) / .365)) : .347, t = Along(r); return min(min(x - mid + (r.y > .52 ? .085 : .12), t - _Grow.y), _Grow.z + (n - .5) * .035 - t);
        }
        struct Attributes { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float3 rest : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float3 rest : TEXCOORD2; float4 col : COLOR; float fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.wp = TransformObjectToWorld(v.pos.xyz); o.n = TransformObjectToWorldNormal(v.n);
            for (int j = 0; j < (int)_DentCount; j++) { float k = saturate(1 - length(v.rest - _DentAt[j].xyz) / max(_DentAt[j].w, .001)); k = k * k * (3 - 2 * k); o.wp -= o.n * k * _DentTo[j].x * (_Layer > 1.5 && _Layer < 2.5 ? .5 : 1); }
            o.cs = TransformWorldToHClip(o.wp); o.rest = v.rest; o.col = v.col; o.fog = ComputeFogFactor(o.cs.z); return o;
        }
        // x: how far inside an open wound (negative is outside), y: blood around it, z: bruise
        float3 Wounds(float3 p, float n)
        {
            float3 r = float3(-1, 0, 0); nearest = -1; hole = -1; opened = -1; broken = -1; bool organ = _Layer > 1.5 && _Layer < 2.5 && _Bone < .5;
            [loop] for (int i = 0; i < (int)_WoundCount; i++)
            {
                float3 q = p - _Wounds[i].xyz; float d = length(q), R = _Wounds[i].w, W = _WoundEnd[i].w;
                if (W > 0) { float3 ab = _WoundEnd[i].xyz - _Wounds[i].xyz; float e = length(q - ab * saturate(dot(q, ab) / max(dot(ab, ab), 1e-6))); hole = max(hole, W * (.72 + .36 * Noise3(p * 130)) - e); r.y = max(r.y, .9 * saturate((W * 1.5 - e) / (W * .3))); } float4 k = _WoundKind[i]; if (k.y < .5 && W <= 0 && R > .028) { opened = max(opened, R * 2.3 - d); broken = max(broken, R * 1.25 - d); } if (organ) { if (k.y < .5) r.z = max(r.z, saturate(1.5 - d / max(R, .001))); continue; } float through = k.w > 1.5, dark = k.w; k.w = k.y > .5 || through ? 0 : k.w;   // through: the ribs are broken and an organ shows
                float open = k.y > .5 ? -1 : (_Layer > .5 && _Layer < 2.5 ? R * (k.x * 1.25 - .55) : R) - d + (n - .5) * R * (_Layer > .5 && _Layer < 1.5 ? .7 - .6 * k.w : .7);
                if (_Bone > .5) open = through > .5 ? R * 1.05 - d + (n - .5) * R * .5 : -1;
                r.x = max(r.x, open); if (k.y < .5) nearest = max(nearest, R * 1.4 - d);
                float run = length(float3(q.x, q.y > 0 ? q.y : q.y * .38, q.z)); // blood runs downwards
                r.y = max(r.y, saturate((R * 1.9 - run + (n - .5) * R * 2.2) / (R * .45)) * (k.y > .5 ? k.z : 1) * (_Layer > .5 && _Layer < 1.5 && d < R ? 1 - .8 * k.w : 1));   // an opened cheek shows clean muscle
                r.z = max(r.z, saturate(1 - d / (R * 2.6)) * (k.y > .5 && dark > 0 ? dark : 1));
            }
            [loop] for (int j = 0; j < (int)_CutCount; j++)
            {
                float T = _CutAt[j].w; if (T <= 0) continue; float3 q = p - _CutAt[j].xyz; float dd = dot(q, _CutDown[j].xyz), D = _CutDown[j].w, a = abs(dot(q, _CutAxis[j].xyz)); float3 side = q - _CutDown[j].xyz * dd - _CutAxis[j].xyz * dot(q, _CutAxis[j].xyz); float far = length(side) - _CutAxis[j].w;
                float wide = _Bone > .5 ? T * .45 : _Layer > .5 && _Layer < 1.5 ? T * .75 : T * (.75 + .9 * saturate(1 - dd / max(D, .001)));
                float open = min(min(wide * (.8 + .4 * n) - a, D - dd), -far); r.x = max(r.x, open);
                float off = length(float3(max(a - wide, 0), max(dd - D, 0), max(far, 0))); float drip = dot(q, float3(0, -1, 0)) > 0 ? .5 : 1;
                nearest = max(nearest, .022 - off); r.y = max(r.y, saturate((.017 - off * drip + (n - .5) * .02) / .006)); r.z = max(r.z, .6 * saturate(1 - off / .045));
            }
            return r;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            float4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float fine = Noise3(i.rest * _BumpScale), n = Noise3(i.rest * 85) * .65 + fine * .35;
                float3 w = Wounds(i.rest, n); if (_Near > .5) clip(nearest); if (_Layer < 1.5 || _Layer > 2.5 && _Layer < 3.5 || _Bone > .5) clip(-w.x); if (_Layer < 3.5) clip(-hole); else clip(i.col.a > .85 ? 1 : i.col.a > .55 ? -broken : i.col.a > .2 ? -opened : 1);   // the tunnel: no pipe hanging in the open, only the hole in the organ and the wall behind it
                float wet = 0; if (_Grow.x != 0) { float left = Grown(i.rest, n); clip(left); wet = saturate(1 - (_Grow.z - Along(i.rest)) / .03); float t = Along(i.rest), bare = saturate((t - _Grow.w + (fine - .5) * .05) / .012) * saturate((.765 - t) / .012); if (_Layer < .5) i.col = lerp(i.col, float4(.60, .40, .33, .42), bare); }
                float3 c = i.col.rgb * _BaseColor.rgb; float s = _Smooth;
                bool hide = _Layer < .5 || _Layer > 2.5 && _Layer < 3.5; if (_Layer > 3.5) { w = 0; c *= .55 * (.5 + n); } float fur = hide ? saturate(i.col.a * 2 - 1) : 0;
                if (hide)
                {
                    float st = Noise3(i.rest * float3(420, 62, 420) + fine * .6); c *= lerp(1, .35 + 1.3 * st, fur); n = lerp(n, st, fur * .8);
                    s = lerp(_Smooth, .16, saturate(i.col.a * 2)); c = lerp(c, lerp(c * float3(.55, .30, .42), float3(.20, .018, .11) * (.6 + .8 * n), .72), saturate(w.z * 1.7) * .92);   // bruises, seen through the fur too
                }
                if (_Layer > .5 && _Layer < 1.5) { float a = Noise3(i.rest * float3(130, 24, 520) + fine * .35), b2 = Noise3(i.rest * float3(260, 40, 900)); c *= .45 + 1.05 * smoothstep(.25, .75, a * .65 + b2 * .35); c = lerp(c, float3(.60, .36, .28), smoothstep(.70, .82, b2) * .5); n = lerp(n, a, .8); }   // strands of muscle
                if (_Layer > 1.5 && _Layer < 2.5 && _Bone < .5)   // an organ: deep color, blotches, small vessels, and blood lying in the folds
                {
                    float m1 = Noise3(i.rest * 62 + 3), v1 = abs(Noise3(i.rest * 88 + m1 * 1.6) - .5), v2 = abs(Noise3(i.rest * 205 + m1 * 2.2 + 9) - .5); float g0 = dot(c, float3(.35, .5, .15)); c = max(0, lerp(g0.xxx, c, 1.28)) * float3(.70, .44, .43) * (.55 + .80 * m1) * (.86 + .28 * fine);
                    float big = saturate(1 - v1 / .030) * saturate(m1 * 2.4 - .55), small = saturate(1 - v2 / .045) * .55; c = lerp(c, float3(.19, .008, .020), big * .78); c = lerp(c, c * float3(.72, .26, .30), small * .8);
                    float pool = saturate((Noise3(i.rest * 41 + 17) - .50 + .30 * w.z + .16 * saturate(-i.n.y)) / .10); c = lerp(c, float3(.115, .003, .004) * (.7 + .6 * n), pool * .72); n += big * .55 - pool * .15; s = lerp(s, .95, pool);
                }
                float3 blood = lerp(float3(.125, .0025, .003), float3(.045, .0012, .0015), saturate(n * 1.7 - .45)) * (.75 + .5 * fine); float b = w.y * (hide ? .96 : .68);
                c = lerp(c, blood, b); s = lerp(s, .86, b);
                if (_Layer < .5 && w.x > -.011)   // the cut edge of the skin: a lip, and lumps of yellow fat under it
                {
                    float f0 = saturate(1 + w.x / .0085), lump = Noise3(i.rest * 300); float3 fat = lerp(float3(.50, .28, .11), float3(.42, .07, .04), smoothstep(.35, .62, n)) * (.45 + .75 * lump); c = lerp(c, fat, f0 * smoothstep(.34, .60, lump) * .72); c = lerp(c, float3(.20, .010, .010), f0 * smoothstep(.55, .30, lump) * .8); n = lerp(n, lump, f0); s = lerp(s, .84, f0);
                }
                if (_Layer > .5 && _Layer < 1.5 && w.x > -.02) { float f1 = saturate(1 + w.x / .02); c *= lerp(1, float3(.62, .38, .38), f1); s = lerp(s, .90, f1); }   // raw, wet meat at the hole
                float edge = saturate(1 + w.x / .004) * (_Layer < 1.5 || _Layer > 2.5) * step(w.x, 0); c = lerp(c, float3(.09, .003, .003), edge * .8);
                c = lerp(c, float3(.32, .03, .025), wet * .7); s = lerp(s, .85, wet);
                float3 N = normalize(front ? i.n : -i.n); if (!front && _Layer < 3.5) c = float3(.13, .008, .008) * (.6 + .8 * n); float gloss = _Bone > .5 ? .25 : _Layer > 3.5 ? 0 : hide ? saturate(w.y * 1.1 + saturate(1 + w.x / .012) * step(w.x, 0)) * (1 - fur * .35) : 1;
                N = BumpNormal(N, i.wp, n, _Bump * (1 + fur * 3));
                InputData d = (InputData)0; d.positionWS = i.wp; d.normalWS = N; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.wp); d.shadowCoord = TransformWorldToShadowCoord(i.wp); d.bakedGI = SampleSH(N);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
                SurfaceData u = (SurfaceData)0; u.albedo = c; u.smoothness = s; u.occlusion = front ? 1 : .6; u.alpha = 1;
                float4 o = UniversalFragmentPBR(d, u);
                if (gloss > .02)   // a clear wet film on top: sharp highlights that slide over the surface, a shiny rim, and light glowing through thin flesh
                {
                    float3 V = d.viewDirectionWS, G = normalize(front ? i.n : -i.n), M = normalize(lerp(G, N, .35)); Light l = GetMainLight(d.shadowCoord); float nv = saturate(dot(M, V)), fr = .04 + .96 * pow(1 - nv, 5); float3 H = normalize(l.direction + V);
                    float3 film = l.color * l.shadowAttenuation * (pow(saturate(dot(M, H)), 420) * 1.5 + pow(saturate(dot(M, H)), 60) * .16) + GlossyEnvironmentReflection(reflect(-V, M), .12, 1) * fr * .75;
                    float3 up = normalize(float3(.25, 1, .15) + V * .9); film += pow(saturate(dot(M, up)), 260) * .42;   // the ceiling lamps
                    o.rgb += film / (1 + film) * gloss * (_Layer > .5 && _Layer < 1.5 ? float3(.62, .40, .38) : 1); if (!hide && _Bone < .5) o.rgb += c * float3(.55, .10, .07) * pow(1 - nv, 2) * (.35 + .65 * saturate(dot(-G, l.direction) * .5 + .5));
                }
                o.rgb = MixFog(o.rgb, i.fog); return float4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertS
            #pragma fragment FragS
            #pragma multi_compile_instancing
            float3 _LightDirection;
            float4 VertS(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 w = TransformObjectToWorld(v.pos.xyz); float4 c = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n), _LightDirection)); return ApplyShadowClamping(c); }
            float4 FragS() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragD
            #pragma multi_compile_instancing
            float FragD(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float n = Noise3(i.rest * 85) * .65 + Noise3(i.rest * _BumpScale) * .35; float x = Wounds(i.rest, n).x; if (_Near > .5) clip(nearest); if (_Layer < 1.5 || _Layer > 2.5 || _Bone > .5) clip(-x); clip(-hole); if (_Grow.x != 0) clip(Grown(i.rest, n)); return i.cs.z; }
            ENDHLSL
        }
    }
}
