using System.Collections.Generic;

namespace GameFramework.Task
{
    /// <summary>
    /// 任务静态定义（配置数据，运行期只读）。
    /// </summary>
    public sealed class TaskDefinition
    {
        private readonly ITaskCondition[] _conditions;

        public TaskDefinition(
            string id,
            string title,
            string description,
            int unlockDayIndex,
            int triggerEventId = 0,
            int targetProgress = 1,
            IEnumerable<ITaskCondition> conditions = null,
            bool sameDayOnly = false)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new GameFrameworkException("Task id is invalid.");
            }

            if (unlockDayIndex < 0)
            {
                throw new GameFrameworkException("Task unlock day index is invalid.");
            }

            if (targetProgress <= 0)
            {
                throw new GameFrameworkException("Task target progress is invalid.");
            }

            Id = id;
            Title = title;
            Description = description;
            UnlockDayIndex = unlockDayIndex;
            TriggerEventId = triggerEventId;
            TargetProgress = targetProgress;
            SameDayOnly = sameDayOnly;
            _conditions = conditions == null
                ? new ITaskCondition[0]
                : new List<ITaskCondition>(conditions).ToArray();
        }

        public string Id { get; private set; }

        public string Title { get; private set; }

        public string Description { get; private set; }

        /// <summary>解锁日（0 起，对应 PlantingCalendar.DayIndex）。</summary>
        public int UnlockDayIndex { get; private set; }

        /// <summary>推进进度的事件 Id，0 表示只能手动完成。</summary>
        public int TriggerEventId { get; private set; }

        public int TargetProgress { get; private set; }

        /// <summary>是否只允许在解锁当天推进 / 完成（每日任务用）。</summary>
        public bool SameDayOnly { get; private set; }

        public IReadOnlyList<ITaskCondition> Conditions
        {
            get { return _conditions; }
        }

        public bool IsManual
        {
            get { return TriggerEventId == 0; }
        }
    }
}
