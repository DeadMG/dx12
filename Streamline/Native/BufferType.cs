namespace Streamline.Native
{
    /// <summary>sl::BufferType values (sl_core_types.h), used in <see cref="ResourceTag.type"/>.</summary>
    public static class BufferType
    {
        /// <summary>Depth buffer - IMPORTANT - Must be suitable to use with clipToPrevClip transformation (see Constants below)</summary>
        public const uint kBufferTypeDepth = 0;
        /// <summary>Object and optional camera motion vectors (see Constants below)</summary>
        public const uint kBufferTypeMotionVectors = 1;
        /// <summary>Color buffer with all post-processing effects applied but without any UI/HUD elements</summary>
        public const uint kBufferTypeHUDLessColor = 2;
        /// <summary>Color buffer containing jittered input data for the image scaling pass</summary>
        public const uint kBufferTypeScalingInputColor = 3;
        /// <summary>Color buffer containing results from the image scaling pass</summary>
        public const uint kBufferTypeScalingOutputColor = 4;
        /// <summary>Normals</summary>
        public const uint kBufferTypeNormals = 5;
        /// <summary>Roughness</summary>
        public const uint kBufferTypeRoughness = 6;
        /// <summary>Albedo</summary>
        public const uint kBufferTypeAlbedo = 7;
        /// <summary>Specular Albedo</summary>
        public const uint kBufferTypeSpecularAlbedo = 8;
        /// <summary>Indirect Albedo</summary>
        public const uint kBufferTypeIndirectAlbedo = 9;
        /// <summary>Specular Motion Vectors</summary>
        public const uint kBufferTypeSpecularMotionVectors = 10;
        /// <summary>Disocclusion Mask</summary>
        public const uint kBufferTypeDisocclusionMask = 11;
        /// <summary>Emissive</summary>
        public const uint kBufferTypeEmissive = 12;
        /// <summary>Exposure</summary>
        public const uint kBufferTypeExposure = 13;
        /// <summary>Buffer with normal and roughness in alpha channel</summary>
        public const uint kBufferTypeNormalRoughness = 14;
        public const uint kBufferTypeDiffuseHitNoisy = 15;
        public const uint kBufferTypeDiffuseHitDenoised = 16;
        public const uint kBufferTypeSpecularHitNoisy = 17;
        public const uint kBufferTypeSpecularHitDenoised = 18;
        public const uint kBufferTypeShadowNoisy = 19;
        public const uint kBufferTypeShadowDenoised = 20;
        public const uint kBufferTypeAmbientOcclusionNoisy = 21;
        public const uint kBufferTypeAmbientOcclusionDenoised = 22;
        /// <summary>Optional - UI/HUD color and alpha</summary>
        public const uint kBufferTypeUIColorAndAlpha = 23;
        public const uint kBufferTypeShadowHint = 24;
        public const uint kBufferTypeReflectionHint = 25;
        public const uint kBufferTypeParticleHint = 26;
        public const uint kBufferTypeTransparencyHint = 27;
        public const uint kBufferTypeAnimatedTextureHint = 28;
        public const uint kBufferTypeBiasCurrentColorHint = 29;
        public const uint kBufferTypeRaytracingDistance = 30;
        public const uint kBufferTypeReflectionMotionVectors = 31;
        public const uint kBufferTypePosition = 32;
        public const uint kBufferTypeInvalidDepthMotionHint = 33;
        public const uint kBufferTypeAlpha = 34;
        public const uint kBufferTypeOpaqueColor = 35;
        public const uint kBufferTypeReactiveMaskHint = 36;
        public const uint kBufferTypeTransparencyAndCompositionMaskHint = 37;
        public const uint kBufferTypeReflectedAlbedo = 38;
        public const uint kBufferTypeColorBeforeParticles = 39;
        public const uint kBufferTypeColorBeforeTransparency = 40;
        public const uint kBufferTypeColorBeforeFog = 41;
        /// <summary>Specular hit distance (DLSS-RR)</summary>
        public const uint kBufferTypeSpecularHitDistance = 42;
        public const uint kBufferTypeSpecularRayDirectionHitDistance = 43;
        public const uint kBufferTypeSpecularRayDirection = 44;
        /// <summary>Diffuse hit distance (DLSS-RR)</summary>
        public const uint kBufferTypeDiffuseHitDistance = 45;
        public const uint kBufferTypeDiffuseRayDirectionHitDistance = 46;
        public const uint kBufferTypeDiffuseRayDirection = 47;
        public const uint kBufferTypeHiResDepth = 48;
        public const uint kBufferTypeLinearDepth = 49;
        public const uint kBufferTypeBidirectionalDistortionField = 50;
        public const uint kBufferTypeTransparencyLayer = 51;
        public const uint kBufferTypeTransparencyLayerOpacity = 52;
        public const uint kBufferTypeBackbuffer = 53;
        public const uint kBufferTypeNoWarpMask = 54;
        public const uint kBufferTypeColorAfterParticles = 55;
        public const uint kBufferTypeColorAfterTransparency = 56;
        public const uint kBufferTypeColorAfterFog = 57;
        public const uint kBufferTypeScreenSpaceSubsurfaceScatteringGuide = 58;
        public const uint kBufferTypeColorBeforeScreenSpaceSubsurfaceScattering = 59;
        public const uint kBufferTypeColorAfterScreenSpaceSubsurfaceScattering = 60;
        public const uint kBufferTypeScreenSpaceRefractionGuide = 61;
        public const uint kBufferTypeColorBeforeScreenSpaceRefraction = 62;
        public const uint kBufferTypeColorAfterScreenSpaceRefraction = 63;
        public const uint kBufferTypeDepthOfFieldGuide = 64;
        public const uint kBufferTypeColorBeforeDepthOfField = 65;
        public const uint kBufferTypeColorAfterDepthOfField = 66;
        public const uint kBufferTypeScalingOutputAlpha = 67;
        public const uint kBufferTypeResponsivityMask = 68;
        public const uint kBufferTypeUIAlpha = 69;
        public const uint kBufferTypeUpliftInputColor = 70;
        public const uint kBufferTypeUpliftOutputColor = 71;
        public const uint kBufferTypeUpliftControlMask = 72;
    }
}
