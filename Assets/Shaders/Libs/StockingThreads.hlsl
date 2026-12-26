// Surface detail is measured in projected stitch periods, not camera distance.
// Both rigs wrap their cloth chart at U=0. Pass seam-corrected derivatives.
static const float2 HoseRepeat = float2(6,15);
static const float2 HoseNetRepeat = float2(24,64);
static const float2 HosePatternRepeat = float2(6,14);

float HoseThreadDepth(float denier)
{
    return denier*(.81+.85*denier);
}

half4 HoseFiberTile(float2 uv, float2 dx, float2 dy)
{
    return SAMPLE_TEXTURE2D_GRAD(_FiberTile,sampler_FiberTile,uv*HoseRepeat,dx*HoseRepeat,dy*HoseRepeat);
}

struct HoseWeave
{
    half stitch, filament, detail, fine, grain;
    half2 slope;
};

HoseWeave HoseThreads(half4 fiber, float2 chart, float2 dx, float2 dy, half inner)
{
    float2 size = max(abs(dx),abs(dy))*HoseRepeat*float2(38,46);
    float pitch = max(size.x,size.y);
    half visible = 1-smoothstep(.22,.53,pitch);
    HoseWeave w;
    w.stitch = visible*((fiber.r-.42)*.74+(fiber.g-.5)*.27+(fiber.a-.5)*.52);
    w.grain = (fiber.b-.5)*lerp(.22,1,visible);
    w.detail = 1-smoothstep(.105,.265,pitch);
    w.filament = w.fine = 0;
    UNITY_BRANCH if (w.detail > 0)
    {
        const float2 scale = float2(12,27);
        half4 fine = SAMPLE_TEXTURE2D_GRAD(_FiberTile,sampler_FiberTile,chart*scale,dx*scale,dy*scale);
        half weight = w.detail*(1-inner);
        w.fine = fine.r-.42;
        w.filament = weight*(fine.g-.5);
        w.stitch += weight*(.40*w.fine + .28*(fiber.r-.42)) + .18*w.filament;
    }
    // The G channel follows the two sides of each loop. Preserve the wider
    // dye variation while fading out the relief of unresolved fibres.
    w.slope = half2(.098*(fiber.g-.5)*visible+.038*w.filament,.046*w.stitch);
    return w;
}

// MeshKnit stores coverage in R, signed yarn normals in GB and crossing
// occlusion in A. Do not divide by coverage: subpixel fibres should flatten.
half2 HoseNetSlope(half4 net, half weight)
{
    return (net.gb*(255.0/127.0)-(128.0/127.0))*(.94*weight);
}

// Derive the yarn axes from the deformed chart, including mirrored legs,
// rather than the character's unrelated skin UV tangent. Length cancels
// out, so the two renderers may supply positions in cm or in metres.
float3 HoseThreadNormal(float3 n, float3 px, float3 py, float2 dx, float2 dy, half2 slope)
{
    float3 x = cross(py,n), y = cross(n,px);
    float3 u = x*dx.x + y*dy.x;
    float3 v = x*dx.y + y*dy.y;
    float2 inv = rsqrt(max(float2(dot(u,u),dot(v,v)),1e-30));
    float3 tilt = u*(slope.x*inv.x) + v*(slope.y*inv.y);
    float z = sqrt(max(.12,1-dot(slope,slope)));
    return SafeNormalize(n*z + sign(dot(px,x))*tilt);
}

// Narrow sheen across a course, broader along the leg.
half HoseNap(float3 n, float3 row, float3 h, half roughness)
{
    float across = dot(row,h);
    float nh = saturate(dot(n,h));
    float along2 = saturate(1-nh*nh-across*across);
    return exp2(-across*across*lerp(21,5,roughness)-along2*lerp(3.8,1.6,roughness))*nh;
}

// Keep the dark contact under a crossing distinct from the moving highlight.
half3 HoseNetYarn(float3 n, float3 v, float3 l, float3 h, half occlusion, half3 dye, half gloss)
{
    half wrap = saturate(.50+.50*dot(n,l));
    half nh = saturate(dot(n,h));
    half silk = .065*wrap*wrap + .32*pow(nh,24);
    // A broad, cool reflection on the crown keeps the unlit set of
    // diagonals rounded when the key runs parallel to them.
    half crown = pow(saturate(dot(n,v)),6);
    half3 reflection = half3(.90,.88,1)*silk + half3(.041,.068,.106)*crown;
    return occlusion*(dye*(.38+.66*wrap) + reflection*gloss);
}
