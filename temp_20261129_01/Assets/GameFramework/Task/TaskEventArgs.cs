namespace GameFramework.Task
{
    public sealed class TaskUnlockedEventArgs : GameFrameworkEventArgs
    {
        public static readonly int EventId = typeof(TaskUnlockedEventArgs).GetHashCode();

        public TaskUnlockedEventArgs(string taskId, int dayIndex)
        {
            TaskId = taskId;
            DayIndex = dayIndex;
        }

        public override int Id
        {
            get { return EventId; }
        }

        public string TaskId { get; private set; }

        public int DayIndex { get; private set; }
    }

    public sealed class TaskStartedEventArgs : GameFrameworkEventArgs
    {
        public static readonly int EventId = typeof(TaskStartedEventArgs).GetHashCode();

        public TaskStartedEventArgs(string taskId)
        {
            TaskId = taskId;
        }

        public override int Id
        {
            get { return EventId; }
        }

        public string TaskId { get; private set; }
    }

    public sealed class TaskProgressUpdatedEventArgs : GameFrameworkEventArgs
    {
        public static readonly int EventId = typeof(TaskProgressUpdatedEventArgs).GetHashCode();

        public TaskProgressUpdatedEventArgs(string taskId, int progress, int targetProgress)
        {
            TaskId = taskId;
            Progress = progress;
            TargetProgress = targetProgress;
        }

        public override int Id
        {
            get { return EventId; }
        }

        public string TaskId { get; private set; }

        public int Progress { get; private set; }

        public int TargetProgress { get; private set; }
    }

    public sealed class TaskCompletedEventArgs : GameFrameworkEventArgs
    {
        public static readonly int EventId = typeof(TaskCompletedEventArgs).GetHashCode();

        public TaskCompletedEventArgs(string taskId, int dayIndex)
        {
            TaskId = taskId;
            DayIndex = dayIndex;
        }

        public override int Id
        {
            get { return EventId; }
        }

        public string TaskId { get; private set; }

        public int DayIndex { get; private set; }
    }
}
