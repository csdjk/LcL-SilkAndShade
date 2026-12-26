#ifndef LCL_WARDROBE_RAIN_INCLUDED
#define LCL_WARDROBE_RAIN_INCLUDED
#include "Assets/Shaders/Libs/LegChart.hlsl"

float _WardrobeRain;
// Density bias, radius scale, playback rate and phase offset.
float4 _RainDrops;
// Trail length, moisture and reflected light, relative to the default.
float4 _RainSurface;

float3 RainSeed(float2 cell)
{
    float3 p = frac(cell.xyx * float3(.1031, .1030, .0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.xxy + p.yzz) * p.zyx);
}

// Small beads stay pinned to the leg while the larger drops slide past.
half2 PinnedBeads(float2 grid, float pixel, float2 key)
{
    float3 seed = RainSeed(floor(grid));
    float2 q = frac(grid) - .5 - (seed.yz - .5) * .68;
    float radius = lerp(.042, .121, seed.x * seed.x) * _RainDrops.y;
    float aa = max(.001, pixel * .52);
    float fade = (1 - smoothstep(.05, .24, pixel)) *
                 smoothstep(.23, .62, frac(seed.x * 13.37 + seed.y * 5.7) + _RainDrops.x);
    float d = length(q);
    float body = 1 - smoothstep(radius - aa, radius + aa, d);
    float2 glint = q - radius * key;
    float shine = 1 - smoothstep(.12 * radius, .39 * radius + aa, length(glint));
    shine *= saturate(radius / aa);
    float crescent = smoothstep(.40 * radius, .81 * radius, d) * saturate(-q.y / radius);
    return half2(body, shine + .55 * crescent * body) * fade;
}

// Keep absorption in the yarn separate from the light returned by free water.
struct KnitRain
{
    half moisture;
    half film;
    half shadow;
    half reflection;
};

// Reflection and caustic of a spherical cap. Both charts use a frame
// whose positive Y points uphill, regardless of how the atlas is rotated.
half CapHighlight(float2 cap, half slip, half3 halfTS, half detail)
{
    float2 slope = cap * float2(.92, .90 - .18 * slip);
    half3 dropNormal = half3(slope, sqrt(saturate(1 - dot(slope, slope))));
    half2 skyOffset = dropNormal.xy - half2(.28 * halfTS.x - .18, .43);
    half sky = saturate(1 - dot(skyOffset * skyOffset, half2(8, 24)));
    half sparkle = exp2((saturate(dot(dropNormal, halfTS)) - 1) * (22 + 50 * detail));
    half focus = saturate(1 - 3.6 * abs(cap.y + .62 + .11 * halfTS.y - .48 * cap.x * cap.x)
                           - 1.22 * abs(cap.x + .24 * halfTS.x));
    return (.44 + .74 * detail) * sparkle + .66 * focus + .76 * sky * sky;
}

