Shader "MineDemo/VFX/HillMeadowTone"
{
    Properties
    {
        [PerRendererData] _MainTex("Original sprite atlas", 2D) = "white" {}
        _Tone("Grass RGB multiplier / desaturation", Vector) = (1.07,.94,.90,.10)
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tone;
            half4 _Color;
        CBUFFER_END
        struct Attributes {float3 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
        struct Varyings {float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float2 lightingUV:TEXCOORD1;};
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS=TransformObjectToHClip(v.positionOS);
            o.uv=v.uv; o.color=v.color*_Color;
            o.lightingUV=ComputeScreenPos(o.positionCS/o.positionCS.w).xy;
            return o;
        }
        half4 Meadow(Varyings i)
        {
            half4 original=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
            float3 c=original.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToSRGB(c);
            #endif
            if(c.g>c.r*1.12 && c.g>c.b*1.2)
            {
                float luminance=dot(c,float3(.299,.587,.114));
                c=saturate(lerp(c,luminance.xxx,_Tone.w)*_Tone.rgb);
                c=floor(c*255+.5)/255;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=SRGBToLinear(c);
                #endif
                original.rgb=c;
            }
            return original*i.color;
        }
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="Universal2D"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"
            half4 Frag(Varyings i):SV_Target
            {
                half4 c=Meadow(i); SurfaceData2D surface; InputData2D input;
                InitializeSurfaceData(c.rgb,c.a,half4(1,1,1,1),surface);
                InitializeInputData(i.uv,i.lightingUV,input);
                return CombinedShapeLightShared(surface,input);
            }
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i):SV_Target {return Meadow(i);}
            ENDHLSL
        }
    }
}
