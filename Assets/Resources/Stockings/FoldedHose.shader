Shader "LcL/FoldedHose"
{
    Properties
    {
        [HideInInspector] _Focus ("Pointer", Float) = 0
        [HideInInspector] _Transfer ("Transfer to fitted pocket", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            // The toe-to-cuff sweep already lays successive laps over each
            // other. Depth-test the stage, but let light through every lap.
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_FiberTile);
            SAMPLER(sampler_FiberTile);
            #include "Assets/Shaders/Libs/StockingThreads.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HoseDye, _HoseTrim, _Hose;
                float _HoseDesign, _HoseTop;
                half _Focus, _Transfer;
            CBUFFER_END
            TEXTURE2D(_HosePattern);
            SAMPLER(sampler_HosePattern);
            #include "Assets/Shaders/Libs/HosieryMotif.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
                float2 chart : TEXCOORD2;
                half4 fold : TEXCOORD3;
                float3 rowWS : TEXCOORD4;
            };

            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float4 color : COLOR,
                          float2 uv : TEXCOORD0, float4 course : TEXCOORD1)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.position=TransformWorldToHClip(world);
                o.normalWS=TransformObjectToWorldNormal(n);
                o.viewWS=GetWorldSpaceViewDir(world);
                // The collapsed tube shows half its circumference, from one
                // side seam to the other. The last course is the fitted welt.
                o.chart=float2(.25+.5*uv.x,uv.y*_HoseTop);
                o.rowWS=TransformObjectToWorldDir(course.xyz);
                float packing=color.b*_HoseTop*rsqrt(max(course.w,1e-18));
                o.fold=half4(color.rg,smoothstep(4,15,packing),color.a);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 chart=input.chart;
                float2 dx=ddx(chart), dy=ddy(chart);
                float2 footprint=abs(dx)+abs(dy);
                float3 px=-ddx(input.viewWS), py=-ddy(input.viewWS);
                half3 view=SafeNormalize(input.viewWS);
                half3 n=SafeNormalize(input.normalWS);
                n=dot(n,view)<0 ? -n : n;
                half facing=saturate(dot(n,view));
                half band=input.fold.y, edge=input.fold.w;
                half toe=1-smoothstep(.022,.044,chart.y);
                float aa=max(.00035,footprint.y);
                half binding=1-smoothstep(.006-aa,.006+aa,_HoseTop-chart.y);

                HoseWeave yarn=HoseThreads(HoseFiberTile(chart,dx,dy),chart,dx,dy,0);
                bool net=_Hose.x==5;
                half4 sampleA=0;
                half motif=0;
                if (_Hose.x==0)
                    motif=HoseStarMotif(chart,footprint);
                if (_Hose.x>=3)
                {
                    float2 scale=net ? HoseNetRepeat : HosePatternRepeat;
                    sampleA=SAMPLE_TEXTURE2D_GRAD(_HosePattern,sampler_HosePattern,
                        chart*scale,dx*scale,dy*scale);
                    if (_Hose.x==6) motif=HoseThighMotif(sampleA.r,chart,footprint);
                    else if (!net) motif=sampleA.r;
                }
                motif*=1-toe;
                half3 dye=_HoseDye.rgb;
                if (_Hose.x==2) dye=lerp(dye,_HoseTrim.rgb,smoothstep(.12,.76,chart.y));
                if (_Hose.x==6 && _HoseDesign==3)
                    dye=lerp(dye,_HoseTrim.rgb,.78*smoothstep(.14,.64,chart.y));
                dye=lerp(dye,_HoseTrim.rgb,motif);

                // The collapsed tube has two walls. Pulling the sheet taut
                // thins both without sliding the motifs across the cloth.
                half layers=lerp(1.48,2.18,input.fold.z);
                half depth=HoseThreadDepth(_Hose.y);
                if (_Hose.x==0) depth*=1.46;
                if (_Hose.x==4) depth*=.86;
                depth*=1+.25*yarn.stitch+.10*yarn.grain+.12*toe+.17*edge+.32*band;
                depth=lerp(depth,_Hose.x==0 ? 1.45 : 2.65,motif);
                depth+=.68*binding;
                half path=rsqrt(.21+.79*facing*facing);
                half alpha=1-exp2(-depth*path*layers);
                half2 slope=yarn.slope;
                half netWeight=0;
                if (net)
                {
                    // One simulated sheet represents front and back. Expose
                    // the second set of threads only in gaps of the first.
                    float2 slip=float2(.21,.12)*(1-edge);
                    half4 sampleB=SAMPLE_TEXTURE2D_GRAD(_HosePattern,sampler_HosePattern,
                        chart*HoseNetRepeat+slip,dx*HoseNetRepeat,dy*HoseNetRepeat);
                    half behind=(1-sampleA.r)*sampleB.r;
                    half coverage=sampleA.r+behind;
                    half backing=behind/max(.001,coverage);
                    netWeight=(1-toe)*smoothstep(.019-aa,.019+aa,_HoseTop-chart.y);
                    alpha=lerp(alpha,coverage,netWeight);
                    slope=lerp(slope,lerp(HoseNetSlope(sampleA,1),HoseNetSlope(sampleB,1),backing),netWeight);
                    sampleA.a=lerp(sampleA.a,.72*sampleB.a,backing);
                }
                alpha*=1-_Transfer;

                Light key=GetMainLight();
                float3 threadN=HoseThreadNormal(n,px,py,dx,dy,slope);
                float3 row=input.rowWS;
                row=SafeNormalize(row-threadN*dot(row,threadN));
                float3 h=SafeNormalize(view+key.direction);
                half wrap=smoothstep(-.60,.86,dot(threadN,key.direction));
                half nap=HoseNap(threadN,row,h,_Hose.w);
                half rim=1-facing;
                half gloss=_Hose.z*(1+.42*yarn.stitch+.34*yarn.filament);
                half3 light=lerp(half3(.58,.56,.72),half3(1,.97,1),wrap)*(.84+.16*key.color);
                half3 color=dye*light*(1+.085*yarn.stitch);
                half shine=nap*(.13+.29*wrap)*(1-.5*motif)*(1.35-.84*_Hose.w)+.055*rim*rim+.04*binding;
                color+=half3(.92,.85,1)*gloss*shine;
                if (net)
                {
                    half3 strand=HoseNetYarn(threadN,view,key.direction,h,sampleA.a,_HoseDye.rgb,_Hose.z);
                    color=lerp(color,strand,netWeight);
                }
                color*=input.fold.x*(1-.14*edge);
                return half4(color+_Focus*half3(.12,.062,.043),alpha);
            }
            ENDHLSL
        }
    }
}
