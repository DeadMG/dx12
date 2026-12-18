#include "Colour.hlsl"
#include "Direction.hlsl"

// Primary-hit depth and normal. Previously the SVGF edge-stopping guide; kept as
// the depth/normal guide inputs DLSS Ray Reconstruction will need.
struct DepthNormalData
{
    float Depth;
    Direction Normal;
};

uint2 packDepthNormal(DepthNormalData data)
{    
    return uint2(asuint(data.Depth), (uint)data.Normal);
}

DepthNormalData unpackDepthNormal(uint2 data)
{
    DepthNormalData ret;
    ret.Depth = asfloat(data.x);
    ret.Normal = (Direction) data.y;
    return ret;
}
