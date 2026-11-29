namespace GameFramework.Task
{
    /// <summary>
    /// 前置任务完成条件。
    /// </summary>
    public sealed class PriorTaskCompletedCondition : ITaskCondition
    {
        public PriorTaskCompletedCondition(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
            {
                throw new GameFrameworkException("Condition task id is invalid.");
            }

            TaskId = taskId;
        }

        public string TaskId { get; private set; }

        public bool IsMet(TaskContext context)
        {
            if (context == null || context.Tasks == null)
            {
                return false;
            }

            TaskInstance task = context.Tasks.GetTask(TaskId);
            return task != null && task.Status == TaskStatus.Completed;
        }

        public string Describe()
        {
            return string.Format("需先完成任务 {0}", TaskId);
        }
    }
}
