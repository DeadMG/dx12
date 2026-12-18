namespace Streamline.Native
{
    enum LogType : uint
    {
        //! Controlled by LogLevel, SL can show more information in eLogLevelVerbose mode
        eInfo,
        //! Always shown regardless of LogLevel
        eWarn,
        eError,
        //! Total count
        eCount
    };
}
