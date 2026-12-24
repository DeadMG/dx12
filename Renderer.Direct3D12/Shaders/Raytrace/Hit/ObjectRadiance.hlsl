#include "../Ray.hlsl"
#include "../Random.hlsl"
#include "../Structured.hlsl"
#include "../Light.hlsl"
#include "../Sampling.hlsl"
#include "../Power.hlsl"
#include "../Motion.hlsl"
#include "../Specular.hlsl"

struct ObjectRadianceParameters
{
    uint MaxBounces;
    float AmbientLight;
    float3 CameraForwards;
    
    uint Seed;
    uint TrianglesIndex;
    uint LightsIndex;
    uint TLASIndex;
    
    uint AlbedoTextureIndex;
    uint OutputTextureIndex;
    uint DepthTextureIndex;
    uint NormalRoughnessTextureIndex;
    uint MotionVectorsTextureIndex;
    uint SpecularAlbedoTextureIndex;
    uint SpecularHitDistanceTextureIndex;
    
    float4x4 ObjectToClip;
    float4x4 PreviousObjectToClip;
};

ConstantBuffer<ObjectRadianceParameters> Settings : register(b0);

float3 alignWith(float3 normal, float3 direction)
{
    return direction * sign(dot(normal, direction));
}

float3 performSample(RaytracingAccelerationStructure SceneBVH, float3 direction, float3 startPosition, uint depth)
{
    RayDesc ray;
    ray.Origin = startPosition;
    ray.Direction = direction;
    ray.TMin = 0.01;
    ray.TMax = 10000;
        
    RadiancePayload newPayload = Outgoing(depth);
    
    TraceRay(
        SceneBVH,
        0,
        0xFF,
        0,
        0,
        0,
        ray,
        newPayload);
            
    return GetColour(newPayload).xyz;
}

float3 monteCarlo(RaytracingAccelerationStructure SceneBVH, StructuredBuffer<LightSource> allLights, uint16_t depth, float3 normal, float3 startPosition, float3 existingColour, inout uint seed)
{
    if (depth >= Settings.MaxBounces)
        return float3(0, 0, 0); // We can't afford to sample this further
    if (all(existingColour == float3(0, 0, 0)))
        return existingColour; // No point in sampling this further
    
    LightSource lights[numLights];
    MonteCarloSample samples[numSamples];
    
    if (prepareLights(lights, allLights, seed, startPosition, normal))
    {
        [unroll]
        for (int i = 0; i < numSamples - 1; i++)
        {
            samples[i] = sampleLights(lights, seed, startPosition, normal);
            if (!isValidSample(samples[i], normal))
                samples[i] = cosineHemisphere(seed, normal);
        }
    }
    else
    {
        [unroll]
        for (int i = 0; i < numSamples - 1; i++)
        {
            samples[i] = cosineHemisphere(seed, normal);
        }
    }
    
    samples[numSamples - 1] = cosineHemisphere(seed, normal);
    
    PreweightedMonteCarloSample preweightedSamples[numSamples];
    preweightSamples(preweightedSamples, samples, lights, startPosition, normal);
    
    float3 incomingLight = float3(0, 0, 0);
        
    [unroll]
    for (int16_t i = 0; i < numSamples; ++i)
    {
        PreweightedMonteCarloSample psample = preweightedSamples[i];
        incomingLight = incomingLight + (performSample(SceneBVH, directionToCartesian(psample.direction), startPosition, depth) * psample.weight);
    }
    
    return incomingLight;
}

Triangle LoadTriangle(int index)
{
    StructuredBuffer<Triangle> Triangles = ResourceDescriptorHeap[Settings.TrianglesIndex];
    
    return Triangles[index];
}

[shader("closesthit")]
void ObjectRadiance(inout RadiancePayload payload, TriangleAttributes attrib)
{
    uint depth = GetDepth(payload);
    
    Triangle t = LoadTriangle(PrimitiveIndex());
    float3 startPosition = WorldRayOrigin() + (RayTCurrent() * WorldRayDirection());
    
    float3 normal = alignWith(-WorldRayDirection(), normalize(mul(t.Normal, ObjectToWorld4x3())));
    
    uint2 index = DispatchRaysIndex().xy;
    uint seed = Settings.Seed * pow2(index.x + 1u) * pow2(index.y + 1u);
       
    if (depth == 1)
    {        
        RWTexture2D<float4> albedoTexture = ResourceDescriptorHeap[Settings.AlbedoTextureIndex];
        albedoTexture[index] = float4(t.Colour, 1);
        
        RWTexture2D<float> DepthTexture = ResourceDescriptorHeap[Settings.DepthTextureIndex];
        DepthTexture[index] = RayTCurrent() * dot(WorldRayDirection(), Settings.CameraForwards);
        
        RWTexture2D<float4> NormalRoughnessTexture = ResourceDescriptorHeap[Settings.NormalRoughnessTextureIndex];
        NormalRoughnessTexture[index] = float4(normal, 1);
        
        // The same point on the object, placed by this frame's transforms and by last frame's.
        float4 objectPosition = float4(ObjectRayOrigin() + (RayTCurrent() * ObjectRayDirection()), 1);
        RWTexture2D<float2> MotionVectorsTexture = ResourceDescriptorHeap[Settings.MotionVectorsTextureIndex];
        MotionVectorsTexture[index] = motionVector(mul(Settings.ObjectToClip, objectPosition), mul(Settings.PreviousObjectToClip, objectPosition));
        
        RWTexture2D<float4> SpecularAlbedoTexture = ResourceDescriptorHeap[Settings.SpecularAlbedoTextureIndex];
        SpecularAlbedoTexture[index] = float4(noSpecularAlbedo, 1);
        
        RWTexture2D<float> SpecularHitDistanceTexture = ResourceDescriptorHeap[Settings.SpecularHitDistanceTextureIndex];
        SpecularHitDistanceTexture[index] = noSpecularHitDistance;
        
        RWTexture2D<float4> outputTexture = ResourceDescriptorHeap[Settings.OutputTextureIndex];
        float3 incomingLight = monteCarlo(ResourceDescriptorHeap[Settings.TLASIndex], ResourceDescriptorHeap[Settings.LightsIndex], depth, normal, startPosition, t.Colour, seed);
        outputTexture[index] = float4(t.EmissionStrength * t.EmissionColour + incomingLight * t.Colour, 1);
    }
    else
    {
        float3 incomingLight = monteCarlo(ResourceDescriptorHeap[Settings.TLASIndex], ResourceDescriptorHeap[Settings.LightsIndex], depth, normal, startPosition, t.Colour, seed);
        Return(payload, float4(t.EmissionStrength * t.EmissionColour + incomingLight * t.Colour, 1));
    }
}
