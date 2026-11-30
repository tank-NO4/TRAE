using System;
using System.Collections.Generic;
using System.Globalization;
using GameFramework.Event;
using GameFramework.Time;

namespace GameFramework.Task
{
    /// <summary>
    /// 任务管理器：按日期解锁、按事件推进进度、按条件判定完成，并负责存档读写。
    /// </summary>
    public sealed class TaskManager : GameFrameworkModule, ITaskManager
    {
        private const string DateFormat = "yyyy-MM-dd";

        private readonly IEventManager _eventManager;
        private readonly List<TaskInstance> _tasks = new List<TaskInstance>();
        private readonly Dictionary<string, TaskInstance> _tasksById = new Dictionary<string, TaskInstance>();
        private readonly Dictionary<int, List<TaskInstance>> _tasksByTriggerEvent =
            new Dictionary<int, List<TaskInstance>>();

        public TaskManager(IEventManager eventManager)
        {
            if (eventManager == null)
            {
                throw new GameFrameworkException("Event manager is invalid.");
            }

            _eventManager = eventManager;
        }

        public PlantingCalendar Calendar { get; private set; }

        public IReadOnlyList<TaskInstance> Tasks
        {
            get { return _tasks; }
        }

        public int CompletedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _tasks.Count; i++)
                {
                    if (_tasks[i].Status == TaskStatus.Completed)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public void Initialize(IEnumerable<TaskDefinition> definitions, PlantingCalendar calendar)
        {
            if (definitions == null)
            {
                throw new GameFrameworkException("Task definitions is invalid.");
            }

            if (calendar == null)
            {
                throw new GameFrameworkException("Planting calendar is invalid.");
            }

            _tasks.Clear();
            _tasksById.Clear();
            _tasksByTriggerEvent.Clear();
            Calendar = calendar;

            foreach (TaskDefinition definition in definitions)
            {
                if (definition == null)
                {
                    throw new GameFrameworkException("Task definition is invalid.");
                }

                if (_tasksById.ContainsKey(definition.Id))
                {
                    throw new GameFrameworkException(string.Format("Task id '{0}' is duplicated.", definition.Id));
                }

                TaskInstance instance = new TaskInstance(definition);
                _tasks.Add(instance);
                _tasksById.Add(definition.Id, instance);

                if (definition.TriggerEventId != 0)
                {
                    List<TaskInstance> list;
                    if (!_tasksByTriggerEvent.TryGetValue(definition.TriggerEventId, out list))
                    {
                        list = new List<TaskInstance>();
                        _tasksByTriggerEvent.Add(definition.TriggerEventId, list);
                    }

                    list.Add(instance);
                }
            }

            EvaluateUnlocks(false);
        }

        public TaskInstance GetTask(string taskId)
        {
            if (string.IsNullOrEmpty(taskId))
            {
                return null;
            }

            TaskInstance task;
            return _tasksById.TryGetValue(taskId, out task) ? task : null;
        }

        public IReadOnlyList<TaskInstance> GetTodayTasks()
        {
            if (Calendar == null || Calendar.IsFinished)
            {
                return new TaskInstance[0];
            }

            return GetTasksOfDay(Calendar.DayIndex);
        }

        public IReadOnlyList<TaskInstance> GetTasksOfDay(int dayIndex)
        {
            List<TaskInstance> result = new List<TaskInstance>();
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].Definition.UnlockDayIndex == dayIndex)
                {
                    result.Add(_tasks[i]);
                }
            }

            return result;
        }

        public void NotifyEvent(int eventId, int amount = 1)
        {
            if (eventId == 0 || amount <= 0)
            {
                return;
            }

            List<TaskInstance> instances;
            if (!_tasksByTriggerEvent.TryGetValue(eventId, out instances))
            {
                return;
            }

            for (int i = 0; i < instances.Count; i++)
            {
                TaskInstance instance = instances[i];
                if (instance.Status == TaskStatus.Completed || instance.Status == TaskStatus.Locked)
                {
                    continue;
                }

                if (!CanActOnToday(instance))
                {
                    continue;
                }

                if (instance.Status == TaskStatus.Unlocked)
                {
                    instance.Status = TaskStatus.InProgress;
                    _eventManager.Fire(this, new TaskStartedEventArgs(instance.Definition.Id));
                }

                int target = instance.Definition.TargetProgress;
                instance.Progress = Math.Min(instance.Progress + amount, target);
                _eventManager.Fire(this, new TaskProgressUpdatedEventArgs(instance.Definition.Id, instance.Progress, target));
                TryCompleteInternal(instance);
            }

            CheckPendingCompletions();
        }

        public TaskInstance AddRuntimeTask(TaskDefinition definition)
        {
            if (definition == null)
            {
                throw new GameFrameworkException("Task definition is invalid.");
            }

            if (_tasksById.ContainsKey(definition.Id))
            {
                return null;
            }

            TaskInstance instance = new TaskInstance(definition);
            _tasks.Add(instance);
            _tasksById.Add(definition.Id, instance);

            if (definition.TriggerEventId != 0)
            {
                List<TaskInstance> list;
                if (!_tasksByTriggerEvent.TryGetValue(definition.TriggerEventId, out list))
                {
                    list = new List<TaskInstance>();
                    _tasksByTriggerEvent.Add(definition.TriggerEventId, list);
                }

                list.Add(instance);
            }

            if (Calendar != null && Calendar.IsDayReached(definition.UnlockDayIndex))
            {
                instance.Status = TaskStatus.Unlocked;
            }

            return instance;
        }

        public bool UndoTask(string taskId)
        {
            TaskInstance instance = GetTask(taskId);
            if (instance == null || instance.Status != TaskStatus.Completed)
            {
                return false;
            }

            instance.Progress = 0;
            instance.Status = TaskStatus.Unlocked;
            _eventManager.Fire(this,
                new TaskProgressUpdatedEventArgs(instance.Definition.Id, 0, instance.Definition.TargetProgress));
            return true;
        }

        public bool TryCompleteTask(string taskId)
        {
            TaskInstance instance = GetTask(taskId);
            if (instance == null)
            {
                return false;
            }

            if (instance.Status == TaskStatus.Completed || instance.Status == TaskStatus.Locked)
            {
                return false;
            }

            if (!CanActOnToday(instance))
            {
                return false;
            }

            if (!instance.Definition.IsManual && instance.Progress < instance.Definition.TargetProgress)
            {
                return false;
            }

            if (!TryCompleteInternal(instance))
            {
                return false;
            }

            CheckPendingCompletions();
            return true;
        }

        public bool ForceCompleteTask(string taskId)
        {
            TaskInstance instance = GetTask(taskId);
            if (instance == null)
            {
                return false;
            }

            if (instance.Status == TaskStatus.Completed)
            {
                return true;
            }

            instance.Progress = instance.Definition.TargetProgress;
            instance.Status = TaskStatus.Completed;
            _eventManager.Fire(this,
                new TaskCompletedEventArgs(instance.Definition.Id, instance.Definition.UnlockDayIndex));
            CheckPendingCompletions();
            return true;
        }

        public TaskSaveData GetSaveData()
        {
            TaskSaveData data = new TaskSaveData();
            if (Calendar != null)
            {
                data.plantingStartDate = Calendar.StartDate.ToString(DateFormat, CultureInfo.InvariantCulture);
            }

            for (int i = 0; i < _tasks.Count; i++)
            {
                TaskInstance instance = _tasks[i];
                TaskRecordSaveData record = new TaskRecordSaveData();
                record.taskId = instance.Definition.Id;
                record.status = (int)instance.Status;
                record.progress = instance.Progress;
                data.tasks.Add(record);
            }

            return data;
        }

        public void ApplySaveData(TaskSaveData saveData)
        {
            if (saveData == null || Calendar == null)
            {
                return;
            }

            DateTime startDate;
            if (!string.IsNullOrEmpty(saveData.plantingStartDate) &&
                DateTime.TryParseExact(saveData.plantingStartDate, DateFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out startDate))
            {
                Calendar.Replant(startDate);
            }

            for (int i = 0; i < _tasks.Count; i++)
            {
                _tasks[i].Reset();
            }

            if (saveData.tasks != null)
            {
                for (int i = 0; i < saveData.tasks.Count; i++)
                {
                    TaskRecordSaveData record = saveData.tasks[i];
                    if (record == null)
                    {
                        continue;
                    }

                    TaskInstance instance = GetTask(record.taskId);
                    if (instance != null)
                    {
                        instance.Restore(record.status, record.progress);
                    }
                }
            }

            // 时间回拨保护：未完成但还没到解锁日的任务退回锁定态。
            for (int i = 0; i < _tasks.Count; i++)
            {
                TaskInstance instance = _tasks[i];
                if (instance.Status != TaskStatus.Completed &&
                    !Calendar.IsDayReached(instance.Definition.UnlockDayIndex))
                {
                    instance.Reset();
                }
            }

            EvaluateUnlocks(false);
        }

        public override void Update(float elapseSeconds, float realElapseSeconds)
        {
            EvaluateUnlocks(true);
        }

        public override void Shutdown()
        {
            _tasks.Clear();
            _tasksById.Clear();
            _tasksByTriggerEvent.Clear();
            Calendar = null;
        }

        private void EvaluateUnlocks(bool raiseEvents)
        {
            if (Calendar == null)
            {
                return;
            }

            for (int i = 0; i < _tasks.Count; i++)
            {
                TaskInstance instance = _tasks[i];
                if (instance.Status != TaskStatus.Locked)
                {
                    continue;
                }

                if (!Calendar.IsDayReached(instance.Definition.UnlockDayIndex))
                {
                    continue;
                }

                instance.Status = TaskStatus.Unlocked;
                if (raiseEvents)
                {
                    _eventManager.Fire(this,
                        new TaskUnlockedEventArgs(instance.Definition.Id, instance.Definition.UnlockDayIndex));
                }
            }
        }

        private bool TryCompleteInternal(TaskInstance instance)
        {
            if (instance.Status == TaskStatus.Completed || instance.Status == TaskStatus.Locked)
            {
                return false;
            }

            if (!instance.Definition.IsManual && instance.Progress < instance.Definition.TargetProgress)
            {
                return false;
            }

            if (!AreConditionsMet(instance))
            {
                return false;
            }

            instance.Progress = instance.Definition.TargetProgress;
            instance.Status = TaskStatus.Completed;
            _eventManager.Fire(this,
                new TaskCompletedEventArgs(instance.Definition.Id, instance.Definition.UnlockDayIndex));
            return true;
        }

        private void CheckPendingCompletions()
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = 0; i < _tasks.Count; i++)
                {
                    TaskInstance instance = _tasks[i];
                    if (instance.Status != TaskStatus.InProgress &&
                        instance.Status != TaskStatus.Unlocked)
                    {
                        continue;
                    }

                    if (instance.Progress < instance.Definition.TargetProgress)
                    {
                        continue;
                    }

                    if (!CanActOnToday(instance))
                    {
                        continue;
                    }

                    if (!AreConditionsMet(instance))
                    {
                        continue;
                    }

                    if (TryCompleteInternal(instance))
                    {
                        changed = true;
                    }
                }
            }
        }

        private bool CanActOnToday(TaskInstance instance)
        {
            if (!instance.Definition.SameDayOnly || Calendar == null)
            {
                return true;
            }

            return instance.Definition.UnlockDayIndex <= Calendar.DayIndex;
        }

        private bool AreConditionsMet(TaskInstance instance)
        {
            IReadOnlyList<ITaskCondition> conditions = instance.Definition.Conditions;
            if (conditions == null || conditions.Count == 0)
            {
                return true;
            }

            TaskContext context = new TaskContext(this, Calendar);
            for (int i = 0; i < conditions.Count; i++)
            {
                if (!conditions[i].IsMet(context))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
