using System.Collections.Generic;
using GameFramework.Time;

namespace GameFramework.Task
{
    public interface ITaskManager
    {
        PlantingCalendar Calendar { get; }

        IReadOnlyList<TaskInstance> Tasks { get; }

        int CompletedCount { get; }

        TaskInstance GetTask(string taskId);

        /// <summary>今天的任务（按日历 DayIndex 匹配解锁日）。</summary>
        IReadOnlyList<TaskInstance> GetTodayTasks();

        IReadOnlyList<TaskInstance> GetTasksOfDay(int dayIndex);

        /// <summary>游戏行为触发事件，推进对应任务的进度。</summary>
        void NotifyEvent(int eventId, int amount = 1);

        /// <summary>手动勾选/完成。手动任务直接置为完成，事件任务需进度达标。</summary>
        bool TryCompleteTask(string taskId);

        /// <summary>强制完成任务（用于用户在UI中直接打理或点击小工具完成，绕过前置未解锁限制）。</summary>
        bool ForceCompleteTask(string taskId);

        /// <summary>撤销勾选（仅对已完成任务生效）。</summary>
        bool UndoTask(string taskId);

        /// <summary>运行期追加任务（如急救建议转成的今日待办）。重复 Id 返回 null。</summary>
        TaskInstance AddRuntimeTask(TaskDefinition definition);

        TaskSaveData GetSaveData();

        void ApplySaveData(TaskSaveData saveData);
    }
}
