#pragma once

#include "Ray.hlsl"
#include "Colour.hlsl"

struct RasterLine
{
    float2 A;
    float2 B;
    float4 Colour;    
};

struct RasterTriangle
{
    float2 A;
    float2 B;
    float2 C;
    float4 Colour;
};

struct StarCategory
{
    float3 Colour;
    float Cutoff;
};

struct Vertex
{
    float3 Position;
    float3 Normal;
};

struct Triangle
{
    float3 Normal;
    float3 Colour;
    float3 EmissionColour;
    float EmissionStrength;
    
    float pad0;
    float pad1;
};

struct LightSource
{
    float Power;
    float3 Position;
    float Size;
};

// Primary-hit albedo. Nothing reads it yet: it is kept as the albedo guide for DLSS Ray Reconstruction.
struct RaytracingOutputData
{
    Colour Albedo;
};

void fakeUse(inout RadiancePayload payload, RasterLine l)
{
    payload.IncomingDepthOutgoingLight += l.A;
}

void fakeUse(inout RadiancePayload payload, RasterTriangle l)
{
    payload.IncomingDepthOutgoingLight += l.A;
}

void fakeUse(inout RadiancePayload payload, RaytracingOutputData l)
{
    payload.IncomingDepthOutgoingLight += l.Albedo.value;
}

void fakeUse(inout RadiancePayload payload, LightSource l)
{
    payload.IncomingDepthOutgoingLight += l.Power;
}

void fakeUse(inout RadiancePayload payload, StarCategory cat)
{
    payload.IncomingDepthOutgoingLight += cat.Colour;
}

void fakeUse(inout RadiancePayload payload, Vertex cat)
{
    payload.IncomingDepthOutgoingLight += cat.Position;
}

void fakeUse(inout RadiancePayload payload, Triangle m)
{
    payload.IncomingDepthOutgoingLight += m.Normal;
}

int index(int2 location, int width)
{
    return (location.y * width) + location.x;
}

int raytracingIndex()
{
    return index(DispatchRaysIndex().xy, DispatchRaysDimensions().x);
}
