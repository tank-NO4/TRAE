namespace GameFramework.Task
{
    /// <summary>
    /// 任务状态机：Locked → Unlocked → InProgress → Completed。
    /// </summary>
    public enum TaskStatus
    {
        /// <summary>未到解锁日，或读档后时间未到。</summary>
        Locked = 0,

        /// <summary>已按日期解锁，等待条件满足 / 推进进度。</summary>
        Unlocked = 1,

        /// <summary>已产生进度。</summary>
        InProgress = 2,

        /// <summary>已完成。</summary>
        Completed = 3,
    }
}
