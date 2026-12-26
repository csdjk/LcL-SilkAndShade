#ifndef LCL_STARRAIL_SHARED_LOOK_INCLUDED
#define LCL_STARRAIL_SHARED_LOOK_INCLUDED

// Star Rail-only adaptation to the existing viewer lighting contract.
// The Genshin CharacterLight component already publishes these uniforms.
// Reading them does not change its state, scene lighting or post processing.
float3 _ES_CharacterMainLightColor;
float _ES_CharacterMainLightBrightness;
float3 _ES_CharacterAmbientLightColor;
float _ES_CharacterAmbientBrightness;
float _ES_CharacterAmbientLightOn;

float SRLookBlend()
{
    return saturate(_SRLook.x);
}

float SRSceneKey(float ndl)
{
    return smoothstep(-0.45, 0.72, ndl);
}

// Narrow the main terminator while keeping subpixel strands stable.
// The outline and translucent textile retain their continuous light response.
float SRBodyKey(float ndl, float fabric)
{
    float width = clamp(0.65 * fwidth(ndl), 0.105, 0.22);
    float band = smoothstep(0.045 - width, 0.045 + width, ndl);
    return lerp(band, SRSceneKey(ndl), lerp(0.24, 1.0, saturate(fabric)));
}

float3 SRSceneLight(float3 engineLight, float key)
{
    // Normalize the captured game exposure to the shared viewer's light rig.
    // Keep the source albedo hue while following warm/cool scene presets.
    float brightness = clamp(_ES_CharacterMainLightBrightness, 0.2, 2.0);
    float3 keyTint = lerp(1.0, saturate(_ES_CharacterMainLightColor), 0.30);
    float ambient = lerp(1.0, clamp(_ES_CharacterAmbientBrightness, 0.25, 1.5),
                         saturate(_ES_CharacterAmbientLightOn));
    float3 ambientTint = lerp(1.0, saturate(_ES_CharacterAmbientLightColor),
                             0.16 * saturate(_ES_CharacterAmbientLightOn));
    // The authored ramp already distinguishes light and shadow. Match the
    // stage fill at the dark end so it is not attenuated a second time.
    return engineLight * lerp(ambientTint * ambient,
                              keyTint * brightness, 0.24 + 0.76 * key);
}

float3 SRDiffuseShape(float key, float ndv, float ao, float skin, float hair, float fabric)
{
    // Work on the existing ramp. Keep contact shadows in seams while
    // letting the sky side of the form carry coloured bounce.
    float facing = smoothstep(.04,.94,saturate(ndv));
    float cavity = lerp(.92,1.0,saturate(ao*2.4));
    float3 shade = lerp(float3(.79,.81,1.02),float3(.96,.78,.76),skin);
    shade = lerp(shade,float3(.68,.76,1.02),hair);
    float3 lit = lerp(float3(1,.995,1.02),float3(1,.99,.98),skin);
    lit = lerp(lit,float3(.92,.96,1.02),hair);
    float3 shape = lerp(shade,lit,key);
    float shadow = 1.0 - key;
    shape += float3(.064,.019,.009) * skin * (4.0 * key * shadow);
    shape += (.05 + .04*hair) * facing * shadow;
    float3 edge = lerp(float3(.89,.90,.99),float3(.97,.84,.80),skin);
    edge = lerp(edge,float3(.63,.71,.91),hair);
    shape *= lerp(edge,1.0,facing) * lerp(cavity,1.0,skin*.65);
    return lerp(1.0,shape,saturate(_SRLookDetail.x) * SRLookBlend());
}

float3 SRHairSheen(float3 albedo, float3 n, float3 h, float3 strandAxis,
                  float ndv, float key)
{
    // The imported tangent stores a smoothed outline normal, not a real strand
    // tangent. Project the character's up direction onto the tangent plane.
    float3 strand = strandAxis - n * dot(strandAxis,n);
    float strandLen = dot(strand,strand);
    strand = strandLen > 0.0001 ? strand * rsqrt(max(strandLen,0.0001)) :
             SafeNormalize(cross(n,float3(0.0,0.0,1.0)));
    float th = dot(strand,h) - .045;
    float lobe = pow(saturate(1.0 - th*th),32.0);
    float band = lerp(lobe,smoothstep(.44,.72,lobe),.56);
    float shifted = th + .22;
    float secondary = pow(saturate(1.0 - shifted*shifted),42.0);
    float silver = smoothstep(.36,.74,albedo.g);
    float3 tint = lerp(float3(.64,.48,1), float3(.61,.85,1), silver);
    float front = smoothstep(.03,.52,ndv);
    float alignment = smoothstep(.08,.9,dot(n,h));
    float reflection = (band*.134 + secondary*.052) * front *
                       (.23+.77*alignment) * (.31+.69*key);
    // Broad sky reflection along the silhouette, including the unlit side.
    #if defined(_RIM_LIGHT)
        float edge = 1.0 - saturate(ndv);
        reflection += edge*edge*(.040+.040*(1-key))*saturate(_SRLookDetail.y);
    #endif
    return tint * reflection * max(0,_SRLookDetail.w) * SRLookBlend();
}

float SRSkinColorMask(float3 albedo)
{
    // Source skin band 0 is confirmed by the body light maps. Within that
    // band retain only warm skin-like albedo, excluding neutral white cloth,
    // eyes, dark makeup and metal. Use continuous weights across texel edges.
    float warm = smoothstep(0.005,0.065,albedo.r-albedo.b) *
                 smoothstep(-0.005,0.035,albedo.r-albedo.g);
    return warm * smoothstep(0.20,0.55,albedo.r);
}

float3 SRLookFinish(float3 color, float skin, float key)
{
    float3 c = max(color,0.0) * max(_SRLook.y,.01);
    float luma = dot(c,float3(.2126,.7152,.0722));
    // A continuous gain on dark thread and leather. Zero remains zero and
    // the specular peak keeps its original hue, even on saturated blue.
    float toe = .046 / (.048 + luma);
    float3 textile = max(0,lerp(luma.xxx,c,1.10)) * (1.0 + toe);
    float3 complexion = c * lerp(float3(1.04,.82,.80),float3(1.02,.91,.86),key);
    c = lerp(textile,complexion,saturate(skin));

    // Reserve the top fifth for specular and emission. The curve and
    // its slope join continuously, with a finite ceiling of 1 in linear RGB.
    float peak = max(c.r,max(c.g,c.b));
    float excess = max(peak-.80,0.0);
    float shoulder = min(peak,.80) + excess / (1.0 + 5.0*excess);
    return lerp(color,c * (shoulder / max(peak,.0001)),SRLookBlend());
}

float3 SROutlineTint(float3 source, float3 baseColor, float ndl)
{
    // A tinted ink rather than pure black, retaining material boundaries.
    // The source maps are linear here; limit bright outlines on white hair.
    float3 ink = clamp(baseColor * 0.15 + float3(0.016,0.020,0.035),
                       float3(0.022,0.026,0.039), float3(0.24,0.25,0.30));
    float3 authored = clamp(source, 0.0, 0.35);
    float3 color = lerp(authored, ink, saturate(_SRLookDetail.z));
    return max(color, float3(0.018,0.022,0.032)) *
           lerp(0.86,1.09,SRSceneKey(ndl));
}

#endif
