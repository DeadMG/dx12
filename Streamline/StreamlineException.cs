using System;
using Streamline.Native;

namespace Streamline
{
    public class StreamlineException : Exception
    {
        public StreamlineException(Result result, string? operation = null)
            : base(operation == null ? $"Streamline call failed: {result}" : $"{operation} failed: {result}")
        {
            Result = result;
        }

        public Result Result { get; }
    }

    public static class ResultExtensions
    {
        /// <summary>Throws a <see cref="StreamlineException"/> unless the result is <see cref="Result.eOk"/>.</summary>
        public static void ThrowIfFailed(this Result result, string? operation = null)
        {
            if (result != Result.eOk) throw new StreamlineException(result, operation);
        }

        public static bool Succeeded(this Result result) => result == Result.eOk;
    }
}
