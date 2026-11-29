namespace GameFramework.Task
{
    /// <summary>
    /// 任务运行期实例，由 TaskManager 创建与维护。
    /// </summary>
    public sealed class TaskInstance
    {
        internal TaskInstance(TaskDefinition definition)
        {
            Definition = definition;
            Status = TaskStatus.Locked;
            Progress = 0;
        }

        public TaskDefinition Definition { get; private set; }

        public TaskStatus Status { get; internal set; }

        public int Progress { get; internal set; }

        public bool IsCompleted
        {
            get { return Status == TaskStatus.Completed; }
        }

        internal void Reset()
        {
            Status = TaskStatus.Locked;
            Progress = 0;
        }

        internal void Restore(int status, int progress)
        {
            if (status < (int)TaskStatus.Locked || status > (int)TaskStatus.Completed)
            {
                status = (int)TaskStatus.Locked;
            }

            Status = (TaskStatus)status;
            Progress = progress < 0 ? 0 : (progress > Definition.TargetProgress ? Definition.TargetProgress : progress);
            if (Status == TaskStatus.Completed)
            {
                Progress = Definition.TargetProgress;
            }
        }
    }
}
