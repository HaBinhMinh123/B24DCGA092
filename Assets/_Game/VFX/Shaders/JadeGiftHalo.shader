Shader "MineDemo/VFX/JadeGiftHalo"
{
    Properties
    {
        [PerRendererData] _MainTex("UI texture",2D)="white"{}
        _Age("Reveal time",Float)=0
        _Reduced("Reduced motion",Float)=0
        _Color("Tint",Color)=(1,1,1,1)
        _StencilComp("Stencil comparison",Float)=8
        _Stencil("Stencil",Float)=0
        _StencilOp("Stencil operation",Float)=0
        _StencilWriteMask("Write mask",Float)=255
        _StencilReadMask("Read mask",Float)=255
        _ColorMask("Color mask",Float)=15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Age,_Reduced;
                half4 _Color;
            CBUFFER_END
            struct A {float3 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            V Vert(A i){V o;o.pos=TransformObjectToHClip(i.positionOS);o.uv=i.uv;o.color=i.color*_Color;return o;}
            half4 Frag(V i):SV_Target
            {
                float2 p=(floor(i.uv*320)+.5)/160-1;
                float radius=length(p),angle=atan2(p.y,p.x);
                float progress=saturate((_Age-.2)/.95),motion=1-saturate(_Reduced);
                float halo=pow(saturate(1-radius),3)*(.48+.045*sin(_Age*2)*motion);
                float rays=pow(saturate(.5+.5*cos(angle*9-_Age*.18*motion)),12)*smoothstep(.08,.25,radius)*pow(saturate(1-radius),1.7)*.31*motion;
                float ringRadius=lerp(.08,.78,saturate((_Age-.2)/1.1));
                float ring=(1-smoothstep(.004,.012,abs(radius-ringRadius)))*pow(1-saturate((_Age-.2)/1.1),2)*.48*motion;
                float inner=pow(saturate(1-radius/.36),2)*.28;
                float alpha=saturate((halo+rays+inner+ring)*progress);
                half3 color=lerp(half3(.21,.53,.31),half3(.73,.87,.54),saturate(inner*3+ring));
                return half4(color,alpha)*i.color;
            }
            ENDHLSL
        }
    }
}
