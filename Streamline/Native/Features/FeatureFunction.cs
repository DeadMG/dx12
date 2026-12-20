using System;

namespace Streamline.Native.Features
{
    /// <summary>Equivalent of SL_FEATURE_FUN_IMPORT_STATIC: resolves a feature function once and caches it.</summary>
    internal static unsafe class FeatureFunction
    {
        /// <param name="name">Null-terminated UTF-8 name, e.g. "slDLSSSetOptions"u8 (u8 literals are null-terminated).</param>
        public static Result Resolve(Feature feature, ReadOnlySpan<byte> name, ref void* cache)
        {
            if (cache != null) return Result.eOk;

            void* function = null;
            Result result;
            fixed (byte* pName = name)
            {
                result = SL.slGetFeatureFunction(feature, pName, &function);
            }

            if (result == Result.eOk) cache = function;
            return result;
        }
    }
}
