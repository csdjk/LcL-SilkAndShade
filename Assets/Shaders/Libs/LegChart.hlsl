#ifndef LCL_LEG_CHART_INCLUDED
#define LCL_LEG_CHART_INCLUDED
// One turn around the leg, then distance along the leg in bind space.
float2 HoseChart(float4 rest)
{
    float2 radial = rest.xz - float2(sign(rest.w) * (.031 + .047 * rest.y), -.013 + .05 * rest.y);
    return float2(atan2(radial.x,radial.y)*.159154943+.5, rest.y);
}
#endif
