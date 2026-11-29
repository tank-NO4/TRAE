using System;

namespace GameFramework.Time
{
    /// <summary>
    /// 时间源。把“现在”抽象出来，便于用假时钟验证按天解锁逻辑。
    /// </summary>
    public interface IGameTimeProvider
    {
        DateTime Now { get; }
    }

    /// <summary>
    /// 系统时间源。
    /// </summary>
    public sealed class SystemTimeProvider : IGameTimeProvider
    {
        public DateTime Now
        {
            get { return DateTime.Now; }
        }
    }
}
