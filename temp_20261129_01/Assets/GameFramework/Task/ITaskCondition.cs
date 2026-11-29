using GameFramework.Time;

namespace GameFramework.Task
{
    /// <summary>
    /// 任务条件求值上下文。
    /// </summary>
    public sealed class TaskContext
    {
        public TaskContext(ITaskManager tasks, PlantingCalendar calendar)
        {
            Tasks = tasks;
            Calendar = calendar;
        }

        public ITaskManager Tasks { get; private set; }

        public PlantingCalendar Calendar { get; private set; }
    }

    /// <summary>
    /// 任务条件。完成判定时需要全部条件满足。
    /// </summary>
    public interface ITaskCondition
    {
        bool IsMet(TaskContext context);

        string Describe();
    }
}