// The hosiery chart wraps once around the leg. Height is in metres.
// halfTS is the light/view half-vector in the across, along and normal frame.
KnitRain RainOnKnit(float2 chart, float leg, float2 footprint, half3 halfTS)
{
    float u = frac(chart.x + (leg < 0 ? .371 : .817));
    float lane = u * 10;
    float column = floor(lane);
    float h = chart.y * 3.6 + frac(column * .618 + leg * .24);
    float3 seed = RainSeed(float2(column + leg * 17, floor(h)));
    float phase = frac((_Time.y * _RainDrops.z + _RainDrops.w) * (.198 + seed.z * .144) + seed.y);
    float gather = smoothstep(.01, .24, phase);
    float travel = saturate((phase - .17 - .08 * seed.x) * 1.68);
    // Surface tension briefly pins some drops to a course of yarn.
    float hold = .28 + .26 * seed.y;
    float slip = travel + seed.x * .105 * (smoothstep(hold + .09, hold + .24, travel)
                                         - smoothstep(hold - .08, hold + .09, travel));
    float slide = slip * slip * (1.42 - .42 * slip);
    float start = .88 - .09 * seed.y;
    float head = start - slide * (.62 + .12 * seed.z);
    float y = frac(h);
    float laneWidth = lerp(.026, .046, smoothstep(.12, .70, chart.y));
    float centre = .50 + .43 * (seed.x - .5) + .055 * sin(15*y + 21*seed.y)
                 + .027 * sin(36*y + 17*seed.z);
    float x = (frac(lane) - centre) * laneWidth;
    float dy = (y - head) / 3.6;
    float aa = max(.0001, max(footprint.x * laneWidth * 10, footprint.y) * .55);
    float visible = (1 - smoothstep(.0035, .010, aa)) * smoothstep(.08, .29, seed.x + _RainDrops.x);
    float merged = smoothstep(.033, .063, start - head);
    float radius = (.0031 + .0020 * seed.z) * (.42 + .52 * gather + .15 * merged) * _RainDrops.y;
    float2 p = float2(x * (1 + (.15 + .54 * slip) * saturate(dy / radius)),
                      dy / (1.04 + .73 * slip));
    // A small pinned bead merges into the descending head before it accelerates.
    float d = length(p) - radius;
    float2 pinned = float2(x, (y - start + .057) / 3.6);
    float pinRadius = .0021 * _RainDrops.y;
    float pin = length(pinned) - pinRadius;
    float join = saturate(1 - abs(d - pin) / .003);
    float unionD = min(d, pin) - .00075 * join * join;
    float edge = lerp(unionD, d, smoothstep(.053, .074, start - head));
    half body = (1 - smoothstep(-aa, aa, edge)) * gather * (1 - smoothstep(.78, .89, phase));
    // A spherical cap bends the highlight with the key light. Flatten the
    // slope along the length of a moving drop and filter subpixel glints.
    float2 cap = lerp(p / radius, pinned / pinRadius, smoothstep(-.001, .001, d - pin) * (1 - merged));
    half detail = saturate(radius / (aa * 2.4));
    half rimMask = smoothstep(-.42 * radius, -.04 * radius, edge);
    half shine = body * CapHighlight(cap, slip, halfTS, detail);

    // Water breaks up behind the moving head. The wider damp mark outlives
    // the small glints, and fades from its oldest end first.
    float age = saturate(dy * 5 / max(.01, _RainSurface.x));
    float breaks = sin(65*y + 18*seed.x + 2*sin(29*y + 6*seed.z));
    float width = lerp(.00195, .00045, age) * (1 + .29 * breaks) * _RainDrops.y;
    float reach = max(0, _RainSurface.x - 1) * .085;
    float trail = smoothstep(0, .008, dy) * smoothstep(0, .05, start + reach - y)
                * smoothstep(0, .025, _RainSurface.x * .235 - dy)
                * (1 - smoothstep(.65, 1, phase + .21 * age));
    half path = trail * (1 - smoothstep(width*.4, width + aa, abs(x)));
    half ridge = path * smoothstep(-.52, .72, breaks) * (1 - age) * detail;
    half wick = trail * (1 - smoothstep(width, width * 3.6 + aa, abs(x)));
    half2 mist = PinnedBeads(float2(u * 25, chart.y * 66 + leg), aa * 150,
                             clamp(.55 * halfTS.xy, -.46, .46));

    // Periodic in U, so the mottling meets at the back seam. Only the
    // wettest pockets hold enough surface water for a separate reflection.
    float angle = u * 6.2831853;
    half ripple = sin(chart.y*47 + angle) * sin(chart.y*19 - angle*3);
    half pool = sin(angle*4 + chart.y*13 + .84*ripple) * sin(angle*2 - chart.y*23);
    half soak = smoothstep(-.72, .86, pool + .31*ripple);
    KnitRain rain;
    rain.moisture = saturate(.30 + .60 * soak + visible * .40 * wick) * _RainSurface.y;
    rain.film = saturate(smoothstep(.66, 1, soak) * .66 + visible * path) * _RainSurface.y;
    rain.shadow = visible * (body * (.045 + .22 * rimMask + .19 * saturate(cap.y)) + .045 * path)
                + .08 * mist.x;
    rain.reflection = (visible * (shine + .19 * ridge * (1 - body)) + .39 * mist.y) * _RainSurface.z;
    return rain;
}

// A clear film on skin has a tight moving highlight and a translucent centre.
// The dyed yarn's broad darkening and diffuse wick marks stay in ShadeHosiery.
half2 SkinWater(half amount, half shadow, half reflection, half film, half nh, half light)
{
    half gloss = film * (.014 + .095 * smoothstep(.89,.995,nh));
    // The caller supplies the exposure of its own lighting rig.
    half shine = (reflection * 1.22 + gloss) * light;
    return amount * half2(1.14 * shadow,shine);
}

half3 WetSkin(half3 color, half2 water)
{
    return color * (1 - water.x) + half3(.98,.995,1) * water.y;
}

