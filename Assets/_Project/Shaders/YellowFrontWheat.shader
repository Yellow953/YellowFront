// Wheat / rye / crop clumps drawn as procedural instances read from a StructuredBuffer (WheatField.cs feeds it per 16 m cell).
//  _Data: two float4 per instance: (x, y, z, yaw) and (scale, tint 0..1, lodge 0..1, unused)
//  vertex colour: R = ambient occlusion (dark at the root), G = height along the stalk 0..1 (sway weight), B = 1 on the ear
//  wind: rolling gust fronts a hundred metres wide carry the whole field together; a faster, smaller ripple rides on them
Shader "YellowFront/WheatInstanced"
{
    Properties
    {
        _ColorRipe("Ripe gold", Color) = (0.56, 0.38, 0.14, 1)
        _ColorGreen("Green-brown", Color) = (0.40, 0.36, 0.13, 1)
        _ColorPale("Pale / lodged", Color) = (0.62, 0.50, 0.27, 1)
        _EarTint("Ear tint", Color) = (0.66, 0.47, 0.18, 1)
        _Wind("Wind: dir x, dir z, speed, strength", Vector) = (0.86, 0.5, 1.0, 0.34)
        _Fade("Fade start, end (m)", Vector) = (70, 105, 0, 0)
        _HeadMode("0 ears, 1 wildflowers", Float) = 0
        _Boost("Width boost (set per cell)", Float) = 1
        _Sheen("Silky back-lit sheen on seed heads", Float) = 0
        _RootColor("Colour at the foot of the stalks", Color) = (0.34, 0.32, 0.11, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        StructuredBuffer<float4> _Data;
        CBUFFER_START(UnityPerMaterial)
            float4 _ColorRipe, _ColorGreen, _ColorPale, _EarTint, _RootColor, _Wind, _Fade; float _HeadMode, _Boost, _Sheen;
        CBUFFER_END

        struct Attr { float3 pos : POSITION; float4 col : COLOR; uint iid : SV_InstanceID; };

        // world position of a vertex of instance iid; gust returns how hard the wind is pressing there (0..1)
        float3 PlaceVertex(Attr v, out float gust, out float3 d1)
        {
            float4 d0 = _Data[v.iid * 2]; d1 = _Data[v.iid * 2 + 1].xyz;
            float c, s; sincos(d0.w, s, c);
            float3 p = v.pos * d1.x; p.xz *= _Boost;
            float3 w = float3(p.x * c - p.z * s, p.y, p.x * s + p.z * c) + d0.xyz;

            // out of range, the clump sinks into the painted ground
            float dist = distance(d0.xyz, _WorldSpaceCameraPos);
            w.y = d0.y + (w.y - d0.y) * (1.0 - smoothstep(_Fade.x, _Fade.y, dist));

            float2 dir = _Wind.xy; float t = _Time.y * _Wind.z;
            float along = dot(d0.xz, dir), across = dot(d0.xz, float2(-dir.y, dir.x));
            float front = 0.5 + 0.5 * sin(along * 0.021 - t * 0.55 + sin(across * 0.012) * 2.3);   // gust fronts, ~150 m apart
            float roll = sin(along * 0.11 - t * 1.7 + sin(across * 0.07) * 1.5);                     // the ripple on the front
            gust = saturate(front * (0.6 + 0.4 * roll) + 0.1);
            float h = v.col.g;
            float bend = h * h * _Wind.w * (0.25 + 0.75 * gust);
            bend += h * h * d1.z * 0.55;                                                                // lodged: leaning over for good
            w.xz += dir * bend;
            w.y -= bend * h * 0.45;
            w.xz += float2(sin(t * 5.0 + d0.x * 1.7), cos(t * 4.3 + d0.z * 1.9)) * 0.012 * h;       // flutter
            return w;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct V2F { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float4 col : TEXCOORD1; float3 tint : TEXCOORD2; float fog : TEXCOORD3; float dist : TEXCOORD4; };

            V2F vert(Attr v)
            {
                V2F o; float gust; float3 d1;
                float3 w = PlaceVertex(v, gust, d1);
                o.wpos = w; o.pos = TransformWorldToHClip(w);
                // tint: ripe gold to green-brown across the field, pale where lodged; ears warmer; stalks bleach a little where the gust bends them
                float3 body = lerp(_ColorRipe.rgb, _ColorGreen.rgb, smoothstep(0.15, 0.7, d1.y));
                body = lerp(body, _ColorPale.rgb, saturate(d1.z * 0.8 + smoothstep(0.8, 1.0, d1.y) * 0.5));
                float3 flower = d1.y < 0.3 ? float3(0.95, 0.95, 0.88) : d1.y < 0.55 ? float3(0.62, 0.015, 0.012) : d1.y < 0.8 ? float3(0.18, 0.30, 0.90) : float3(0.9, 0.7, 0.08);
                if (_HeadMode > 1.5) body = lerp(body, v.col.b < 0.8 ? float3(0.055, 0.03, 0.012) : _EarTint.rgb, saturate(v.col.b * 4.0));   // sunflower: brown seed disc, yellow petals
                else body = lerp(body, lerp(_EarTint.rgb, flower, _HeadMode), v.col.b * 0.85);
                body = lerp(_RootColor.rgb, body, smoothstep(0.0, 0.5, v.col.g));   // green-brown at the foot, ripe higher up
                body *= 0.95 + 0.12 * gust;
                o.tint = body;
                o.col = float4(v.col.r, gust, v.col.g, v.col.b);
                o.fog = ComputeFogFactor(o.pos.z);
                o.dist = distance(w, _WorldSpaceCameraPos);
                return o;
            }

            half4 frag(V2F i) : SV_Target
            {
                // no discard here: on a tile-based GPU a clip() turns off hidden-surface removal for the whole draw. The range limit is a sink into the ground instead.
                float4 sc = TransformWorldToShadowCoord(i.wpos);
                Light l = GetMainLight(sc);
                float3 n = float3(0, 1, 0);
                float ndl = saturate(dot(n, l.direction) * 0.6 + 0.4);
                float ao = lerp(0.4, 1.0, saturate(i.col.x));
                float3 amb = SampleSH(n);
                float3 c = i.tint * (l.color * ndl * l.shadowAttenuation + amb) * ao;
                // silky sheen: seed heads glow when the sun is behind them, and shimmer with the gusts
                float3 vdir = normalize(_WorldSpaceCameraPos - i.wpos);
                float back = pow(saturate(dot(-vdir, l.direction)), 6.0);   // only when the sun is behind the plume
                c += i.tint * l.color * l.shadowAttenuation * back * _Sheen * i.col.w * (0.6 + 0.8 * i.col.y);
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            float4 vert(Attr v) : SV_POSITION
            {
                float gust; float3 d1;
                float3 w = PlaceVertex(v, gust, d1);
                float4 pos = TransformWorldToHClip(ApplyShadowBias(w, float3(0, 1, 0), _LightDirection));
                #if UNITY_REVERSED_Z
                    pos.z = min(pos.z, UNITY_NEAR_CLIP_VALUE * pos.w);
                #else
                    pos.z = max(pos.z, UNITY_NEAR_CLIP_VALUE * pos.w);
                #endif
                return pos;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(Attr v) : SV_POSITION
            {
                float gust; float3 d1;
                return TransformWorldToHClip(PlaceVertex(v, gust, d1));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
