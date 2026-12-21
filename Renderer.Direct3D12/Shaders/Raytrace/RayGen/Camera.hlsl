#include "../Ray.hlsl"
#include "../Structured.hlsl"
#include "../Power.hlsl"
#include "../Random.hlsl"

struct CameraMatrices
{
    float3 WorldTopLeft;
    float3 WorldTopRight;
    float3 WorldBottomLeft;
    
    float3 Origin;

    uint SceneBVHIndex;
    
    float2 Jitter;
    float MaxDepth;
};

// Camera matrices
ConstantBuffer<CameraMatrices> CameraData : register(b0);

[shader("raygeneration")]
void Camera()
{
// Raytracing acceleration structure, accessed as a SRV
    RaytracingAccelerationStructure SceneBVH = ResourceDescriptorHeap[CameraData.SceneBVHIndex];
    
    // Get the location within the dispatched 2D grid of work items
    // (often maps to pixels, so this could represent a pixel coordinate).
    uint2 launchIndex = DispatchRaysIndex().xy;
    // 0.5f puts us in the center of that pixel
    float2 pixelCoordinate = launchIndex.xy + 0.5f + CameraData.Jitter;
    
    float3 top = (CameraData.WorldTopRight - CameraData.WorldTopLeft) / DispatchRaysDimensions().x;
    float3 down = (CameraData.WorldBottomLeft - CameraData.WorldTopLeft) / DispatchRaysDimensions().y;
    
    float3 target = CameraData.WorldTopLeft + (top * pixelCoordinate.x) + (down * pixelCoordinate.y);
        
    // Initialize the ray payload
    
    RadiancePayload payload = Outgoing(0);
    
    RayDesc ray;
    ray.Origin = CameraData.Origin;
    ray.Direction = normalize(target - CameraData.Origin);
    ray.TMin = 0.01;
    ray.TMax = CameraData.MaxDepth;
    
    TraceRay(
        SceneBVH,
        0,
        0xFF,
        0,
        0,
        0,
        ray,
        payload);
}
