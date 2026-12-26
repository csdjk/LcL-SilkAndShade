// The original star atlas is tied to the costume UVs. Reconstruct the
// same four-point stitch on garments using the continuous fabric chart.
half HoseStarMotif(float2 chart, float2 footprint)
{
    float2 cell = abs(frac(chart * float2(8,19)) - .5);
    float star = min(cell.x,cell.y)*4 + max(cell.x,cell.y);
    return (1-smoothstep(.25,.32,star))*(1-smoothstep(.10,.42,footprint.y*19));
}

half HoseLaceMotif(half pattern, float2 material, float aa)
{
    float depth = _HoseTop-material.y;
    float scallop = .004*cos(material.x*75.3982);
    pattern *= 1-smoothstep(.050+scallop,.056+scallop,depth);
    pattern = max(pattern,1-smoothstep(.0006,.0016+aa,abs(depth-.055-scallop)));
    pattern = max(pattern,1-smoothstep(.006-aa,.006+aa,depth));
    return max(pattern,1-smoothstep(.0015-aa,.0015+aa,abs(depth-.063)));
}

// Every variant uses the material chart, so its cuff and pattern
// travel and gather with the same yarn as the existing lace stocking.
half HoseThighMotif(half pattern, float2 material, float2 footprint)
{
    float aa = max(footprint.y, .00035);
    if (_HoseDesign < .5) return HoseLaceMotif(pattern, material, aa);
    float depth = _HoseTop - material.y;
    half cuff = 1 - smoothstep(.024-aa, .024+aa, depth);
    half piping = 1 - smoothstep(.0008, .0016+aa, abs(depth-.032));
    if (_HoseDesign < 1.5) return max(cuff, .72*piping);

    if (_HoseDesign < 2.5)
    {
        // Fine ribs stay quiet at distance; the two woven cuff lines
        // carry the contrast against the pearl-white ground.
        float ribAA = max(footprint.x*40, .005);
        float ribDistance = abs(frac(material.x*40+.5)-.5);
        half rib = 1-smoothstep(.16-ribAA, .16+ribAA, ribDistance);
        rib = lerp(rib, .32, smoothstep(.15, .6, ribAA));
        half stripes = max(
            1-smoothstep(.002-aa, .002+aa, abs(depth-.010)),
            1-smoothstep(.002-aa, .002+aa, abs(depth-.026)));
        half welt = .12*(1-smoothstep(.035-aa, .035+aa, depth));
        return max(.09*rib, max(stripes, welt));
    }
    if (_HoseDesign < 3.5) return max(cuff, .62*piping);
    if (_HoseDesign < 4.5) return max(cuff, max(.60*piping, .66*pattern));

    float2 cell = material*float2(14, 34);
    cell.x += .5*fmod(floor(cell.y), 2);
    float2 delta = frac(cell)-.5;
    float dotAA = max(max(footprint.x*14, footprint.y*34), .006);
    half dots = 1-smoothstep(.105-dotAA, .105+dotAA, length(delta));
    dots *= 1-smoothstep(.22, .65, dotAA);
    return max(cuff, max(.64*piping, .85*dots));
}
