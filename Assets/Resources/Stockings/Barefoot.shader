Shader "LcL/Barefoot"
{
    Properties
    {
        _ToeAtlas ("Yae forefoot diffuse", 2D) = "white" {}
        _SkinScatter ("Skin scattering", Range(0,1)) = 1
        _NailTint ("Nail tint", Color) = (1,1,1,0)
        [HideInInspector] _PackedShadowRampTex ("Body ramp", 2D) = "white" {}
        [HideInInspector] _LightArea ("Body light area", Float) = .5
        [HideInInspector] _ShadowRampWidth ("Body shadow width", Float) = 1
        [HideInInspector] _OutlineColor ("Skin ink", Color) = (0,0,0,1)
        [HideInInspector] _OutlineWidth ("Body outline", Float) = .03
        [HideInInspector] _OutlineCorrectionWidth ("Outline correction", Float) = 1
        [HideInInspector] _Scale ("Model scale", Float) = .01
        [HideInInspector] _OutlineWidthAdjustZs ("Outline distances", Vector) = (.01,2,6,0)
        [HideInInspector] _OutlineWidthAdjustScales ("Outline scales", Vector) = (.105,.245,.6,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ YAE_SKIN
            #pragma multi_compile_fragment _ _RIM_LIGHT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #if defined(YAE_SKIN)
                #include "Assets/Shaders/Libs/ToonCore.hlsl"
                #include "Assets/Shaders/Libs/ToonBodyLighting.hlsl"
                TEXTURE2D(_PackedShadowRampTex);
                SAMPLER(sampler_PackedShadowRampTex);
                half _LightArea, _ShadowRampWidth;
            #else
                float _ES_CharacterColorTone, _ES_CharacterMainLightBrightness;
            #endif
            #include "Assets/Shaders/Libs/WardrobeRain.hlsl"
            TEXTURE2D(_ToeAtlas);
            SAMPLER(sampler_ToeAtlas);
            half4 _NailTint;
            half _SkinScatter;
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 detail : COLOR;
                float3 atlasUV : TEXCOORD2;
                #if defined(YAE_SKIN)
                    float4 rest : TEXCOORD3;
                #endif
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 detail : COLOR, float3 uv : TEXCOORD0, float4 rest : TEXCOORD2)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(position);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normal);
                o.detail = detail;
                #if defined(YAE_SKIN)
                    o.atlasUV = uv;
                    o.rest = rest;
                #else
                    o.atlasUV = float3((uv.xy-float2(.5625,0))*(16.0/3.0),uv.z);
                #endif
                return o;
            }

            #if defined(YAE_SKIN)
            // A thin, translucent nail plate follows the skin underneath. The
            // free edge catches a narrow pearl highlight near the tip.
            half3 NailPlate(half3 skin, half3 uv, out half nail)
            {
                half2 q = abs(uv.xy);
                half radius = length(max(q - .31, 0)) - .69;
                half aa = clamp(fwidth(radius) * .6, .035, .45);
                nail = (1 - smoothstep(-aa, aa, radius)) * smoothstep(.56, .9, uv.z);
                half tip = smoothstep(.55, .96, uv.y);
                half glint = saturate(1 - abs(uv.x + .28) * 2.9) * saturate(1 - q.y);
                half3 plate = lerp(_NailTint.rgb, half3(1, .864, .829), .55 * tip);
                return lerp(skin, plate, nail * _NailTint.a) + nail * (.041 * tip + .067 * glint);
            }

            #include "Assets/Shaders/Libs/YaeSkin.hlsl"

            half3 LegSkin(Varyings i, Light light, half3 N, half3 V, half nl, half nv, half nh)
            {
                half nail;
                half3 skin = lerp(half3(1,.83,.745), half3(.98,.47,.411), i.detail.r);
                half3 albedo = NailPlate(skin, i.atlasUV, nail);
                half3 color = ShadeYaeSkin(albedo, i.detail.g, i.detail.b, nail, _SkinScatter, _WardrobeRain,
                                           light, N, V, nl, nv, nh, i.positionCS);
                half exposure = (.58 + .42 * saturate(nl)) * light.shadowAttenuation * _ES_CharacterMainLightBrightness;
                return RainOnLeg(color, i.rest, N, SafeNormalize(V + light.direction), exposure);
            }
            #endif

            half4 Frag(Varyings i) : SV_Target
            {
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 N = normalize(i.normalWS), V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half nl = dot(N, light.direction);
                half nv = saturate(dot(N,V));
                half nh = saturate(dot(N, SafeNormalize(V + light.direction)));
                #if defined(YAE_SKIN)
                    return half4(LegSkin(i,light,N,V,nl,nv,nh),1);
                #else
                // Match ToonBody's warm penumbra and violet night fill.
                half day = saturate(_ES_CharacterColorTone);
                half key = .66*smoothstep(-.24,.04,nl)+.34*smoothstep(-.65,1.14,nl);
                half sky = saturate(dot(N,half3(.42,.36,-.83))*.5+.5);
                half back = day*(1-smoothstep(-.7,.05,dot(V,light.direction)));
                half3 shade = lerp(half3(.43,.41,.66),half3(.79,.53,.51),day);
                half3 irradiance = lerp(shade,1,key)+(1-day+.54*back)*sky*sky*half3(.48,.42,.34);
                half volume = smoothstep(.04,.98,nv*.55+lerp(2*sky-1,nl,day-back)*.45-.015);
                half3 skin = lerp(half3(.926,.69,.603),half3(.98,.401,.345),i.detail.r);
                half nail = i.detail.b;
                half3 diffuse = SAMPLE_TEXTURE2D(_ToeAtlas,sampler_ToeAtlas,i.atlasUV.xy).rgb;
                // Preserve painted shadows and nail highlights against the warm skin ramp.
                half3 painted = diffuse * lerp(skin / half3(.99,.84,.75),half3(1,.93,.94),nail);
                skin = lerp(skin,painted,i.atlasUV.z*(1-.40*nail));
                skin = lerp(skin,_NailTint.rgb*(.38+.72*diffuse.r),nail*_NailTint.a);
                half3 color = skin*(irradiance+half3(.085,.033,.025)*4*key*(1-key));
                color *= lerp(half3(.66,.57,.65),1,volume);
                half polish = smoothstep(.966,.997,nh)*(.16*nail+.08*_WardrobeRain);
                color += key*(half3(.065,.037,.029)*pow(nh,12)+polish);
                half edge = (1-smoothstep(.015,.18,nv))*lerp(.3,1,i.detail.a);
                color *= lerp(1,half3(.51,.33,.43),edge);
                color *= i.detail.g*_ES_CharacterMainLightBrightness*lerp(.65,1,light.shadowAttenuation);
                return half4(color,1);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ToonOutlineLit" }
            Cull Front
            ZTest Less
            HLSLPROGRAM
            #pragma vertex Outline
            #pragma fragment Ink
            #pragma multi_compile_local _ YAE_SKIN
            #if defined(YAE_SKIN)
            #define TOON_SOLID_OUTLINE
            // Smooth normals are already present. The blue vertex channel
            // stores thickness, not the body atlas's depth-offset control.
            static const float _OutlineType = 1, _MaxOutlineZOffset = 0;
            float4 _OutlineColor;
            float3 _OutlineWidthAdjustZs, _OutlineWidthAdjustScales;
            float _OutlineWidth, _OutlineCorrectionWidth, _Scale;
            #include "Assets/Shaders/Libs/ToonBodyLighting.hlsl"
            #include "Assets/Shaders/Libs/ToonOutlineCore.hlsl"
            Varyings Outline(Attributes input)
            {
                if (input.positionOS.y > .60) input.color.w *= LegOutlineScale(input);
                return ToonOutlineVertex(input);
            }
            half4 Ink(Varyings input) : SV_Target { return ToonOutlineFragment(input); }
            #else
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Outline(float3 position : POSITION, float3 normal : NORMAL, half4 detail : COLOR) : SV_POSITION
            {
                float4 clip = TransformObjectToHClip(position);
                float3 n = TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                clip.xy += n.xy * detail.a * min(clip.w * 1.8, 2.6) / _ScaledScreenParams.xy;
                return clip;
            }
            half4 Ink() : SV_Target { return half4(.31,.106,.123,1); }
            #endif
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
