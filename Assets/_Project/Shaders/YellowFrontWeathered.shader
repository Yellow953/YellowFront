// Shared environment shader: base-colour lit surface plus the "weathering layer" every prop, ruin and tree shares:
//  - ground-contact grime gradient (object-local height, so it follows the terrain the prop stands on)
//  - triplanar value-noise detail to break up flat / baked textures
//  - slight desaturation toward one palette, per-instance hue / value variation
//  - optional vertex wind sway + leaf flutter, and a cheap back-light translucency tint for foliage
Shader "YellowFront/Weathered"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _MaskMap("Mask: R metallic, G cavity, B wear, A smoothness", 2D) = "white" {}
        _MaskSmooth("Mask smoothness multiplier", Range(0,1)) = 0.45
        [Toggle] _VertexAO("Vertex colour: R=AO G=wear A=team (building kit)", Float) = 0
        _BumpScale("Normal Scale", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.12
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clip", Float) = 0

        [Header(Weathering)]
        _GrimeColor("Grime Colour", Color) = (0.13,0.10,0.07,1)
        _GrimeHeight("Grime Height (m)", Float) = 0.9
        _GrimeStrength("Grime Strength", Range(0,1)) = 0.55
        _DetailScale("Detail Noise Scale", Float) = 2.2
        _DetailStrength("Detail Noise Strength", Range(0,1)) = 0.28
        _Desaturate("Desaturate", Range(0,1)) = 0.12
        _VarHue("Instance Hue Var", Range(0,0.2)) = 0.02
        _VarValue("Instance Value Var", Range(0,0.5)) = 0.12

        [Header(Wind and foliage)]
        _WindStrength("Wind Sway", Float) = 0
        _WindSpeed("Wind Speed", Float) = 1.3
        _WindHeight("Sway Full At Height (m)", Float) = 6
        _Flutter("Leaf Flutter", Float) = 0
        [Toggle] _UpNormals("Light as ground (grass)", Float) = 0
        _Translucency("Translucency", Range(0,1)) = 0
        _TranslucencyColor("Translucency Colour", Color) = (0.55,0.62,0.18,1)
        [Toggle] _VertexWind("Vertex colour: R=AO G=flutter B=sway", Float) = 0

        [Header(Snow)]
        _SnowAffect("Takes Snow (0/1)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _BumpScale, _Smoothness, _Cutoff, _MaskSmooth, _VertexAO;
            half4 _GrimeColor; float _GrimeHeight; half _GrimeStrength; float _DetailScale; half _DetailStrength, _Desaturate, _VarHue, _VarValue;
            float _UpNormals, _WindStrength, _WindSpeed, _WindHeight, _Flutter, _VertexWind, _SnowAffect; half _Translucency; half4 _TranslucencyColor;
        CBUFFER_END

        float _YF_SnowAmount;   // global, set per map by MapSnow: 0 = none, 1 = everything upward-facing is white
        float Hash13(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
        float VNoise(float3 p)
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(lerp(Hash13(i), Hash13(i + float3(1,0,0)), f.x), lerp(Hash13(i + float3(0,1,0)), Hash13(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(Hash13(i + float3(0,0,1)), Hash13(i + float3(1,0,1)), f.x), lerp(Hash13(i + float3(0,1,1)), Hash13(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        // terrain detail instancing does not supply unity_WorldToObject, so build normals from the object matrix (uniform scale)
        float3 NormalToWorld(float3 n) { float3 w = mul((float3x3)unity_ObjectToWorld, n); return dot(w, w) < 1e-4 ? float3(0, 1, 0) : normalize(w); }   // detail meshes can arrive without normals: treat as up, lit like the ground
        float3 Wind(float3 posOS, float3 originWS, float3 posWS, float4 vc)
        {
            if (_WindStrength <= 0 && _Flutter <= 0) return float3(0,0,0);
            float h = saturate(posOS.y / max(_WindHeight, 0.01));
            float swayW = _VertexWind > 0.5 ? vc.b : h * h;
            float flutW = _VertexWind > 0.5 ? vc.g : h;
            float phase = originWS.x * 0.37 + originWS.z * 0.23;
            float t = _Time.y * _WindSpeed;
            float gust = sin(t + phase) * 0.6 + sin(t * 2.3 + phase * 1.7) * 0.4 + 0.35;
            float3 sway = float3(gust, 0, gust * 0.45) * _WindStrength * swayW;
            float3 flut = sin(posWS * 3.1 + t * 4.0 + phase) * _Flutter * flutW;
            return sway + flut;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
                float4 tangentWS : TEXCOORD3; float3 originWS : TEXCOORD4; float fogFactor : TEXCOORD5; float localY : TEXCOORD6; float4 vcol : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 originWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                posWS += Wind(v.positionOS.xyz * length(unity_ObjectToWorld._m01_m11_m21), originWS, posWS, v.color);
                o.positionWS = posWS; o.originWS = originWS;
                o.localY = posWS.y - originWS.y; o.vcol = v.color;
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = NormalToWorld(v.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 HueShift(half3 c, half h)
            {
                const half3 k = half3(0.57735, 0.57735, 0.57735);
                half ca = cos(h * 6.2831853), sa = sin(h * 6.2831853);
                return c * ca + cross(k, c) * sa + k * dot(k, c) * (1 - ca);
            }

            half4 frag(Varyings i, half facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(i.positionCS);
                #endif
                half4 albedoA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(albedoA.a - _Cutoff);
                #endif
                half3 albedo = albedoA.rgb;

                // per-instance variation, seeded by where the object stands
                float seed = Hash13(floor(i.originWS * 0.5));
                albedo = HueShift(albedo, (seed - 0.5) * 2 * _VarHue);
                albedo *= 1 + (Hash13(floor(i.originWS * 0.5) + 7.3) - 0.5) * 2 * _VarValue;

                if (_VertexWind > 0.5) albedo *= lerp(0.35, 1.0, i.vcol.r);   // baked ambient occlusion
                if (_VertexAO > 0.5)   // building kit: R = AO, G = edge wear
                {
                    albedo *= lerp(0.42, 1.0, i.vcol.r);
                    albedo = lerp(albedo, saturate(albedo * 1.22 + 0.025), i.vcol.g * 0.4);
                }

                // palette: pull everything slightly toward grey
                half lum = dot(albedo, half3(0.299, 0.587, 0.114));
                albedo = lerp(albedo, lum.xxx, _Desaturate);

                // triplanar noise detail (value noise at two scales)
                float3 n = normalize(i.normalWS);
                float3 p = i.positionWS * _DetailScale;
                float nz = VNoise(p) * 0.65 + VNoise(p * 3.7) * 0.35;
                albedo *= 1 + (nz - 0.5) * 2 * _DetailStrength;

                // ground-contact grime
                float g = saturate(1 - i.localY / max(_GrimeHeight, 0.05));
                g = g * g * (0.6 + 0.8 * VNoise(i.positionWS * 1.6));
                albedo = lerp(albedo, albedo * _GrimeColor.rgb * 2.4 + _GrimeColor.rgb * 0.3, saturate(g * _GrimeStrength));

                // normal
                half3 nTS = half3(0, 0, 1);
                float3 nWS = normalize(i.normalWS);
                #if defined(_NORMALMAP)
                    nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                    float3 bitan = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                    nWS = normalize(mul(nTS, float3x3(i.tangentWS.xyz, bitan, i.normalWS)));
                #endif

                if (_UpNormals > 0.5) nWS = float3(0, 1, 0);

                // snow: anything facing the sky takes it, ragged by noise; amount is a per-map global
                half snow = 0;
                if (_YF_SnowAmount > 0.001 && _SnowAffect > 0.5 && _UpNormals < 0.5)
                {
                    float sn = nWS.y + (VNoise(i.positionWS * 2.3) - 0.5) * 0.55 + (VNoise(i.positionWS * 9.0) - 0.5) * 0.18;
                    snow = smoothstep(1.0 - 0.75 * _YF_SnowAmount, 1.02 - 0.6 * _YF_SnowAmount, sn) * saturate(_YF_SnowAmount * 1.4);
                    albedo = lerp(albedo, half3(0.86, 0.9, 0.97), snow);
                }
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = nWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fogFactor;
                inputData.bakedGI = SampleSH(nWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1,1,1,1);

                SurfaceData s = (SurfaceData)0;
                half metalV = 0, occV = 1, smoothV = _Smoothness;
                #if defined(_MASKMAP)
                    half4 mk = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                    metalV = mk.r; occV = lerp(0.55, 1.0, saturate(mk.g * 1.7)); smoothV = mk.a * _MaskSmooth;
                #endif
                s.albedo = albedo; s.smoothness = lerp(smoothV, 0.35, snow); s.metallic = metalV; s.occlusion = occV; s.alpha = 1; s.normalTS = nTS;
                half4 col = UniversalFragmentPBR(inputData, s);

                // translucency: light leaking through leaves when the sun is behind them
                if (_Translucency > 0)
                {
                    Light main = GetMainLight(inputData.shadowCoord);
                    half back = saturate(dot(-main.direction, inputData.viewDirectionWS) * 0.5 + 0.5);
                    half wrap = saturate(dot(-nWS, main.direction) * 0.5 + 0.5);
                    col.rgb += _TranslucencyColor.rgb * albedo * main.color * main.shadowAttenuation * (back * wrap) * _Translucency;
                }
                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                col.a = 1;
                return col;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection; float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 originWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                posWS += Wind(v.positionOS.xyz * length(unity_ObjectToWorld._m01_m11_m21), originWS, posWS, v.color);
                float3 nWS = NormalToWorld(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - posWS);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, ld));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE * cs.w);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE * cs.w);
                #endif
                o.positionCS = cs; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(i.positionCS);
                #endif
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 originWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                posWS += Wind(v.positionOS.xyz * length(unity_ObjectToWorld._m01_m11_m21), originWS, posWS, v.color);
                o.positionCS = TransformWorldToHClip(posWS); o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(i.positionCS);
                #endif
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/UnityInstancing.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 originWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                posWS += Wind(v.positionOS.xyz * length(unity_ObjectToWorld._m01_m11_m21), originWS, posWS, v.color);
                o.positionCS = TransformWorldToHClip(posWS); o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = NormalToWorld(v.normalOS);
                return o;
            }
            void frag(Varyings i, out half4 outNormalWS : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(i.positionCS);
                #endif
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                float3 n = NormalizeNormalPerPixel(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n); float2 enc = oct * 0.5 + 0.5;
                    outNormalWS = half4(PackFloat2To888(enc), 0);
                #else
                    outNormalWS = half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
