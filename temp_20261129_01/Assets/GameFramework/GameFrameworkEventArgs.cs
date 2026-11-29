using System;

namespace GameFramework
{
    /// <summary>
    /// 框架事件参数基类。每个事件类型通过静态 EventId 唯一标识。
    /// </summary>
    public abstract class GameFrameworkEventArgs : EventArgs
    {
        public abstract int Id { get; }
    }
}
