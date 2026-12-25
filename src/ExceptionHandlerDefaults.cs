namespace FluentExceptionHandler
{
    /// <summary>
    /// Provides default delegates used by exception handler items.
    /// </summary>
    internal static class ExceptionHandlerDefaults
    {
        /// <summary>
        /// Matches every exception.
        /// </summary>
        public static Func<Exception, bool> ExceptionFilter { get; } = (_) => true;
    }
}