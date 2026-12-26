namespace Platform.Contracts
{
    public class Options
    {
        public bool D3DDebugLayer { get; set; }
        public bool DXGIBreak { get; set; }
        public bool D3DBreak { get; set; }
        public bool PIX { get; set; }

        /// <summary>How far below the window's resolution to raytrace, if the GPU can upscale with DLSS.</summary>
        public UpscalingMode Upscaling { get; set; } = UpscalingMode.Quality;
    }

    /// <summary>The sizes are what each side is raytraced at, relative to the window.</summary>
    public enum UpscalingMode
    {
        /// <summary>100%, so DLSS only denoises. By far the slowest.</summary>
        Native,
        /// <summary>About 67%.</summary>
        Quality,
        /// <summary>About 58%.</summary>
        Balanced,
        /// <summary>50%.</summary>
        Performance,
    }
}
