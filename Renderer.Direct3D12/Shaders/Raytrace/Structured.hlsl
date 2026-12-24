#pragma once

#include "Ray.hlsl"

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

void fakeUse(inout RadiancePayload payload, RasterLine l)
{
    payload.IncomingDepthOutgoingLight += half4(l.A, 0, 0);
}

void fakeUse(inout RadiancePayload payload, RasterTriangle l)
{
    payload.IncomingDepthOutgoingLight += half4(l.A, 0, 0);
}

void fakeUse(inout RadiancePayload payload, LightSource l)
{
    payload.IncomingDepthOutgoingLight += l.Power;
}

void fakeUse(inout RadiancePayload payload, StarCategory cat)
{
    payload.IncomingDepthOutgoingLight += half4(cat.Colour, 1);
}

void fakeUse(inout RadiancePayload payload, Vertex cat)
{
    payload.IncomingDepthOutgoingLight += half4(cat.Position, 0);
}

void fakeUse(inout RadiancePayload payload, Triangle m)
{
    payload.IncomingDepthOutgoingLight += half4(m.Normal, 1);
}
