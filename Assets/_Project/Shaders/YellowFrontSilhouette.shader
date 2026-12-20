Shader "YellowFront/TeamSilhouette"
{
    // Flat team-coloured ghost drawn on top of everything. Units are only on the silhouette layer while a line from the camera to them is blocked
    // (TeamSilhouette.cs), so the "behind cover" decision is a physics test, not a depth-buffer comparison.
    Properties { _Color ("Colour", Color) = (0.3, 0.6, 1, 0.6) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "Silhouette"
            ZTest Always
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 p : POSITION; };
            struct V { float4 p : SV_POSITION; };
            V vert(A a) { V v; v.p = TransformObjectToHClip(a.p.xyz); return v; }
            half4 frag(V v) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
