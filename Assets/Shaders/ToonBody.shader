Shader "LcL/ToonBody"
{
    Properties
    {
        [HideInInspector] _WardrobePart ("Authored atlas (body, dress, hair, painted leg, hair with legs)", Float) = 0
        [HideInInspector] _WardrobeFill ("Shadow fill RGB, daylight warmth A", Vector) = (0,0,0,1)
        [HideInInspector] _SandalFocus ("Sandal pointer", Vector) = (0,0,0,0)
        [HideInInspector] _FittedHose ("Closed stocking", Float) = 0
        [HideInInspector] _JoinedSkinTop ("Top of fitted thigh skin", Float) = 0
        [HideInInspector] _FabricSource ("Fabric source", Float) = 1
        [HideInInspector] _FabricBlend ("Fabric destination", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)]_CullMode ("CullMode", float) = 2
        [Foldout(_BACK_FACE)]_BACK_FACE ("Back Face", float) = 0
        [FoldoutEnd][Toggle]_UseBackFaceUV2 ("Use Back Face UV2", Float) = 0

        [Foldout]_Textures ("Textures", float) = 0
        [SingleLine]_MainTex ("MainTex", 2D) = "white" { }
        [SingleLine]_LightMapTex ("LightMapTex", 2D) = "white" { }
        [SingleLine]_MTMap ("MTMap (R: Metal)", 2D) = "white" { }
        [SingleLine]_MTSpecularRamp ("MTSpecularRamp", 2D) = "gray" { }
        [SingleLine]_PackedShadowRampTex ("PackedShadowRampTex", 2D) = "white" { }
        _MainTexAlphaCutoff ("Main Tex Alpha Cutoff", Range(0, 1)) = 0.5
        [FoldoutEnd]_MainTexAlphaUse ("Main Tex Alpha Use(0,1,2,3)", Float) = 2

        [Foldout]_Common ("Common", float) = 0
        [Toggle]_UseCoolShadowColorOrTex ("Use Cool Shadow Color Or Tex", Float) = 1
        [Toggle]_UseLightMapColorAO ("Use Light Map Color AO", Float) = 1
        [Toggle]_UseShadowTransition ("Use Shadow Transition", Float) = 0
        [Toggle]_UseVertexColorAO ("Use Vertex Color AO", Float) = 1
        [Toggle]_UseVertexRampWidth ("Use Vertex Ramp Width", Float) = 1
        _UseSaturation ("Use Saturation", Float) = 0
        _LightArea ("Light Area", Range(0, 1)) = 0.55
        _LightIntensity ("Light Intensity", Range(0, 1)) = 0.75
        _SpecularColor ("Specular Color", Color) = (1, 1, 1)
        _EmissionColor_MHY ("Emission Color MHY", Color) = (1, 1, 1)
        _EmissionScaler ("Emission Scaler", Range(0, 3)) = 1
        _EmissionStrengthLerp ("Emission Strength Lerp", Range(0, 1)) = 0
        _ShadowRampWidth ("Shadow Ramp Width", Range(0, 1)) = 1
        _FaceBlushColor ("Face Blush Color", Color) = (1, 0.60383, 0.44799)
        [FoldoutEnd]_FaceBlushStrength ("Face Blush Strength", Range(0, 1)) = 0

        [Foldout]_Material1 ("Material1", float) = 0
        _Color ("Color", Color) = (1, 1, 1, 1)
        _SpecMulti ("Spec Multi", Range(0, 1)) = 0.3
        _Shininess ("Shininess", Float) = 10
        [FoldoutEnd]_EmissionScaler1 ("Emission Scaler 1", Range(0, 3)) = 1

        [Foldout]_Material2 ("Material2", float) = 0
        [Toggle]_UseMaterial2 ("Use Material 2", Float) = 1
        _Color2 ("Color2", Color) = (1, 1, 1)
        _SpecMulti2 ("Spec Multi 2", Range(0, 1)) = 0.2
        _Shininess2 ("Shininess 2", Float) = 10
        [FoldoutEnd]_EmissionScaler2 ("Emission Scaler 2", Range(0, 3)) = 1

        [Foldout]_Material3 ("Material3", float) = 0
        [Toggle]_UseMaterial3 ("Use Material 3", Float) = 1
        _Color3 ("Color3", Color) = (1, 1, 1)
        _Shininess3 ("Shininess 3", Float) = 10
        _SpecMulti3 ("Spec Multi 3", Range(0, 1)) = 0.1
        [FoldoutEnd]_EmissionScaler3 ("Emission Scaler 3", Range(0, 3)) = 1

        [Foldout]_Material4 ("Material4", float) = 0
        [Toggle]_UseMaterial4 ("Use Material 4", Float) = 1
        _Color4 ("Color4", Color) = (1, 1, 1)
        _Shininess4 ("Shininess 4", Float) = 10
        _SpecMulti4 ("Spec Multi 4", Range(0, 1)) = 0.1
        [FoldoutEnd]_EmissionScaler4 ("Emission Scaler 4", Range(0, 3)) = 1

        [Foldout]_Material5 ("Material5", float) = 0
        [Toggle]_UseMaterial5 ("Use Material 5", Float) = 1
        _Color5 ("Color5", Color) = (1, 1, 1)
        _Shininess5 ("Shininess 5", Float) = 10
        _SpecMulti5 ("Spec Multi 5", Range(0, 1)) = 0.1
        [FoldoutEnd]_EmissionScaler5 ("Emission Scaler 5", Range(0, 3)) = 1

        [Foldout]_MTParams ("Metal", float) = 0
        _MTSpecularColor ("MT Specular Color", Color) = (1, 0.76079, 0.51114)
        _MTMapLightColor ("MT Map Light Color", Color) = (1, 0.99309, 0.90256)
        _MTMapDarkColor ("MT Map Dark Color", Color) = (0.30499, 0.07036, 0.17755)
        _MTMapBrightness ("MT Map Brightness", Float) = 4
        _MTMapTileScale ("MT Map Tile Scale", Float) = 1
        _MTShadowMultiColor ("MT Shadow Multi Color", Color) = (0.56952, 0.42276, 0.55207)
        _MTSharpLayerColor ("MT Sharp Layer Color", Color) = (1, 1, 1)
        _MTSharpLayerOffset ("MT Sharp Layer Offset", Float) = 1
        _MTShininess ("MT Shininess", Float) = 15
        _MTSpecularScale ("MT Specular Scale", Float) = 60
        _MTSpecularAttenInShadow ("MT Specular Atten In Shadow", Range(0, 1)) = 0.2
        [FoldoutEnd]_MTUseSpecularRamp ("MT Use Specular Ramp", Float) = 0


        //用Fresnel效果表示被击中的效果?
        [Foldout()]_HitEffect ("Hit Effect", float) = 0
        _HitColor ("Hit Color", Color) = (0, 0, 0, 0)
        _ElementRimColor ("Element Rim Color", Color) = (0, 0, 0, 0)
        _HitColorFresnelPower ("Hit Color Fresnel Power", Float) = 1.5
        [FoldoutEnd]_HitColorScaler ("Hit Color Scaler", Float) = 6


        //Outline
        [Foldout]_TOON_OUT_LINE ("Outline", float) = 1
        _OutlineType ("Outline Type", Float) = 2
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 0)
        _OutlineColor2 ("Outline Color2", Color) = (0.31342, 0.08105, 0.08105)
        _OutlineColor3 ("Outline Color3", Color) = (0.27258, 0.08602, 0.08602)
        _OutlineColor4 ("Outline Color4", Color) = (0.4253, 0.13803, 0.13803)
        _OutlineColor5 ("Outline Color5", Color) = (0.03749, 0.05204, 0.11131)
        _OutlineWidth ("Outline Width", Range(0, 1)) = 0.1
        _OutlineCorrectionWidth ("Outline Correction Width", Range(0, 5)) = 1.3
        _OutlineWidthAdjustScales ("Outline Width Adjust Scales", Vector) = (0.105, 0.245, 0.6)
        _OutlineWidthAdjustZs ("Outline Width Adjust Zs", Vector) = (0.01, 2, 6)
        _MaxOutlineZOffset ("Max Outline Z Offset", Range(0, 10)) = 1
        _Scale ("Scale", Float) = 0.01
        [FoldoutEnd]_OffsetFactor ("Offset Factor", Range(-10, 10)) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True"
        }
        Cull [_CullMode]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/Shaders/Libs/Stocking.hlsl"
        float _KnitRecovering;
        TEXTURE2D(_KnitRecovery);
        SAMPLER(sampler_KnitRecovery);
        float4x4 _KnitBones[16];
        // Same spatial falloff as StockingSurface.Part.Contact. Only the
        // pressure changes during a pull. The opening stays attached to yarn.
        float KnitContact(float4 rest, float radial)
        {
            if (_KnitRelease <= 0 || radial >= 1.06)
                return 1;
            float2 p = rest.xz - float2(sign(rest.w)*(.031+.047*rest.y),-.013+.05*rest.y);
            float2 a = _KnitAnchor.xz - float2(sign(_KnitAnchor.w)*(.031+.047*_KnitAnchor.y),-.013+.05*_KnitAnchor.y);
            float facing = dot(p,a)*rsqrt(max(1e-12,dot(p,p)*dot(a,a)));
            return 1-_KnitRelease*smoothstep(-.12,.55,facing)*(1-smoothstep(.32,1.06,radial));
        }

        float3 HoseHemDisplacement(float4 rest, float3 normalOS)
        {
            if (!HoseHasCuff() || _KnitPull.w > .5) return 0;
            float offset = HoseHemOffset(rest.w);
            float rise = HoseHemShell(rest, _HoseTop + offset, smoothstep(0,.24,-offset));
            float3 displacement = normalOS * rise;
            // When a fold lifts the two independently skinned edges, cover the
            // subpixel gap along the surface. The resting seam stays welded.
            if (_FittedHose > .5)
            {
                float overlap = clamp(.16 * rise, 0, .00008) * smoothstep(.738,.75,rest.y);
                displacement += (float3(0,1,0) + normalOS * .5) * overlap;
            }
            return displacement;
        }

        float PressureHeight(float field)
        {
            float groove = 1-smoothstep(0,.21,abs(field-.38));
            float dome = saturate((field-.36)/.64);
            return _HosePressure.x*dome-.00085*_HosePressure.y*groove;
        }

        float MappedPressure(float materialY, float u, float side)
        {
            // Sample the same material texel as the CPU contact mesh.
            float2 cell = float2(floor(frac(u)*1024), clamp(floor(materialY*1024),0,1023)+step(0,side)*1024);
            float2 uv = (cell+.5)/float2(1024,2048);
            float height = PressureHeight(SAMPLE_TEXTURE2D_LOD(_KnitDamage,sampler_KnitDamage,uv,0).a);
            if (_KnitBreak.x < .34)
            {
                float2 anchor = HoseChart(_KnitAnchor);
                float hem = _KnitAnchor.y + HoseHemDepth(_KnitAnchor,anchor.x);
                float origin = HoseMaterialHeight(anchor.y,_HoseTop,hem);
                float delay = .03 + .13*saturate(abs(materialY-origin)/max(_KnitBreak.y,.001));
                float before = _KnitBreak.z*PressureHeight(SAMPLE_TEXTURE2D_LOD(_KnitPrevious,sampler_KnitPrevious,uv,0).a);
                height = lerp(before,height,smoothstep(delay,delay+.17,_KnitBreak.x));
            }
            return height;
        }

        float4 KnitRecovery(float2 uv, float4 rest, float4 ids, float4 weights)
        {
            if (_KnitRecovering < .5 || uv.x <= 0 || _KnitPull.w > .5) return 0;
            // A tear writes the two signed heights, propagation delay and loss
            // of support once. Animation only needs the current leg matrices.
            float4 data = SAMPLE_TEXTURE2D_LOD(_KnitRecovery,sampler_KnitRecovery,uv,0);
            float height = lerp(data.x, data.y, smoothstep(data.z, data.z + .17, _KnitBreak.x));
            if (HoseHasCuff())
            {
                float ring = _HoseTop + HoseHemOffset(rest.w);
                float movement = abs(_HoseHemGrip.z) + .0065*_HosePressure.z;
                if (ring < 0 || rest.y > ring+movement+.001) return 0;
                if (rest.y >= min(_HoseTop,ring)-.121-movement)
                {
                    float u = HoseChart(rest).x;
                    float hem = HoseLocalHem(ring,rest.w,u,HoseHemArc(u,rest.w));
                    if (rest.y > hem) return 0;
                    float m = HoseMaterialHeight(rest.y,_HoseTop,hem);
                    if (m != rest.y)
                    {
                        data.w *= 1-smoothstep(0,.012,abs(m-rest.y));
                        height = MappedPressure(m,u,rest.w)*(1-data.w)*(1-HoseFoldOverlap(rest.y,_HoseTop,hem));
                    }
                }
            }
            if (height == 0) return 0;
            if (_KnitRelease > 0 && rest.w * _KnitAnchor.w > 0)
                height *= KnitContact(rest, distance(rest.xyz, _KnitAnchor.xyz) / max(_KnitPull.x, .00001));
            float2 ray = normalize(rest.xz - float2(sign(rest.w)*(.031+.047*rest.y),-.013+.05*rest.y));
            float3 delta = float3(ray.x, 0, ray.y) * height;
            float3 offset = mul((float3x3)_KnitBones[(int)ids.x], delta) * weights.x;
            if (weights.y > 0) offset += mul((float3x3)_KnitBones[(int)ids.y], delta) * weights.y;
            if (weights.z > 0) offset += mul((float3x3)_KnitBones[(int)ids.z], delta) * weights.z;
            if (weights.w > 0) offset += mul((float3x3)_KnitBones[(int)ids.w], delta) * weights.w;
            return float4(offset, data.w) * KnitHemSupport(rest,HoseChart(rest).x);
        }
        ENDHLSL

        Pass
        {
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend [_FabricSource] [_FabricBlend], One Zero
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _RIM_LIGHT
            #pragma shader_feature _ _BACK_FACE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Libs/ToonCore.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                float4 rest : TEXCOORD2;
                float2 reliefUV : TEXCOORD3;
                float4 reliefIds : TEXCOORD4;
                float4 reliefWeights : TEXCOORD5;
                float4 color : COLOR;
                float4 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 surfaceData : COLOR; // xy: painted ramp controls, z: knee, w: fabric exposure
                float4 uv : TEXCOORD0;
                float4 normalWS : TEXCOORD1;
                half3 sheenAxis : TEXCOORD2;
                float3 viewDirWS : TEXCOORD3;
                float3 positionWS : TEXCOORD4;
                float4 rest : TEXCOORD5;
                float4 skinAndExtension : TEXCOORD6;
                half4 leg : TEXCOORD7;
            };

            CBUFFER_START(UnityPerMaterial)
                float _WardrobePart;
                float _JoinedSkinTop;
                float4 _WardrobeFill;
                float4 _SandalFocus;
                float4 _MTSpecularRamp_TexelSize;
                float4 _ElementRimColor;
                float4 _HitColor;
                float3 _Color;
                float _MainTexAlphaCutoff;
                float3 _Color2;
                float _UseMaterial2;
                float3 _Color3;
                float _UseMaterial3;
                float3 _Color4;
                float _UseMaterial4;
                float3 _Color5;
                float _UseMaterial5;
                float3 _FaceBlushColor;
                float _UseCoolShadowColorOrTex;
                float3 _EmissionColor_MHY;
                float _UseVertexColorAO;
                float3 _MTMapDarkColor;
                float _HitColorFresnelPower;
                float3 _MTMapLightColor;
                float _UseVertexRampWidth;
                float3 _MTShadowMultiColor;
                float _LightIntensity;
                float3 _MTSharpLayerColor;
                float _UseBackFaceUV2;
                float _LightArea;
                float _UseLightMapColorAO;
                float3 _MTSpecularColor;
                float _HitColorScaler;
                float3 _SpecularColor;

                float _UseSaturation;
                float _UseShadowTransition;
                float _MainTexAlphaUse;
                float _ShadowRampWidth;
                float _EmissionScaler;
                float _EmissionScaler1;
                float _EmissionScaler2;
                float _EmissionScaler3;
                float _EmissionScaler4;
                float _EmissionScaler5;
                float _EmissionStrengthLerp;
                float _FaceBlushStrength;

                float _MTMapBrightness;
                float _MTMapTileScale;
                float _MTSharpLayerOffset;
                float _MTShininess;
                float _MTSpecularAttenInShadow;
                float _MTSpecularScale;
                float _MTUseSpecularRamp;
                float _Shininess;
                float _Shininess2;
                float _Shininess3;
                float _Shininess4;
                float _Shininess5;
                float _SpecMulti;
                float _SpecMulti2;
                float _SpecMulti3;
                float _SpecMulti4;
                float _SpecMulti5;

            CBUFFER_END

            float4 mhy_AvatarLightDir;
            float4 mhy_CharacterOverrideLightDir;
            float4 mhy_CharacterOverrideLightDirInShadow;
            #include "Assets/Shaders/Libs/ToonBodyLighting.hlsl"
            #include "Assets/Shaders/Libs/WardrobeRain.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_LightMapTex);
            SAMPLER(sampler_LightMapTex);
            TEXTURE2D(_MTMap);
            SAMPLER(sampler_MTMap);
            TEXTURE2D(_MTSpecularRamp);
            SAMPLER(sampler_MTSpecularRamp);
            TEXTURE2D(_PackedShadowRampTex);
            SAMPLER(sampler_PackedShadowRampTex);
            #include "Assets/Shaders/Libs/YaeSkin.hlsl"

            // The body atlas separates pale embroidery from the darker dyed fabric.
            // The height profile is fitted to Keqing's object-space mesh.
            void ShadeStockings(float3 n, half3 sheenAxis, half2 coverage, float3 l,
                                float nv, half ramp, half gloss, half red, half knit,
                                inout float3 diffuse, out float3 highlight)
            {
                half facing = saturate(nv);
                half nl = dot(n, l);
                half key = smoothstep(-0.24, 0.82, nl) * lerp(0.42, 1.0, ramp);
                half thread = smoothstep(0.18, 0.33, red);
                half knee = coverage.x;
                half exposed = coverage.y;

                // Layer the cool dye over a warm, stretched center. Keep the hem in shade.
                half sheer = smoothstep(0.18, 0.91, facing + 0.05 * nl);
                half skin = sheer * (0.36 + 0.64 * exposed) * (0.76 + 0.24 * key);
                half3 dye = lerp(half3(0.31, 0.23, 0.35), half3(0.78, 0.59, 0.69), sheer);
                half3 warmth = lerp(half3(1.46, 1.13, 1.10), half3(1.57, 1.02, 0.98), knee);
                dye = lerp(dye, warmth, skin);
                half3 embroidery = lerp(half3(0.77, 0.62, 0.80), half3(1.41, 1.26, 1.34), 0.45 * facing + 0.55 * key);
                diffuse *= lerp(dye * (1.0 + 0.055 * knit), embroidery, thread);

                // A broad, low-energy fibre lobe follows the light, with no fixed hotspots.
                half alignment = saturate(dot(n, normalize(sheenAxis)));
                half roughness = _HoseTop > 0 ? _Hose.w : .52;
                half lobe = pow(alignment, max(1.0, _Shininess3 * lerp(1.35,.24,roughness)));
                half weave = saturate((gloss - 0.25) * 4.0);
                half sheen = _HoseTop > 0 ? _Hose.z : .56;
                half satin = lobe * (.62 + .38 * weave) * (.78 + .22 * facing);
                half nap = 4.0 * facing * (1.0-facing);
                half3 silk = half3(.84,.76,1) * (satin + .14*nap*alignment) * (sheen * (1.85 + 1.65 * sheen * (1.0-roughness)));
                // Cool reflected light sits just inside the silhouette, away from the key.
                half grazing = 1.0 - smoothstep(0.12, 0.65, facing);
                half bounce = grazing * smoothstep(0.0, 0.32, facing) * (1.0 - 0.72 * key);
                half3 reflection = silk * (1.0 + 0.16 * knit) * key * exposed * (1.0 - 0.48 * thread * (1-step(.5,_Hose.x)))
                                 + half3(0.20, 0.175, 0.35) * bounce * (0.55 + 0.45 * exposed);
                highlight = reflection * _SpecMulti3 * _SpecularColor * _ES_CharacterMainLightBrightness;
            }

            #include "Assets/Shaders/Libs/HosieryMotif.hlsl"
            #include "Assets/Shaders/Libs/StockingThreads.hlsl"

            // Average only pressure over a small, fixed material footprint.
            // Differencing adjacent screen pixels magnifies 8-bit atlas steps on zoom.
            float ReliefAt(float4 rest, float2 chart)
            {
                const float texel = 1.0 / 1024.0;
                return PressureHeight(KnitSampleDamage(rest, chart,
                    float2(2*texel, 0), float2(0, 2*texel)).a);
            }

            // Skin and yarn share the same incident light. Optical depth controls
            // how much of this skin reaches the camera through the stocking.
            void ShadeHosiery(Varyings input, float3 N, float3 V, float3 L, half knit,
                              inout half4 albedo, out float3 diffuseOut, out float3 specOut, out half alpha)
            {
                float4 rest = input.rest;
                float2 skinChart = HoseChart(rest);
                float2 chart = skinChart;
                // Bend the knit over the instep. The angular leg projection
                // alone collapses the courses on the flat top of the toes.
                float foot = (_WardrobePart == 1 || _WardrobePart == 4) ? 1-smoothstep(.055,.122,rest.y) : 0;
                float toe = foot*smoothstep(.042,.086,rest.z);
                float instep = foot*smoothstep(.0,.047,rest.z);
                half footStretch = 0, sole = 0;
                if (_FittedHose > .5)
                {
                    // The closed knit already turns around the heel. Its
                    // negative radial Z is the sole, even when the foot points.
                    sole = 1-smoothstep(-.016,.009,rest.z+.013-.05*rest.y);
                    half arch = 1-smoothstep(.055,.145,rest.y);
                    half tips = 1-smoothstep(.014,.052,rest.y);
                    footStretch = arch*(.49+.33*sole)+.18*tips;
                    foot=toe=instep=0;
                }
                float2 weaveOffset = float2(instep*(.5+3.8*(rest.x-sign(rest.w)*.035)-chart.x),
                                            -instep*max(0,rest.z-.016));
                skinChart += weaveOffset;
                float2 skinDx = ddx(skinChart), skinDy = ddy(skinChart);
                skinDx.x -= round(skinDx.x);
                skinDy.x -= round(skinDy.x);
                float hemHeight = _HoseTop, hem = 0, hemAA = 0, gripArc = 0, gather = 0, overlap = 0;
                if (HoseHasCuff())
                {
                    gripArc = HoseHemArc(chart.x,rest.w);
                    hemHeight = HoseLocalHem(hemHeight+HoseHemOffset(rest.w),rest.w,chart.x,gripArc);
                    hem = hemHeight - rest.y;
                    hemAA = max(fwidth(hem),.00035);
                    gather = smoothstep(0,.24,-HoseHemOffset(rest.w));
                    overlap = HoseFoldOverlap(rest.y,_HoseTop,hemHeight);
                    chart.y = HoseMaterialHeight(rest.y,_HoseTop,hemHeight);
                }
                float2 dxUV = ddx(chart), dyUV = ddy(chart);
                dxUV.x -= round(dxUV.x);
                dyUV.x -= round(dyUV.x);
                float2 innerChart = float2(chart.x,HoseFoldInnerHeight(chart.y,_HoseTop,hemHeight));
                float2 innerDx = float2(dxUV.x,ddx(innerChart.y)), innerDy = float2(dyUV.x,ddy(innerChart.y));
                half2 foldLayers = half2(0,overlap);
                half4 damage = 0;
                if (_KnitEnabled > .5)
                    damage = KnitDamage(rest,chart,dxUV,dyUV,hemHeight,overlap,foldLayers);
                // Damage and contact use the original picking coordinates.
                half4 skinFiber = HoseFiberTile(skinChart,skinDx,skinDy);
                half4 fiber = skinFiber;
                UNITY_BRANCH
                if (HoseHasCuff() && hem >= -hemAA && abs(chart.y-rest.y) > .00001)
                    fiber = HoseFiberTile(chart,dxUV,dyUV);
                UNITY_BRANCH
                if (foldLayers.x > .001)
                    fiber = lerp(fiber,HoseFiberTile(innerChart,innerDx,innerDy),foldLayers.x);
                float2 weaveDx = instep > 0 ? skinDx : dxUV;
                float2 weaveDy = instep > 0 ? skinDy : dyUV;
                HoseWeave weave = HoseThreads(fiber,chart+weaveOffset,weaveDx,weaveDy,foldLayers.x);
                half stitch = weave.stitch;
                half pores = 0, missing = damage.r;
                UNITY_BRANCH if (weave.detail > 0)
                {
                    // Keep the tear's silhouette independent from skin relief.
                    half rimWeight = weave.detail*(1-foldLayers.x)*saturate(2*damage.g)*saturate(1-damage.b);
                    missing = lerp(missing, smoothstep(.17,.83,missing-.10*weave.fine), rimWeight);
                    const float2 grainScale = float2(2,5);
                    pores = weave.detail * (SAMPLE_TEXTURE2D_GRAD(_FiberTile,sampler_FiberTile,
                        skinChart*grainScale, skinDx*grainScale, skinDy*grainScale).a-.5);
                }
                bool lifted = _KnitPull.w > .5;
                float radial = KnitDistance(rest);
                half contactWeight = (1-input.leg.z)*KnitContact(rest,radial);
                half reliefLight = 0;
                float2 castOffset = 0;
                // Project pressure on the original skinned surface. Differentiating
                // the bulge itself makes every displaced triangle a different basis.
                if (_KnitEnabled > .5 && !lifted)
                {
                    float3 dx = ddx(input.skinAndExtension.xyz), dy = ddy(input.skinAndExtension.xyz);
                    float3 u = cross(dy,N), v = cross(N,dx);
                    float det = dot(dx,u);
                    float invDet = sign(det)/max(abs(det),1e-12);
                    float support = contactWeight*(1-overlap);
                    float2 dSupport = float2(ddx(support), ddy(support));
                    float height = PressureHeight(damage.a);
                    float2 dh = float2(ddx(height*support), ddy(height*support));
                    // The chart wraps horizontally. One vertical unit is a metre,
                    // while one horizontal unit spans the whole circumference.
                    const float2 stepUV = float2(5,2)/1024.0;
                    float2 pixel = max(abs(dxUV),abs(dyUV))/stepUV;
                    float closeUp = 1-smoothstep(.65,1.2,max(pixel.x,pixel.y));
                    // Keep the original footprint for distant pixels and the welt cut-off.
                    if (HoseHasCuff()) closeUp *= smoothstep(.001,.003,hem);
                    UNITY_BRANCH
                    if (damage.a > .10 && closeUp > 0)
                    {
                        float2 du = float2(stepUV.x,0), dv = float2(0,stepUV.y);
                        float2 slopeUV = float2(ReliefAt(rest,chart+du) - ReliefAt(rest,chart-du),
                                                ReliefAt(rest,chart+dv) - ReliefAt(rest,chart-dv)) / (2*stepUV);
                        float2 filtered = support * float2(dot(slopeUV,dxUV),dot(slopeUV,dyUV)) + height*dSupport;
                        dh = lerp(dh,filtered,closeUp);
                    }
                    float3 gradient = (u*dh.x+v*dh.y)*invDet;
                    // Project the light into the leg chart. Sample towards the
                    // yarn casting the shadow, keeping the opposite lip lit.
                    float2 chartLight = (dxUV*dot(u,L)+dyUV*dot(v,L))*invDet;
                    castOffset = clamp(chartLight*.0016,-.012,.012);
                    float3 slope = gradient*rsqrt(1+1.15*dot(gradient,gradient));
                    reliefLight = clamp(-dot(slope,L),-.55,.55);
                    N = normalize(N-slope*lerp(.36,1.03,damage.r));
                }
                half skinContact = 0, weltFace = 0, weltUnderside = 0;
                half foldDensity = .92;
                if (HoseHasCuff())
                {
                    float relief = HoseCuffProfile(rest.y,hemHeight,gather,gripArc,chart.x,rest.w);
                    // Shade the displaced profile once through its surface normal.
                    // Extra shoulder highlights or dark bands would harden soft skin.
                    float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS);
                    float3 u = cross(dy,N), v = cross(N,dx);
                    float invDet = sign(dot(dx,u))/max(abs(dot(dx,u)),1e-12);
                    float3 slope = (u*ddx(relief) + v*ddy(relief))*invDet;
                    slope *= rsqrt(1+dot(slope,slope));
                    float normalResponse = lerp(.74,.93,smoothstep(-.001,.012,hem));
                    N = normalize(N - normalResponse*slope);

                    // Only the fine contact receives extra occlusion. Keep the
                    // broad skin shoulder in the character's ordinary lighting.
                    float taut = gripArc*_HoseHemGrip.w;
                    float lightDepth = clamp((ddx(hem)*dot(u,L) + ddy(hem)*dot(v,L))*invDet,-1,1);
                    float castReach = max(0,lightDepth)*(.0014+.0008*gather+.0008*taut);
                    skinContact = HoseHemBell(hem+.0005,.0017+.5*hemAA) * (.28+.08*gather+.10*taut);
                    skinContact += .20*max(0,lightDepth)*HoseHemBell(hem+.0007+.5*castReach,.0012+castReach+.5*hemAA);
                    if (_HosePressure.z > .5)
                    {
                        // Keep the underlying layer visible between creases.
                        // Stretched courses lose density beneath the fingers.
                        half ridge = saturate(relief*535);
                        weltFace = .48*HoseHemBell(hem-.005,.005+hemAA);
                        foldDensity = (.075+.43*ridge+.24*weltFace)*(1-.64*taut);
                    }
                    else
                    {
                        weltFace = HoseHemBell(hem-.011,.009+hemAA);
                        weltUnderside = HoseHemBell(hem-.023,.007+hemAA);
                    }
                }
                half nv = saturate(abs(dot(N,V)));
                half nl = dot(N,L);
                half key = smoothstep(-.66, 1.14, nl);
                half day = saturate(_ES_CharacterColorTone);
                half3 shade = lerp(half3(.38,.37,.62),half3(.62,.40,.47),day);
                // Sky fill keeps the skin volume readable with a back-facing night key.
                half sky = saturate(dot(N,float3(.42,.36,-.83))*.5+.5);
                half backLight = day*(1-smoothstep(-.7,.05,dot(V,L)));
                half fill = (1-day+.54*backLight)*sky*sky;
                half3 irradiance = (lerp(shade,1,key)+fill*half3(.48,.42,.34))*_ES_CharacterMainLightBrightness;
                half front = input.leg.x, inner = input.leg.y;
                half knee = 1-smoothstep(.0,.083,abs(rest.y-.482+.009*inner));
                half shin = (1-smoothstep(.015,.052,abs(rest.x-sign(rest.w)*(.028+.045*rest.y))))*front;
                half calf = 1-smoothstep(.0,.143,abs(rest.y-.343));
                half ankle = 1-smoothstep(.0,.078,abs(rest.y-.144));
                half thigh = smoothstep(.51,.68,rest.y);
                half hemShade = smoothstep(.68,.826,rest.y-.17*rest.z);
                half occlusion = (1-.39*hemShade)*(1-inner*(.08+.14*thigh));
                half blush = saturate(knee*(.05+.47*front*front)+.17*ankle+.14*inner*thigh);
                half3 skin = lerp(half3(.88,.634,.544),half3(.98,.452,.381),blush);
                skin *= 1 + .055*(skinFiber.b-.5)+.024*(skinFiber.a-.5)+.050*pores;
                half terminator = 4*key*(1-key);
                half3 skinLight = irradiance + half3(.085,.033,.025)*terminator*_ES_CharacterMainLightBrightness;
                half volume = smoothstep(.04,.98,nv*.55+lerp(2*sky-1,nl,day-backLight)*.45-.015);
                half3 flesh = skin*skinLight*occlusion*lerp(half3(.48,.42,.56),1,volume);
                // A little warm fill beneath stretched yarn keeps the shadow
                // on the sole in the same colour family as the exposed skin.
                flesh += skin * half3(.105,.095,.085)*footStretch*(1-volume)*occlusion*_ES_CharacterMainLightBrightness;
                flesh *= 1+.062*calf*shin-.055*ankle-.034*inner;
                float3 H = SafeNormalize(V+L);
                half nh = saturate(dot(N,H));
                half3 skinGlint = half3(.095,.060,.044)*pow(nh,9)*key*(.6+.4*knee);
                flesh += skinGlint*(1+.18*pores)*occlusion*_ES_CharacterMainLightBrightness;
                flesh *= 1 - half3(.14,.15,.16)*skinContact;

                half lift = KnitTransfer(rest);
                if (lifted) ClipKnitTransfer(damage.r,lift);
                // Ownership is not stretch. Undeformed courses must retain their
                // density even after the moving surface takes over their drawing.
                half strain = lifted ? saturate(input.skinAndExtension.w*(1+.10*_KnitPull.z)) : 0;
                // Keep some yarn visible at the shoulders of a deep pull.
                half crease = lifted ? input.leg.w : 0;
                half yarnMass = (1-strain*(.68+.14*strain))*(1+.34*crease);
                yarnMass *= 1 + strain * (.18*(fiber.b-.5)+.16*(fiber.g-.5));
                // Change the amount of yarn, including net strands. Keep
                // pattern coverage, dye and the extra layers of a roll intact.
                yarnMass *= 1-.36*footStretch;
                half motif = 0;
                half4 patternSample = 0;
                half covered = 1, foldLight = 0;
                if (HoseHasCuff())
                {
                    float aa = hemAA;
                    covered = smoothstep(-aa,aa,hem);
                    if (_HosePressure.z < .5)
                    {
                        float load = gripArc * _HoseHemGrip.w;
                        float ridge = HoseHemBell(hem-.011,.010+aa);
                        float valley = HoseHemBell(hem-.024,.009+aa);
                        foldLight = (.035+.14*gather+.07*load)*ridge - (.025+.16*gather+.10*load)*valley;
                        float rollTravel = max(0,_HoseTop-hemHeight);
                        float rollQ = hem/HoseFoldWidth(rollTravel);
                        foldLight -= .07*smoothstep(.006,.155,rollTravel)*HoseHemBell(rollQ-.47,.13);
                    }
                }
                if (_Hose.x >= 3)
                {
                    float2 scale = _Hose.x == 5 ? HoseNetRepeat : HosePatternRepeat;
                    float2 patternUV = (chart + weaveOffset) * scale;
                    float aa = hemAA;
                    float2 patternDx = weaveDx*scale;
                    float2 patternDy = weaveDy*scale;
                    patternSample = SAMPLE_TEXTURE2D_GRAD(_HosePattern,sampler_HosePattern,patternUV,patternDx,patternDy);
                    motif = patternSample.r;
                    if (_Hose.x == 6)
                    {
                        aa = max(abs(dxUV.y)+abs(dyUV.y),.00035);
                        motif = HoseThighMotif(motif,chart,abs(dxUV)+abs(dyUV));
                        UNITY_BRANCH
                        if (foldLayers.x > .001)
                        {
                            half innerMotif = SAMPLE_TEXTURE2D_GRAD(_HosePattern,sampler_HosePattern,innerChart*scale,innerDx*scale,innerDy*scale).r;
                            innerMotif = HoseThighMotif(innerMotif,innerChart,abs(innerDx)+abs(innerDy));
                            motif = lerp(motif,innerMotif,foldLayers.x);
                        }
                    }
                }
                half3 dye = _HoseDye.rgb;
                if (_Hose.x == 2) dye = lerp(dye,_HoseTrim.rgb,smoothstep(.12,.76,rest.y));
                if (_Hose.x == 6 && _HoseDesign == 3)
                    dye = lerp(dye,_HoseTrim.rgb,.78*smoothstep(.14,.64,lerp(chart.y,innerChart.y,foldLayers.x)));
                if (_Hose.x < .5)
                {
                    if (_HosePressure.z > .5) motif = HoseStarMotif(chart,abs(dxUV)+abs(dyUV));
                    else if (_JoinedSkinTop == 0) motif = smoothstep(.18,.33,albedo.r)*(1-smoothstep(.78,.812,rest.y));
                }
                bool net = _Hose.x == 5;
                // The circular courses close into a line at the toe seam.
                // Finish the pattern on sheer yarn before its UVs converge.
                half patternWeight = _FittedHose > .5 ? smoothstep(.004,.012,rest.y) : 1;
                half decoration = net ? 0 : motif*patternWeight;
                dye = lerp(dye,_HoseTrim.rgb,decoration);

                // A curved layer presents more overlapping filaments near the silhouette.
                // A raised fold is seen through both sides of the weave.
                // Limit edge darkening as the turned layer becomes tangent.
                half pathFloor = lifted ? .085 + .125*lift : .085;
                pathFloor += .10*footStretch;
                half path = rsqrt(pathFloor + (1-pathFloor)*nv*nv);
                half denier = _Hose.y;
                half depth = HoseThreadDepth(denier);
                if (_Hose.x < .5) depth *= 1.46;
                depth *= 1+.15*ankle+.09*foot+.17*toe-.105*knee*front-.055*thigh+.04*knit+(.25+.45*strain)*stitch+.10*weave.grain;
                depth = lerp(depth,_Hose.x < .5 ? 1.45 : 2.65,decoration);
                half rim = damage.g*(1-damage.r);
                // A wider footprint estimates the neighbouring intact yarn that
                // shades exposed skin and the local loss of tension outside a run.
                half openAround = 0;
                half lipShadow = 0;
                UNITY_BRANCH
                if (_KnitEnabled > .5 && !lifted && (damage.r+damage.g+damage.a) > .001)
                {
                    float2 uv = float2(chart.x,(chart.y+step(0,rest.w))*.5);
                    openAround = (1-overlap)*SAMPLE_TEXTURE2D_LOD(_KnitDamage,sampler_KnitDamage,uv,3.7).r;
                    float2 shadowUV = uv + castOffset*float2(1,.5);
                    lipShadow = damage.r*(1-SAMPLE_TEXTURE2D_LOD(_KnitDamage,sampler_KnitDamage,shadowUV,2.55).r);
                }
                // Surviving turns set thickness; an exposed backing keeps single-layer transmission.
                depth *= (1+foldDensity*foldLayers.y)*(1+.42*rim+.10*damage.b+.10*(1-overlap)*(1-smoothstep(.01,.13,abs(damage.a-.36))));
                // Unravelling redistributes the yarn into thin and dense courses.
                depth *= 1-saturate(.39*damage.a*(1-overlap)+.32*openAround)*(1-damage.r);
                if (_Hose.x == 4) depth *= .86;
                half opacity = (1-exp2(-depth*path*yarnMass))*covered;
                if (net) opacity = lerp(.62*opacity, motif*covered*(1-exp2(-7.5*path*yarnMass)), patternWeight);
                half pale = smoothstep(.52,.78,min(dye.r,dye.g));
                half3 yarn = dye*irradiance*occlusion*lerp(.44,.87,volume);
                yarn += pale*half3(.11,.15,.21)*(.4+.6*nv)*irradiance;
                yarn *= (1 + foldLight) * (1-.12*weltUnderside*(1-.55*key));
                // Dyed filaments tint the transmitted light as well as reflecting it.
                half3 tint = lerp(half3(.63,.78,.87),1,saturate(dye.r*1.6));
                if (_Hose.x < .5) tint = half3(.73,.67,.92);
                tint = lerp(tint,half3(.73,.55,.99),saturate((dye.b-dye.r)*4));
                half rough = _Hose.w;
                half sheen = _Hose.z;
                // Fibres run along the leg. Broaden the half-vector response along
                // the wale, keeping a narrower sweep around the circumference.
                half2 slope = net ? HoseNetSlope(patternSample,patternWeight) : weave.slope;
                float3 threadN = HoseThreadNormal(N,ddx(input.positionWS),ddy(input.positionWS),weaveDx,weaveDy,slope);
                float3 across = SafeNormalize(cross(float3(0,1,0),threadN));
                half side = dot(H,across);
                half along = dot(H,cross(threadN,across));
                half nap = HoseNap(threadN,across,H,rough);
                nap *= .79+.21*front+.10*shin*calf;
                half grazingSheen = pow(saturate(1-nv),2.2)*smoothstep(.0,.27,nv);
                half edge = 4*nv*(1-nv);
                half silk = (.156+.255*sheen)*nap*(.26+.74*key)+.026*edge*(.6+.4*key)+.085*grazingSheen;
                silk += .12*fill*nv*nv+.11*backLight*grazingSheen;
                half3 glintTint = lerp(half3(.86,.76,1),half3(1,.90,.87),day*.55);
                half3 glint = glintTint;
                glint *= silk*sheen*(1+.42*stitch+.09*knit+.34*weave.filament)*occlusion*_ES_CharacterMainLightBrightness;
                glint += half3(.017,.018,.032)*edge*(1-key)*(.45+.55*sheen);
                // Dense elastic has a rounded woven face, so its broad reflection
                // remains readable even where the lace mask is fully opaque.
                glint += glintTint*(.06*weltFace*pow(nh,8)*(.25+.75*key))*sheen*occlusion*_ES_CharacterMainLightBrightness;
                glint *= _SpecMulti3 * 1.92 * (1-.22*strain)*(1-.44*decoration*(1-.55*weltFace));
                glint *= (1 + foldLight - .32*crease) * (1-.14*weltUnderside);
                if (net)
                {
                    half3 strand = HoseNetYarn(threadN,V,L,H,patternSample.a,dye,sheen);
                    yarn = lerp(yarn,strand*irradiance*occlusion,patternWeight);
                    glint *= 1-patternWeight;
                }
                half contact = (.48*damage.g+.42*damage.r*(1-openAround)+.74*lipShadow)*_HosePressure.y*contactWeight;
                // Warm transmission near compression, with a cooler reflected
                // shoulder on the light-facing side of the exposed skin.
                half release = smoothstep(.41,.94,damage.a)*damage.r;
                flesh *= 1+damage.r*(.34*reliefLight-.065*(1-release)*contactWeight);
                flesh *= lerp(1,half3(1.01,.96,.95),damage.r*(1-release)*_HosePressure.y*contactWeight);
                flesh += half3(.065,.048,.042)*release*contactWeight*pow(nh,16)*key;
                glint += half3(.055,.041,.047)*damage.g*saturate(.5+reliefLight)*sheen;
                half pressure = 1-smoothstep(.0,.17,abs(damage.a-.40));
                half compression = pressure*_HosePressure.y*contactWeight*(1-overlap);
                flesh *= 1-half3(.05,.105,.115)*compression;
                yarn *= 1-.08*compression;
                glint *= 1-.46*compression;
                flesh *= 1-half3(.18,.21,.23)*contact;
                flesh *= 1-half3(.018,.025,.028)*compression;
                flesh *= 1-half3(.066,.084,.081)*damage.r*denier*_HosePressure.y*contactWeight;
                if (!lifted && _KnitPull.y > .001 && rest.w*_KnitAnchor.w > 0)
                {
                    float3 offset = rest.xyz-_KnitAnchor.xyz;
                    float sweep = saturate(dot(offset,_KnitTravel)/max(.00001,dot(_KnitTravel,_KnitTravel)));
                    float separation = length(offset-_KnitTravel*(.45*sweep))/max(.001,_KnitPull.x);
                    half castShade = (1-smoothstep(.11,.85,separation))*_KnitPull.y*_KnitPull.z;
                    flesh *= 1-half3(.25,.27,.30)*castShade*(.35+denier);
                }

                // Package reflection and coloured transmission as one positive
                // optical layer before sharing it between the two surfaces.
                // This preserves the fitted colour at contact instead of removing
                // the skin tint as soon as ownership moves to the lifted cloth.
                half yarnAlpha = opacity*(1-missing);
                half tintFloor = min(tint.r,min(tint.g,tint.b));
                half absorption = 1+(1-yarnAlpha)*(1-tintFloor);
                half layerAlpha = yarnAlpha*absorption;
                half layerScale = rcp(absorption);
                half3 layerYarn = (yarn+flesh*(1-yarnAlpha)*(tint-tintFloor))*layerScale;
                half topAlpha = layerAlpha*lift;
                // At oblique angles the projected patch leaves the source
                // before its neighbouring threads overlap it. Keep some of
                // the contact shadow in that transition, fading at both ends.
                half contactLift = lift * (1 - .52*(1-lift)*saturate(_KnitPull.z*1.6));
                half baseAlpha = layerAlpha*(1-contactLift)/max(.002,1-layerAlpha*contactLift);
                half fabric = lifted ? 1 : baseAlpha;
                alpha = lifted ? topAlpha : 1;
                if (lifted) clip(alpha-.001);
                diffuseOut = lerp(flesh,layerYarn,fabric);
                // Premultiplied transmission from the skinned foot. As the
                // yarn lifts off the skin, light scatters into the weave.
                if (_FittedHose > .5)
                {
                    half pocket = (1-smoothstep(.017,.031,rest.y)) * (1-overlap);
                    half bridge = smoothstep(.045,.81,input.surfaceData.x);
                    half angle = smoothstep(.24,.82,nv) * (.30+.70*smoothstep(.001,.006,rest.y));
                    half direct = angle * (1-bridge) * lerp(.79,.20,sole);
                    half light = pocket * (1-fabric);
                    diffuseOut -= flesh * light * (direct + bridge * lerp(.22,.068,sole));
                    alpha = 1 - light * direct * .84;
                    // A separate stocking already has shaded skin underneath.
                    // Reveal that skin through the opening, including at grazing angles.
                    half coverage = 1-smoothstep(.56,.98,missing);
                    clip(coverage-.001);
                    diffuseOut *= coverage;
                    alpha *= coverage;
                }
                specOut = glint*layerScale*fabric;
                albedo.rgb = lerp(skin,dye,fabric);
                UNITY_BRANCH if (_WardrobeRain > 0)
                {
                    KnitRain rain = RainOnKnit(chart, sign(rest.w), max(abs(dxUV),abs(dyUV)),
                                                half3(side, along, nh));
                    // Attenuate only diffuse light crossing the weave. Preserve
                    // skin in open areas, coverage, and the original yarn glint.
                    half cloth = saturate(fabric * 2.65);
                    half warm = saturate((dye.r - dye.b) * 2.6);
                    half uptake = (.23 - .024*pale - .016*warm) * rain.moisture;
                    diffuseOut *= 1 - cloth * uptake;

                    // Reuse the existing anisotropic weave lobe. Reserve the
                    // sharper, angle-dependent response for local surface water.
                    half film = cloth * rain.film * (.32 + .68 * sheen);
                    half grazing = 1 - nv;
                    half fresnel = .022 + .22 * grazing * grazing * grazing * grazing;
                    half filmLight = film * (fresnel + (.078 - .046*rough) * nap);
                    half light = (.48 + .52*key) * occlusion * _ES_CharacterMainLightBrightness;
                    half3 waterTint = lerp(glintTint, half3(1,.94,.90), warm * .6);
                    specOut *= 1 + cloth * rain.moisture * .14;
                    specOut += waterTint * filmLight * light;
                    diffuseOut *= 1 - rain.shadow;
                    specOut = specOut * (1 - rain.shadow) + half3(.94,.98,1) * rain.reflection * light;
                }
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.skinAndExtension = float4(TransformObjectToWorld(input.positionOS.xyz), input.color.b);
                float4 relief = KnitRecovery(input.reliefUV, input.rest, input.reliefIds, input.reliefWeights);
                input.positionOS.xyz += relief.xyz + HoseHemDisplacement(input.rest,input.normalOS.xyz);
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                output.rest = input.rest;
                float2 radial = input.rest.xz - float2(sign(input.rest.w)*(.031+.047*input.rest.y),-.013+.05*input.rest.y);
                radial *= rsqrt(max(dot(radial,radial),.00001));
                output.leg.xy = smoothstep(-.12,.94,float2(radial.y,-sign(input.rest.w)*radial.x));
                output.leg.zw = half2(relief.w, input.color.a);
                output.positionWS = positionInputs.positionWS;
                output.uv.xy = input.uv;
                output.uv.zw = input.uv2;
                output.surfaceData.xy = input.color.xy;

                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS.xyz);
                output.normalWS.xyz = normalInputs.normalWS;
                output.viewDirWS = GetWorldSpaceViewDir(positionInputs.positionWS);


                Light light = GetMainLight();

                float NdotL = dot(normalInputs.normalWS, light.direction);
                output.normalWS.w = NdotL * 0.5 + 0.5;

                // Stretch the lobe along the fabric while retaining knee and ankle curvature.
                float3 axis = TransformObjectToWorldDir(float3(0, 1, 0));
                float3 h = SafeNormalize(output.viewDirWS) + 0.55 * light.direction;
                output.sheenAxis = h - 0.65 * dot(h, axis) * axis;
                float3 p = _KnitPull.w > 0.5 ? input.rest.xyz : input.positionOS.xyz;
                output.surfaceData.z = (1.0 - smoothstep(0.0, 0.093, abs(p.y - 0.49)))
                                     * saturate(input.normalOS.z * 1.5);
                output.surfaceData.w = smoothstep(0.10, 0.29, p.y)
                                     * (1.0 - smoothstep(0.69, 0.89, p.y - 0.24 * p.z));
                return output;
            }

            #pragma enable_d3d11_debug_symbols

            // Ramp level有5个，分别对应5个材质, 分冷暖色调,共10个Level
            half4 frag(Varyings input, half facing : VFACE) : SV_Target
            {
                ClipFittedHose(input.rest);
                half coverage = 1;
                float4 overrideLight = float4(0, 0, 0, 0);
                float2 uv = input.uv.xy;
                float3 N = input.normalWS.xyz;
                if (_KnitPull.w > 0.5 && facing < 0) N = -N;

                //背面渲染
                #ifdef _BACK_FACE
                //是否使用背面UV2
                bool isBackFace = facing < 0;
                uv = isBackFace && _UseBackFaceUV2 != 0.0 ? input.uv.zw : input.uv.xy;
                N = isBackFace ? -input.normalWS.xyz : input.normalWS.xyz;
                #endif

                //x: 控制RampCoord X的偏移;  y : RampWidth;  z: 控制描边宽度;  w: 控制描边偏移
                float2 vertexColor = input.surfaceData.xy;
                float3 normalizeNormal = normalize(N);
                float3 normalVS = TransformWorldToViewDir(N, false);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS.xyz);
                Light light = GetMainLight(shadowCoord);
                float atten = light.shadowAttenuation;
                overrideLight.x = atten;

                float3 L = light.direction;
                float3 V = SafeNormalize(input.viewDirWS);
                float3 H = normalize(V + L);
                float NdotH = max(dot(N, H), 0.001);
                float NdotV = dot(N, V);
                float facingNormal = dot(normalizeNormal, V);

                //MainTex=======================================
                half4 albedoTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                bool useFaceBlush = _MainTexAlphaUse == 3.0;
                bool useAlphaCutoff = _MainTexAlphaUse == 1.0;
                bool isEmission = _MainTexAlphaUse == 2.0;

                float faceBlushStrength = albedoTex.w * _FaceBlushStrength;
                float3 faceBlushColor = lerp(albedoTex.xyz, _FaceBlushColor.xyz, faceBlushStrength);
                float3 mainTexColor = useFaceBlush ? faceBlushColor : albedoTex.xyz;

                float alphaCutoff = albedoTex.w - _MainTexAlphaCutoff;
                if (useAlphaCutoff && alphaCutoff < 0.0)
                {
                    discard;
                }
                //=======================================Material ID=======================================
                //x:高光范围（如果>0.9，则是金属）
                //y:控制RampMapUV的X的偏移量（AO）和顶点色一起控制
                //z:高光强度
                //w:材质ID
                float4 lightMap = SAMPLE_TEXTURE2D(_LightMapTex, sampler_LightMapTex, uv);

                // Fade the diagonal knit before its period drops below three pixels.
                // Evaluate derivatives before the material split so adjacent lanes share valid UVs.
                float2 yarn = float2(uv.x + 0.46 * uv.y, uv.y - 0.46 * uv.x) * 760.0;
                half2 yarnFade = saturate(1.0 - 2.45 * fwidth(yarn));

                float materialIndex = _UseMaterial2 != 0 && lightMap.w >= 0.8 ? 2.0 : 1.0;
                materialIndex = _UseMaterial3 != 0 && lightMap.w >= 0.4 && lightMap.w < 0.6 ? 3.0 : materialIndex;
                materialIndex = _UseMaterial4 != 0 && lightMap.w >= 0.2 && lightMap.w < 0.4 ? 4.0 : materialIndex;
                materialIndex = _UseMaterial5 != 0 && lightMap.w >= 0.6 && lightMap.w < 0.8 ? 5.0 : materialIndex;

                bool4 isMaterial = materialIndex == float4(2.0, 3.0, 4.0, 5.0);
                // Below the exposed thigh the original stocking shares the shoe
                // band. Above it follow the painted trim, as in StockingSurface.
                bool authored = _WardrobePart > .5;
                bool paintedLeg = _WardrobePart == 4 && (input.rest.y < .755 || lightMap.a >= .2);
                bool skinAtlas = _WardrobePart == 1 || _WardrobePart == 5;
                // Fitted patches are built exclusively from cloth triangles.
                // Their neutral UV is not an atlas mask for the upper thigh.
                bool pulledCloth = _KnitPull.w > .5 && _HosePressure.z > .5;
                bool legBand = pulledCloth || (authored ? (paintedLeg || (skinAtlas && lightMap.a >= .8)) : isMaterial.y);
                if (_KnitPull.w > 0.5 && !legBand) discard;
                float3 materialColor = isMaterial.x ? _Color2.xyz : _Color.xyz;
                materialColor = isMaterial.y ? _Color3.xyz : materialColor;
                materialColor = isMaterial.z ? _Color4.xyz : materialColor;
                materialColor = isMaterial.w ? _Color5.xyz : materialColor;

                //materialIndex = 1  布料等材质 [0,0.2)
                //isMaterial.x = 皮肤 [0.8,1]
                //isMaterial.y = 丝袜 [0.4,0.6)
                //isMaterial.z =  ？  [0.2,0.4)
                //isMaterial.w = 头发？ [0.6,0.8)
                // return float4((materialIndex == 1.0?1:0).xxx,1);
                //=======================================Material ID=======================================
                mainTexColor *= materialColor;

                bool useEmission = (albedoTex.w > 0.01) && isEmission;
                float alphaValue = useEmission ? albedoTex.w : 0.0;

                //=======================================AO=======================================
                float lightMapOffset = lightMap.y - 0.5;
                float ao = _UseLightMapColorAO != 0.0 ? lightMapOffset : 0.0;
                ao = dot(ao.xx, abs(ao.xx)) + 0.5;
                ao *= vertexColor.x;
                ao = _UseVertexColorAO != 0.0 ? ao : lightMapOffset;
                // return half4(lightMapValue.xxx, 1.0);

                //==================二值化Diffuse==================
                float diffuse = input.normalWS.w;
                bool isLightMapValueLow = ao < 0.05;
                bool isLightMapValueHigh = ao > 0.95;
                float adjustedLightMapValue = (ao + diffuse) * 0.5;
                float diffuseBinarized = isLightMapValueHigh ? 1.0 : adjustedLightMapValue;
                diffuseBinarized = isLightMapValueLow ? 0.0 : diffuseBinarized;
                // return half4(diffuseBinarized.xxx, 1.0);

                bool inDiffuseShadow = diffuseBinarized < _LightArea;
                diffuseBinarized = (_LightArea - diffuseBinarized) / _LightArea;
                // return half4(diffuseBinarized.xxx, 1.0);

                float shadowRampWidth = max(vertexColor.y * 2.0, 0.01) * _ShadowRampWidth;
                float rampWidth = _UseVertexRampWidth != 0.0 ? shadowRampWidth : _ShadowRampWidth;
                float rampValue = diffuseBinarized / rampWidth;
                rampValue = min(rampValue, 1.0);
                rampValue = 1.0 - rampValue;
                // return half4(diffuseBinarized.xxx, 1.0);

                float rampX = inDiffuseShadow ? rampValue : 1;
                bool inDiffuseShadow2 = inDiffuseShadow;

                #ifdef _BACK_FACE
                    rampX = isBackFace ? 0 : rampX;
                    inDiffuseShadow2 = isBackFace ? true : inDiffuseShadow;
                #endif

                float lightIntensity = min(_LightIntensity * 2.0, 1.0);
                // lightIntensity = mhy_AvatarLightDir.w > 0.5 ? lightIntensity : 1.0;

                float3 finalLightColorMain;
                float3 finalSpecular;
                //========================= 区分金属高光和其他高光 ================================
                bool upperLeg = !authored && input.rest.y > .795 && abs(input.rest.w) <= 1.01;
                bool joined = _JoinedSkinTop > 0 && abs(abs(input.rest.w)-1) < .01 &&
                    (legBand || _WardrobePart == 5 || (_WardrobePart == 4 && input.rest.y < .823));
                bool stockingTop = joined && _HoseTop > .75 && input.rest.y <= _HoseTop + .002 &&
                    HoseHemDepth(input.rest,HoseChart(input.rest).x) >= 0;
                bool hosiery = stockingTop || (_JoinedSkinTop == 0 && _HoseTop > 0 &&
                    (_FittedHose > .5 || upperLeg || (legBand && abs(abs(input.rest.w)-1) < .01)));
                half2 fibers = (abs(frac(yarn)-.5)*4-1)*yarnFade;
                half knit = dot(fibers,half2(.68,.46));
                UNITY_BRANCH
                if (hosiery)
                {
                    // The original costume's emission mask can bleed from nearby
                    // accessories. The continuous knit supplies its own highlights.
                    useEmission = false;
                    alphaValue = 0;
                    ShadeHosiery(input,normalizeNormal,V,L,knit,albedoTex,finalLightColorMain,finalSpecular,coverage);
                }
                else if (lightMap.x > 0.9)
                {
                    // MatCap 作为金属高光细节补充
                    float2 matCapUV = normalVS.xy * _MTMapTileScale * 0.5 + 0.5;
                    diffuseBinarized = inDiffuseShadow ? diffuseBinarized : 0.0;

                    half4 mtMapValue = SAMPLE_TEXTURE2D(_MTMap, sampler_MTMap, matCapUV).x * _MTMapBrightness;
                    mtMapValue = saturate(mtMapValue);
                    float3 finalSpecColor = lerp(_MTMapDarkColor, _MTMapLightColor, mtMapValue);
                    finalSpecColor *= mainTexColor;

                    float specular = saturate(pow(NdotH, _MTShininess) * _MTSpecularScale);
                    float3 specularColor;
                    if (_MTSharpLayerOffset < specular)
                    {
                        specularColor = _MTSharpLayerColor;
                    }
                    else
                    {
                        if (_MTUseSpecularRamp != 0.0)
                        {
                            // Both horizontal and vertical specular ramps occur in the atlas sets.
                            float2 rampCoord = _MTSpecularRamp_TexelSize.z > _MTSpecularRamp_TexelSize.w
                                ? float2(specular, .5) : float2(.5, specular);
                            specularColor = SAMPLE_TEXTURE2D(_MTSpecularRamp, sampler_MTSpecularRamp, rampCoord).xyz * lightMap.zzz;
                        }
                        else
                        {
                            specularColor = specular * _MTSpecularColor * lightMap.zzz;
                        }
                    }
                    // 减弱shadow中的高光
                    // finalSpecular = overrideLight.x != 0.0 ? specularColor * _MTSpecularAttenInShadow : specularColor;
                    finalSpecular = lerp(specularColor * _MTSpecularAttenInShadow, specularColor, atten);
                    // return float4(finalSpecular, 1);

                    float3 adjustedShadowColor = lerp(1, _MTShadowMultiColor, diffuseBinarized);
                    float3 finalShadowColor = _UseShadowTransition != 0.0 ? adjustedShadowColor : _MTShadowMultiColor;

                    float3 specularWithShadow = finalSpecColor * finalShadowColor;
                    float3 specularWithMainLight = finalSpecColor * _ES_CharacterMainLightBrightness;
                    float3 finalLightColor = inDiffuseShadow2 ? specularWithShadow : specularWithMainLight;

                    finalLightColorMain = lightIntensity < 1.0 ? lerp(specularWithShadow, finalLightColor, lightIntensity) : finalLightColor;

                    finalSpecular = finalSpecular * _ES_CharacterMainLightBrightness;
                    // return float4(finalLightColorMain, 1);
                }
                else
                {
                    //非金属材质
                    float3 shadowColor1;
                    float materialIndexOffset = materialIndex - 1.0;
                    float shadowCoordOffset = (materialIndexOffset * 0.1) + 0.05;
                    bool useCoolShadowColorOrTex = _UseCoolShadowColorOrTex != 0.0;
                    // 冷色Ramp
                    if (useCoolShadowColorOrTex)
                    {
                        float temp = (materialIndexOffset * 0.1) + 0.55;
                        float coordZ = 1.0 - shadowCoordOffset;
                        float coordW = 1.0 - temp;

                        float3 shadowRampColor1 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(rampX, coordZ));
                        float3 shadowRampColor2 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(rampX, coordW));
                        shadowColor1 = lerp(shadowRampColor2, shadowRampColor1, _ES_CharacterColorTone);
                        // return float4(shadowColor1,1);
                    }
                    else
                    {
                        float coordY = 1.0 - shadowCoordOffset;
                        shadowColor1 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(rampX, coordY));
                    }

                    float3 shadowColor2;
                    if (lightIntensity < 1.0)
                    {
                        if (useCoolShadowColorOrTex)
                        {
                            float4 shadowRampCoord = 0;
                            float shadowCoordTemp = materialIndexOffset * 0.1 + 0.55;
                            shadowRampCoord.yw = float2(1 - shadowCoordOffset, 1 - shadowCoordTemp);
                            float3 shadowRampColor1 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, shadowRampCoord.xy).xyz;
                            float3 shadowRampColor2 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, shadowRampCoord.zw).xyz;
                            shadowColor2 = lerp(shadowRampColor2, shadowRampColor1, _ES_CharacterColorTone);
                        }
                        else
                        {
                            shadowColor2 = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(0, 1 - shadowCoordOffset)).xyz;
                        }
                    }
                    else
                    {
                        shadowColor2 = float3(0.0, 0.0, 0.0);
                    }
                    // return half4(shadowColor2, 1);
                    // 计算阴影颜色
                    float3 mainLightColor = mainTexColor * _ES_CharacterMainLightBrightness;
                    mainLightColor = inDiffuseShadow2 ? mainTexColor * shadowColor1 : mainLightColor;

                    // 调整饱和度
                    float luminance = dot(mainLightColor, float3(0.299, 0.587, 0.114));
                    float3 saturationAdjusted = lerp(mainLightColor, luminance, _UseSaturation);

                    // 计算第二阴影颜色
                    float3 combineColor = mainTexColor * shadowColor2;
                    float3 finalShadowColor = saturationAdjusted - mainTexColor * combineColor;
                    finalShadowColor = (lightIntensity * finalShadowColor + combineColor);

                    finalLightColorMain = lightIntensity < 1.0 ? finalShadowColor : saturationAdjusted;

                    // return float4(finalLightColorMain,1);
                    // 计算高光
                    UNITY_BRANCH
                    if (!authored && isMaterial.y)
                    {
                        ShadeStockings(normalizeNormal,input.sheenAxis,input.surfaceData.zw,L,facingNormal,rampX,lightMap.z,
                                       albedoTex.r,knit,finalLightColorMain,finalSpecular);
                    }
                    else
                    {
                        float shininess = isMaterial.x ? _Shininess2 : (isMaterial.z ? _Shininess4 : _Shininess5);
                        float strength = isMaterial.x ? _SpecMulti2 : (isMaterial.z ? _SpecMulti4 : _SpecMulti5);
                        if (isMaterial.y) { shininess = _Shininess3; strength = _SpecMulti3; }
                        float specular = pow(NdotH, materialIndex == 1.0 ? _Shininess : shininess);
                        strength = materialIndex == 1.0 ? _SpecMulti : strength;
                        float mask = lightMap.x * step(1.0 - lightMap.z, specular);
                        finalSpecular = mask * specular * strength * _SpecularColor * _ES_CharacterMainLightBrightness;
                    }
                }
                if (authored && !hosiery)
                {
                    half skin = (skinAtlas && isMaterial.x) ? 1 : 0;
                    half key, form;
                    finalLightColorMain = ApplyBodyForm(finalLightColorMain, mainTexColor, dot(normalizeNormal,L),
                        facingNormal, skin, _WardrobeFill.rgb, key, form);
                    if (_WardrobePart == 3 || (_WardrobePart == 5 && materialIndex == 1))
                    {
                        half3 strand = SafeNormalize(float3(0,1,0)-normalizeNormal*normalizeNormal.y);
                        half th = dot(strand,H)+.10;
                        half lobe = pow(saturate(1-th*th),22);
                        half sheen = lerp(lobe,smoothstep(.48,.69,lobe),.56)*form*key;
                        finalSpecular = finalSpecular*.80 + half3(.11,.055,.065)*sheen*lightMap.g;
                    }
                    finalSpecular *= lerp(.9,.48,skin);
                }
                float3 texColor = mainTexColor;

                // ========================自发光计算========================
                mainTexColor = mainTexColor * _EmissionColor_MHY.xyz;
                mainTexColor *= _EmissionScaler;
                float3 emissionColor1 = mainTexColor * _EmissionScaler1;
                float3 emissionColor2 = mainTexColor * _EmissionScaler2;
                float3 emissionColor3 = mainTexColor * _EmissionScaler3;
                float3 emissionColor4 = mainTexColor * _EmissionScaler4;
                float3 emissionColor5 = mainTexColor * _EmissionScaler5;
                mainTexColor = (isMaterial.w) ? emissionColor5 : mainTexColor;
                mainTexColor = (isMaterial.z) ? emissionColor4 : mainTexColor;
                mainTexColor = (isMaterial.y) ? emissionColor3 : mainTexColor;
                mainTexColor = (isMaterial.x) ? emissionColor2 : mainTexColor;
                mainTexColor = materialIndex == 1.0 ? emissionColor1 : mainTexColor;

                // return half4(mainTexColor, 1);
                if (!hosiery) finalSpecular *= min(lightIntensity,1.0);

                //混合光照
                if (!hosiery)
                    finalLightColorMain = ShapeDaylightDiffuse(finalLightColorMain, albedoTex.rgb, diffuse, _ES_CharacterColorTone * _WardrobeFill.a);
                float3 finalLightColor = finalLightColorMain + finalSpecular;
                mainTexColor = lerp(finalLightColor, mainTexColor, alphaValue);
                mainTexColor = useEmission ? mainTexColor : finalLightColor;

                // 受击效果
                float hitColorFactor = pow(max(facingNormal, 0.0001), _HitColorFresnelPower);
                float3 hitColor = max(_ElementRimColor.xyz, _HitColor.xyz) * hitColorFactor * _HitColorScaler + mainTexColor;

                // 环境光和点光
                float3 ambientLight = ApplyBodyAmbient(hitColor);

                // 最终光照颜色
                float emissionStrength = lerp(alphaValue, 1.0, _EmissionStrengthLerp);
                finalLightColor = lerp(ambientLight, hitColor, emissionStrength);
                mainTexColor = emissionStrength > 0.01 ? finalLightColor : ambientLight;

                //FastTonemap?
                float maxColor = Max3(mainTexColor.r, mainTexColor.g, mainTexColor.b);
                float4 finalColor = float4(mainTexColor / maxColor, maxColor);
                finalColor = (maxColor > 1.0) ? finalColor : float4(mainTexColor, 1);

                //?
                float emissionValue = lerp(min(finalColor.w, 1.1), finalColor.w, emissionStrength);
                emissionValue = sqrt(clamp(emissionValue * 0.05, 0.0, 1.0));

                //=================================================

                float3 attenColor = lerp(0, finalColor.xyz, atten);

                emissionValue = emissionValue * emissionValue * 20.0;
                finalColor.xyz = attenColor * emissionValue;

                //=====================边缘光============================
                float2 screenUV = input.positionCS.xy / _ScaledScreenParams.xy;
                #ifdef _RIM_LIGHT
                float3 rimColor;
                if (hosiery)
                {
                    half edge = 1-smoothstep(.02,.34,abs(facingNormal));
                    rimColor = _ES_AvatarFrontRimColor.rgb * _ES_AvatarFrontRimIntensity * _RimIntensity * edge * .12;
                }
                else
                    rimColor = ApplyRimLight(attenColor, screenUV, V, N, NdotV, input.positionCS.z, atten);
                finalColor.xyz += rimColor;
                #endif
                if (_SandalFocus.w > 0 && abs(input.rest.w) < .01)
                {
                    float3 d = input.positionWS - _SandalFocus.xyz;
                    finalColor.rgb += half3(.18,.089,.056)*saturate(1-dot(d,d)*80*_SandalFocus.w);
                }

                // The exposed band above the separate stocking belongs to the leg.
                // Match its boundary response, then return to the painted atlas
                // before reaching the trim. Keep the original costume material IDs.
                if (joined && !hosiery && input.rest.y < _JoinedSkinTop)
                {
                    half3 baseSkin = lerp(half3(1,.83,.745),half3(.98,.47,.411),.04);
                    half3 thigh = ShadeYaeSkin(baseSkin,.71,.12,0,1,_WardrobeRain,light,normalizeNormal,V,
                        dot(normalizeNormal,L),saturate(facingNormal),saturate(dot(normalizeNormal,H)),input.positionCS);
                    half fade = smoothstep(_JoinedSkinTop-.039,_JoinedSkinTop,input.rest.y);
                    half exposure = (.58 + .42 * saturate(dot(normalizeNormal,L))) * light.shadowAttenuation * _ES_CharacterMainLightBrightness;
                    thigh = RainOnLeg(thigh,input.rest,normalizeNormal,H,exposure);
                    finalColor.rgb = lerp(thigh,finalColor.rgb,fade);
                }

                // Material 2 is also used by hair and costume trim. Restrict
                // rain to the matte skin band of the authored body atlases.
                UNITY_BRANCH if (_WardrobeRain > 0)
                {
                    half mask = (isMaterial.x && !hosiery && !joined && _WardrobePart != 3) ? 1 : 0;
                    mask *= smoothstep(.81,.95,lightMap.a) * (1 - smoothstep(.06,.25,lightMap.r));
                    mask *= smoothstep(.40,.70,albedoTex.r) * smoothstep(.0,.055,albedoTex.r-albedoTex.b);
                    half exposure = (.58 + .42 * saturate(dot(normalizeNormal,L))) * atten * _ES_CharacterMainLightBrightness;
                    half2 water = RainOnAtlas(uv,input.positionWS,normalizeNormal,H,exposure,mask,false);
                    finalColor.rgb = WetSkin(finalColor.rgb,water);
                }

                // The inset lining renders the reverse side of each skirt panel.
                if (input.rest.w > 1.5 && facing < 0)
                    discard;
                if (_KnitPull.w > .5 && _Hose.x == 5) clip(coverage-.015);
                return float4(finalColor.rgb, coverage);
            }
            ENDHLSL
        }

        Pass
        {
            Tags
            {
                "LightMode" = "ToonOutlineLit"
            }
            Offset [_OffsetFactor], 0

            Cull Front
            ZTest Less

            HLSLPROGRAM
            #pragma shader_feature _TOON_HAIR
            #pragma shader_feature _TOON_HORN
            #pragma shader_feature _USE_MATERIAL_VALUES_LUT

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float4 _OutlineColor2;
                float4 _OutlineColor3;
                float4 _OutlineColor4;
                float4 _OutlineColor5;
                float4 _Color;
                float3 _Color2;
                float _UseMaterial2;
                float3 _Color3;
                float _UseMaterial3;
                float3 _Color4;
                float _UseMaterial4;
                float3 _Color5;
                float _UseMaterial5;
                float3 _OutlineWidthAdjustZs;
                float _OutlineCorrectionWidth;
                float3 _OutlineWidthAdjustScales;
                float _OutlineType;
                float _OutlineWidth;
                float _MaxOutlineZOffset;
                float _JoinedSkinTop;
                float _Scale;
                float _MainTexAlphaUse;
                float _MainTexAlphaCutoff;
            CBUFFER_END

            float _ES_CharacterAmbientLightOn;
            float _ES_CharacterAmbientBrightness;
            float3 _ES_CharacterMainLightColor;
            float3 _ES_CharacterAmbientLightColor;
            float _ES_CharacterMainLightRatio;
            float _ES_CharacterAmbientLightRatio;
            float _ES_CharacterPointLightWholeIntensity;
            float4 mhy_CharacterPointLightColor;

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            TEXTURE2D(_LightMapTex);
            SAMPLER(sampler_LightMapTex);

            #pragma vertex BodyOutlineVertex
            #pragma fragment BodyOutlineFragment

            #include "Assets/Shaders/Libs/ToonOutlineCore.hlsl"
            half4 BodyOutlineFragment(Varyings input, float4 coord : TEXCOORD7) : SV_Target
            {
                ClipFittedHose(coord);
                return ToonOutlineFragment(input);
            }
            Varyings BodyOutlineVertex(Attributes input, float4 rest : TEXCOORD2, float2 relief : TEXCOORD3, float4 ids : TEXCOORD4, float4 weights : TEXCOORD5, out float4 coord : TEXCOORD7)
            {
                coord=rest;
                input.positionOS.xyz += KnitRecovery(relief, rest, ids, weights).xyz + HoseHemDisplacement(rest,input.normalOS.xyz);
                if ((_JoinedSkinTop > 0 || _FittedHose > .5) && abs(abs(rest.w)-1) < .01 && abs(rest.y-.75) < .06)
                    input.color.w *= LegOutlineScale(input);
                Varyings output = ToonOutlineVertex(input);
                if (rest.w > 1.5)
                {
                    #if UNITY_REVERSED_Z
                    output.positionCS.z -= 0.008 * output.positionCS.w;
                    #else
                    output.positionCS.z += 0.008 * output.positionCS.w;
                    #endif
                }
                return output;
            }
            ENDHLSL
        }


        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            // -------------------------------------
            // Render State Commands
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            // -------------------------------------
            // Shader Stages
            #pragma vertex KnitVertex
            #pragma fragment KnitFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Universal Pipeline keywords

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            // This is used during shadow map generation to differentiate between directional and punctual light shadows, as they use different formulas to apply Normal Bias
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            // -------------------------------------
            // Includes
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            Varyings KnitVertex(Attributes input, float4 rest : TEXCOORD2, float2 relief : TEXCOORD3, float4 ids : TEXCOORD4, float4 weights : TEXCOORD5, out float4 coord : TEXCOORD7)
            {
                coord = rest;
                input.positionOS.xyz += KnitRecovery(relief, rest, ids, weights).xyz + HoseHemDisplacement(rest,input.normalOS.xyz);
                return ShadowPassVertex(input);
            }
            half4 KnitFragment(Varyings input, float4 coord : TEXCOORD7) : SV_Target
            {
                ClipLiftedKnit(coord);
                return ShadowPassFragment(input);
            }
            ENDHLSL
        }



        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            // -------------------------------------
            // Render State Commands
            ZWrite On
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            // -------------------------------------
            // Shader Stages
            #pragma vertex KnitVertex
            #pragma fragment KnitFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Includes
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            Varyings KnitVertex(Attributes input, float3 hemNormal : NORMAL, float4 rest : TEXCOORD2, float2 relief : TEXCOORD3, float4 ids : TEXCOORD4, float4 weights : TEXCOORD5, out float4 coord : TEXCOORD7)
            {
                coord = rest;
                input.position.xyz += KnitRecovery(relief, rest, ids, weights).xyz + HoseHemDisplacement(rest,hemNormal);
                return DepthOnlyVertex(input);
            }
            half4 KnitFragment(Varyings input, float4 coord : TEXCOORD7) : SV_Target
            {
                ClipLiftedKnit(coord);
                return DepthOnlyFragment(input);
            }
            ENDHLSL
        }

        // This pass is used when drawing to a _CameraNormalsTexture texture
        Pass
        {
            Name "DepthNormals"
            Tags
            {
                "LightMode" = "DepthNormals"
            }

            // -------------------------------------
            // Render State Commands
            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            // -------------------------------------
            // Shader Stages
            #pragma vertex KnitVertex
            #pragma fragment KnitFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _PARALLAXMAP
            #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE


            // -------------------------------------
            // Includes
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            Varyings KnitVertex(Attributes input, float4 rest : TEXCOORD2, float2 relief : TEXCOORD3, float4 ids : TEXCOORD4, float4 weights : TEXCOORD5, out float4 coord : TEXCOORD7)
            {
                coord = rest;
                input.positionOS.xyz += KnitRecovery(relief, rest, ids, weights).xyz + HoseHemDisplacement(rest,input.normal);
                return DepthNormalsVertex(input);
            }
            half4 KnitFragment(Varyings input, float4 coord : TEXCOORD7) : SV_Target
            {
                ClipLiftedKnit(coord);
                return DepthNormalsFragment(input);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "LcLShaderEditor.LcLShaderGUI"
}
