#ifndef LCL_YAE_SKIN_INCLUDED
#define LCL_YAE_SKIN_INCLUDED

// Shared by the original skin below the shorts and the replacement legs.
half3 ShadeYaeSkin(half3 albedo, half occlusion, half thin, half nail, half scatter, half rain,
                   Light light, half3 N, half3 V, half nl, half nv, half nh, float4 positionCS)
{
    half day = saturate(_ES_CharacterColorTone);
    // ToonBody material 2 (skin). Neutral painted AO is .5. The
    // recessed webbing and sole enter the shadow band first.
    half wrapped = .5 + .5 * nl;
    half band = .5 * (.5 + wrapped) - _LightArea - .43 * (1 - occlusion);
    half x = saturate(1 + band / max(.001, _LightArea * _ShadowRampWidth));
    half3 warm = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(x,.85)).rgb;
    half3 cool = SAMPLE_TEXTURE2D(_PackedShadowRampTex, sampler_PackedShadowRampTex, float2(x,.35)).rgb;
    half aa = clamp(fwidth(band) * .7, .003, .025);
    half3 lightTint = lerp(lerp(cool,warm,day), _ES_CharacterMainLightBrightness, smoothstep(-aa,aa,band));
    half key, form;
    half3 color = ApplyBodyForm(albedo * lightTint, albedo, nl, nv, 1, 0, key, form);
    color = ShapeDaylightDiffuse(color, albedo, wrapped, day);

    // Confine scattering to the shadow boundary and thin, backlit
    // skin. There is no separate Fresnel highlight on the leg.
    half wrap = 1 - smoothstep(.0, .024 + .022 * thin, abs(band + .018));
    half back = saturate(-dot(V,light.direction));
    half transmit = thin * back * back * (1-form) * (1-key);
    color += half3(.167,.037,.019) * scatter * (1-nail)
        * (wrap * (.35 + .65*thin) + transmit);
    color += key * smoothstep(.955,.986,nh) * (.104 * nail + .052 * rain);
    color = ApplyBodyAmbient(color * occlusion);
    half peak = max(1, Max3(color.r,color.g,color.b));
    half3 shaded = (color / peak) * light.shadowAttenuation;
    float2 uv = positionCS.xy / _ScaledScreenParams.xy;
    return shaded * min(peak,1.1) + ApplyRimLight(shaded, uv, V, N, nv, positionCS.z, light.shadowAttenuation);
}
#endif
