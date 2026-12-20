#ifndef LCL_WARDROBE_RAIN_INCLUDED
#define LCL_WARDROBE_RAIN_INCLUDED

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
    float2 slope = cap * float2(.92, .90 - .18 * slip);
    half3 dropNormal = half3(slope, sqrt(saturate(1 - dot(slope, slope))));
    // The sky gives a short curved catchlight even when the key lies
    // beyond the sides of the cap. Leave the centre optically clear.
    half2 skyOffset = dropNormal.xy - half2(.28 * halfTS.x - .18, .43);
    half sky = saturate(1 - dot(skyOffset * skyOffset, half2(8, 24)));
    half detail = saturate(radius / (aa * 2.4));
    half sparkle = exp2((saturate(dot(dropNormal, halfTS)) - 1) * (22 + 50 * detail));
    half rimMask = smoothstep(-.42 * radius, -.04 * radius, edge);
    half focus = saturate(1 - 3.6 * abs(cap.y + .62 + .11 * halfTS.y - .48 * cap.x * cap.x)
                           - 1.22 * abs(cap.x + .24 * halfTS.x));
    half shine = body * ((.44 + .74 * detail) * sparkle + .66 * focus + .76 * sky * sky);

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

#endif
