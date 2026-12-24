#pragma once

struct RadiancePayload
{
    half4 IncomingDepthOutgoingLight;
};

// Attributes output by the raytracing when hitting a surface, here the barycentric coordinates
struct TriangleAttributes
{
    float2 bary;
};

float3 barrypolate(float3 barry, float3 in1, float3 in2, float3 in3)
{
    return barry.x * in1 + barry.y * in2 + barry.z * in3;
}

float3 barycentric(float2 bary)
{
    return float3((1.f - bary.x) - bary.y, bary.x, bary.y);
}

RadiancePayload Outgoing(uint currentDepth)
{
    RadiancePayload payload;
    payload.IncomingDepthOutgoingLight = half4(currentDepth + 1, 0, 0, 0);
    return payload;
}

uint GetDepth(RadiancePayload payload)
{
    return payload.IncomingDepthOutgoingLight.x;
}

void Return(inout RadiancePayload payload, float4 colour)
{
    payload.IncomingDepthOutgoingLight = colour;
}

float4 GetColour(RadiancePayload payload)
{
    return payload.IncomingDepthOutgoingLight;
}
