namespace Streamline.Native
{
    public static class Consts
    {
        public const uint kStructVersion1 = 1;
        public const uint kStructVersion2 = 2;
        public const uint kStructVersion3 = 3;
        public const uint kStructVersion4 = 4;
        public const uint kStructVersion5 = 5;
        public const uint kStructVersion6 = 6;
        public const uint kStructVersion7 = 7;

        /// <summary>For cases when value has to be provided and we don't have good default.</summary>
        public const float INVALID_FLOAT = 3.40282346638528859811704183484516925440e38f;
        public const uint INVALID_UINT = 0xffffffff;

        public const uint MAX_FRAMES_IN_FLIGHT = 6;

        /// <summary>Version of the Streamline SDK headers these bindings were written against.</summary>
        public const ulong SL_VERSION_MAJOR = 2;
        public const ulong SL_VERSION_MINOR = 14;
        public const ulong SL_VERSION_PATCH = 16;

        public const ulong kSDKVersionMagic = 0xfedc;

        public const ulong kSDKVersion = (SL_VERSION_MAJOR << 48) | (SL_VERSION_MINOR << 32) | (SL_VERSION_PATCH << 16) | kSDKVersionMagic;

        public const int kReflexFrameReportCount = 64;
    }
}
