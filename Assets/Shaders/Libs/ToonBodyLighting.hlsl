#ifndef LCL_TOON_BODY_LIGHTING_INCLUDED
#define LCL_TOON_BODY_LIGHTING_INCLUDED

float4 mhy_CharacterPointLightColor;
float3 _ES_CharacterAmbientLightColor;
float _ES_CharacterAmbientBrightness;
float3 _ES_CharacterMainLightColor;
float _ES_CharacterAmbientLightOn;
float _ES_CharacterAmbientLightRatio;
float _ES_CharacterColorTone;
float _ES_CharacterMainLightBrightness;
float _ES_CharacterMainLightRatio;
float _ES_CharacterPointLightWholeIntensity;

// The same short transition sits over the painted ramp on the body and legs.
float3 ApplyBodyForm(float3 diffuse, float3 albedo, float nl, float facing, half skin,
                     float3 fill, out half key, out half form)
{
    float width = clamp(.65 * fwidth(nl), .115, .22);
    key = smoothstep(.175-width, .175+width, nl);
    form = smoothstep(.04, .94, abs(facing));
    half3 shade = lerp(half3(.70,.73,.88), half3(.91,.73,.68), skin);
    diffuse *= lerp(shade, 1, .80*key + .20*form);
    diffuse += albedo * half3(.085,.04,.032) * skin * (1-key);
    half edgeFill = (1-form) * (1-skin);
    return diffuse + fill * ((1-saturate(albedo.b*2)) * (1-.46*key) + edgeFill);
}

float3 ApplyBodyAmbient(float3 color)
{
    float3 ambient = color * _ES_CharacterAmbientBrightness;
    float3 pointLight = _ES_CharacterPointLightWholeIntensity * mhy_CharacterPointLightColor.xyz;
    float3 mainLight = saturate(_ES_CharacterMainLightColor.xyz);
    ambient *= (mainLight * (1.0 - mhy_CharacterPointLightColor.w) + pointLight) * _ES_CharacterMainLightRatio + 1.0;
    float3 fill = _ES_CharacterAmbientLightColor.xyz * _ES_CharacterAmbientLightRatio;
    return _ES_CharacterAmbientLightOn != 0.0 ? fill * saturate(ambient * 10.0) + ambient : color;
}
#endif
