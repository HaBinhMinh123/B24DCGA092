Shader "MineDemo/VFX/MenuCampLiving"
{
    Properties
    {
        [PerRendererData] _MainTex("Original camp",2D)="white"{}
        _HeadCleanPlate("Head clean plate",2D)="white"{}
        _Phase("Loop phase",Range(0,1))=0
        _Reduced("Reduced motion",Float)=0
        _Color("Tint",Color)=(1,1,1,1)
        _StencilComp("Stencil comparison",Float)=8
        _Stencil("Stencil id",Float)=0
        _StencilOp("Stencil operation",Float)=0
        _StencilWriteMask("Stencil write mask",Float)=255
        _StencilReadMask("Stencil read mask",Float)=255
        _ColorMask("Color mask",Float)=15
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True"}
        Stencil {Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
            TEXTURE2D(_HeadCleanPlate);SAMPLER(sampler_HeadCleanPlate);
            CBUFFER_START(UnityPerMaterial)
                float _Phase,_Reduced;
                half4 _Color;
            CBUFFER_END
            float4 _ClipRect;
            struct Attributes {float3 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;float2 local:TEXCOORD1;};
            Varyings Vert(Attributes i){Varyings o;o.positionCS=TransformObjectToHClip(i.positionOS);o.uv=i.uv;o.color=i.color*_Color;o.local=i.positionOS.xy;return o;}
            float RectMask(float2 p,float2 low,float2 high,float feather)
            {float2 edge=min(p-low,high-p);return smoothstep(0,feather,min(edge.x,edge.y));}
            float Blob(float2 p,float2 at,float2 size)
            {float2 q=(p-at)/size;float f=saturate(1-dot(q,q));return f*f;}
            float Hash(float seed){return frac(sin(seed*91.347)*43758.5453);}
            half4 Frag(Varyings i):SV_Target
            {
                const float2 grid=float2(640,360);
                float2 p=floor(i.uv*grid)+.5;
                float active=1-saturate(_Reduced),a=_Phase*6.283185307;
                float2 warped=p;
                // Rooted flame deformation. Logs and ground remain fixed.
                float fire=RectMask(p,float2(330,68),float2(375,123),7);
                float height=saturate((p.y-68)/51);
                warped.x-=active*fire*height*(sin(a*11+p.y*.24)*1.4+sin(a*17-p.y*.17)*.7);
                float stretch=1+active*.065*(sin(a*9)+sin(a*13)*.35);
                warped.y=lerp(warped.y,68+(p.y-68)/stretch,fire);
                // Slow, tiny upper-body breathing, fixed boots and neck attachment.
                float body=Blob(p,float2(501,116),float2(34,34));
                warped.y-=active*body*(.5+.5*sin(a*2))*.7;
                float dogBody=Blob(p,float2(437,72),float2(21,15));
                warped.y-=active*dogBody*(.5+.5*sin(a*2+1.1))*.6;
                float leaves=RectMask(p,float2(354,297),float2(643,364),12);
                warped.x-=active*leaves*sin(a+p.y*.035)*.8;
                float2 uv=(floor(warped)+.5)/grid;
                half4 sample=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                float humanHole=RectMask(p,float2(476,131),float2(535,186),2);
                float dogHole=RectMask(p,float2(378,53),float2(422,92),2);
                float clean=max(humanHole,dogHole);
                sample=lerp(sample,SAMPLE_TEXTURE2D(_HeadCleanPlate,sampler_HeadCleanPlate,(floor(p)+.5)/grid),clean);
                float3 c=sample.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=LinearToSRGB(c);
                #endif
                float flicker=.65+active*(sin(a*9)*.18+sin(a*17+1)*.10);
                float light=Blob(p,float2(351,69),float2(85,42));
                c+=float3(.105,.043,.009)*light*flicker;
                c+=float3(.027,.010,.001)*Blob(p,float2(480,91),float2(58,62))*flicker;
                c+=float3(.018,.008,.001)*Blob(p,float2(590,175),float2(15,85))*flicker;
                // A low mist ribbon remains behind the high foreground heads.
                float mistY=198+sin(p.x*.025+a)*3*active;
                float mist=exp(-pow((p.y-mistY)/8,2))*RectMask(p,float2(338,185),float2(578,228),18);
                c=lerp(c,float3(.32,.43,.43),mist*.045);
                // Gentle smoke, no hard circular puffs or thick fog over the menu.
                [unroll]for(int s=0;s<4;s++)
                {
                    float age=frac(_Phase*2+s*.25);
                    float2 at=float2(350+sin(age*5+s)*5,124+age*45);
                    float smoke=Blob(p,at,float2(3+age*7,7+age*4))*(1-age)*.045*active;
                    c=lerp(c,float3(.32,.37,.35),smoke);
                }
                // Ember spawn/death both fade to zero, so the eight-second loop is seamless.
                [unroll]for(int e=0;e<8;e++)
                {
                    float seed=Hash(e+3),age=frac(_Phase*4+seed);
                    float2 at=float2(351+(seed-.5)*17+sin(age*5+e)*4,102+age*(48+seed*24));
                    float alpha=smoothstep(0,.13,age)*(1-smoothstep(.65,1,age))*active;
                    float2 d=abs(p-floor(at)-.5);
                    float core=step(max(d.x,d.y),e<3?1.1:.6);
                    float halo=Blob(p,at,float2(3,4))*.16;
                    c=lerp(c,float3(1,.56,.14),saturate((core+halo)*alpha*.8));
                }
                [unroll]for(int f=0;f<7;f++)
                {
                    float seed=Hash(f+31),other=Hash(f+92);
                    float2 at=float2(371+seed*230,118+other*135);
                    at+=float2(sin(a+(f+1)*1.9)*6,cos(a*2+f)*3)*active;
                    float blink=pow(.5+.5*sin(a*(1+f%2)+f*2.7),3)*active;
                    float2 d=abs(p-floor(at)-.5);float core=step(max(d.x,d.y),.6);
                    float avoidHead=1-RectMask(p,float2(474,126),float2(540,193),3);
                    float glow=(core*.75+Blob(p,at,float2(4,4))*.13)*blink*avoidHead;
                    c=lerp(c,float3(.86,.88,.51),glow);
                }
                float moon=Blob(p,float2(500,280),float2(18,18));
                c+=float3(.012,.017,.019)*moon*(.8+active*sin(a)*.15);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=SRGBToLinear(saturate(c));
                #endif
                half4 result=half4(c,sample.a)*i.color;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 inside=step(_ClipRect.xy,i.local)*step(i.local,_ClipRect.zw);result.a*=inside.x*inside.y;
                #endif
                return result;
            }
            ENDHLSL
        }
    }
}