// Arms, torso and face have separate, sometimes mirrored UV islands. Pin
// the seeds to the paint and project gravity into each island for the run.
half2 AtlasBeads(float2 grid, float2 uphill, float aa, half3 N, half3 H,
                 half light, half mask, bool face)
{
    float slopeSq = dot(uphill,uphill);
    uphill = slopeSq > 1e-18 ? uphill * rsqrt(max(1e-18,slopeSq)) : float2(0,1);
    float2 across = float2(uphill.y,-uphill.x);
    half3 tangent = SafeNormalize(cross(float3(0,1,0),N));
    half nh = saturate(dot(N,H));
    half3 halfTS = half3(dot(H,tangent),dot(H,cross(N,tangent)),nh);
    float3 seed = RainSeed(floor(grid) + float2(13,53));
    float phase = frac((_Time.y * _RainDrops.z + _RainDrops.w) * (.17 + .11 * seed.y) + seed.z);
    float slide = smoothstep(.25,.86,phase) * saturate(1 - abs(N.y));
    float travel = face ? .20 : .54;
    float2 q = frac(grid) - .5 - (seed.yz - .5) * .21;
    float2 p = float2(dot(q,across),dot(q,uphill) + (slide - .5) * travel);
    float radius = (.037 + .044 * seed.y) * _RainDrops.y * (face ? .63 : 1);
    float2 cap = p / float2(radius,radius * (1 + .32 * slide));
    float edge = (length(cap) - 1) * radius;
    half visible = smoothstep(.33,.64,seed.x + _RainDrops.x - (face ? .24 : 0))
                 * smoothstep(.02,.24,phase) * (1 - smoothstep(.81,.99,phase));
    half body = visible * (1 - smoothstep(-aa,aa,edge));
    half detail = saturate(radius / (aa * 2.4));
    half shine = body * CapHighlight(cap,slide,halfTS,detail);
    half shadow = body * (.025 + .29 * smoothstep(-.46 * radius,0,edge) + .10 * saturate(cap.y));
    float trail = min(slide * travel, .28 * _RainSurface.x);
    half film = visible * smoothstep(0,.04,p.y) * (1 - smoothstep(0,max(.001,trail),p.y))
              * (1 - smoothstep(.006,.019 + aa,abs(p.x)));
    half2 mist = PinnedBeads(grid * 3.1, aa * 6.2, clamp(.55 * halfTS.xy,-.46,.46));
    mask *= (1 - smoothstep(.045,.13,aa)) * (face ? .59 : 1);
    return SkinWater(mask,shadow + .135 * mist.x,(shine + .49 * mist.y) * _RainSurface.z,
                     film * _RainSurface.y,nh,light);
}

half2 RainOnAtlas(float2 uv, float3 positionWS, half3 N, half3 H, half light, half mask, bool face)
{
    half2 water = 0;
    float2 grid = uv * (face ? 8.0 : 24.0);
    float2 dx = ddx(grid), dy = ddy(grid);
    float heightX = ddx(positionWS.y), heightY = ddy(positionWS.y);
    float det = dx.x * dy.y - dx.y * dy.x;
    float aa = max(.0001, .5 * max(length(dx),length(dy)));
    UNITY_BRANCH if (mask > 0 && aa < .13 && abs(det) >= 1e-10)
    {
        float2 uphill = float2(dy.y * heightX - dx.y * heightY, dx.x * heightY - dy.x * heightX) * sign(det);
        water = AtlasBeads(grid,uphill,aa,N,H,light,mask,face);
    }
    return water;
}

// Same droplets and clock as the stocking. Skin reflects the film without
// the dye absorption of a wet weave. Wrap the footprint at the back seam.
half3 RainOnLeg(half3 color, float4 rest, half3 N, half3 H, half light)
{
    UNITY_BRANCH if (_WardrobeRain > 0 && rest.y > .032)
    {
        float2 chart = HoseChart(rest);
        float2 dx = ddx(chart), dy = ddy(chart);
        dx.x -= round(dx.x);
        dy.x -= round(dy.x);
        half3 across = SafeNormalize(cross(float3(0,1,0), N));
        half nh = saturate(dot(N,H));
        KnitRain rain = RainOnKnit(chart, sign(rest.w), max(abs(dx),abs(dy)),
                                  half3(dot(H,across),dot(H,cross(N,across)),nh));
        half wet = smoothstep(.032,.10,rest.y);
        color = WetSkin(color,SkinWater(wet,rain.shadow,rain.reflection,rain.film,nh,light));
    }
    return color;
}

#endif
