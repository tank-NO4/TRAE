using System;

namespace GameFramework
{
    /// <summary>
    /// 框架统一异常。
    /// </summary>
    public sealed class GameFrameworkException : Exception
    {
        public GameFrameworkException(string message)
            : base(message)
        {
        }

        public GameFrameworkException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
