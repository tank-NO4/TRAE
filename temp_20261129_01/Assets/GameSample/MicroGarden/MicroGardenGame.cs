using System;
using System.Collections.Generic;
using System.Globalization;
using GameFramework;
using GameFramework.Event;
using GameFramework.Procedure;
using GameFramework.Save;
using GameFramework.Task;
using GameFramework.Time;

namespace GameSample.MicroGarden
{
    public enum MicroGardenScreen
    {
        Boot,
        ChooseOrientation,
        ChooseCareTime,
        WeeklyPlan,
        Harvest,
    }

    /// <summary>
    /// 微菜园游戏门面：负责流程编排、任务系统、急救问答与存档。
    /// 不依赖 UnityEngine，便于在控制台里做自检。
    /// </summary>
    public sealed class MicroGardenGame
    {
        public const string SaveKey = "micro_garden_save";

        private const float AutoSaveInterval = 30f;

        private readonly IGameTimeProvider _time;
        private readonly ISaveStorage _storage;
        private readonly ISaveSerializer _serializer;
        private readonly IEventManager _eventManager;
        private readonly TaskManager _taskManager;
        private readonly ProcedureManager _procedureManager;
        private readonly EmergencyAssistant _assistant = new EmergencyAssistant();

        private MicroGardenSaveData _save = new MicroGardenSaveData();
        private PlantingCalendar _calendar;
        private float _autoSaveTimer;

        public MicroGardenGame(IEventManager eventManager, IGameTimeProvider time, ISaveStorage storage,
            ISaveSerializer serializer)
        {
            if (eventManager == null)
            {
                throw new GameFrameworkException("Event manager is invalid.");
            }

            if (time == null)
            {
                throw new GameFrameworkException("Time provider is invalid.");
            }

            if (storage == null)
            {
                throw new GameFrameworkException("Save storage is invalid.");
            }

            if (serializer == null)
            {
                throw new GameFrameworkException("Save serializer is invalid.");
            }

            _eventManager = eventManager;
            _time = time;
            _storage = storage;
            _serializer = serializer;
            _taskManager = new TaskManager(eventManager);
            _procedureManager = new ProcedureManager();
            _procedureManager.AddProcedure(new ProcedureChooseOrientation(this));
            _procedureManager.AddProcedure(new ProcedureChooseCareTime(this));
            _procedureManager.AddProcedure(new ProcedureWeeklyPlan(this));
            _procedureManager.AddProcedure(new ProcedureHarvest(this));
        }

        public ITaskManager Tasks
        {
            get { return _taskManager; }
        }

        public ProcedureManager Procedures
        {
            get { return _procedureManager; }
        }

        public EmergencyAssistant Assistant
        {
            get { return _assistant; }
        }

        public MicroGardenSaveData SaveData
        {
            get { return _save; }
        }

        public PlantingCalendar Calendar
        {
            get { return _calendar; }
        }

        public MicroGardenScreen Screen
        {
            get
            {
                ProcedureBase current = _procedureManager.Current;
                if (current is ProcedureChooseOrientation)
                {
                    return MicroGardenScreen.ChooseOrientation;
                }

                if (current is ProcedureChooseCareTime)
                {
                    return MicroGardenScreen.ChooseCareTime;
                }

                if (current is ProcedureWeeklyPlan)
                {
                    return MicroGardenScreen.WeeklyPlan;
                }

                if (current is ProcedureHarvest)
                {
                    return MicroGardenScreen.Harvest;
                }

                return MicroGardenScreen.Boot;
            }
        }

        public void Boot()
        {
            MicroGardenSaveData loaded = Load();
            _save = loaded ?? new MicroGardenSaveData();

            if (!_save.planted)
            {
                _procedureManager.ChangeProcedure<ProcedureChooseOrientation>();
                return;
            }

            StartPlanting(ParseDate(_save.plantingStartDate, _time.Now.Date), _save.careTime, true);
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            _eventManager.Update(elapseSeconds, realElapseSeconds);
            _taskManager.Update(elapseSeconds, realElapseSeconds);
            _procedureManager.Update(elapseSeconds, realElapseSeconds);

            if (_save.planted)
            {
                _autoSaveTimer += elapseSeconds;
                if (_autoSaveTimer >= AutoSaveInterval)
                {
                    Save();
                }
            }
        }

        public bool SelectOrientation(string orientation)
        {
            if (!(_procedureManager.Current is ProcedureChooseOrientation))
            {
                return false;
            }

            _save.orientation = orientation;
            _procedureManager.ChangeProcedure<ProcedureChooseCareTime>();
            return true;
        }

        public bool SelectCareTime(string careTime)
        {
            if (!(_procedureManager.Current is ProcedureChooseCareTime))
            {
                return false;
            }

            DateTime now = _time.Now;
            _save.careTime = careTime;
            _save.plantingStartDate = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            _save.planted = true;
            StartPlanting(now.Date, careTime, false);
            Save();
            return true;
        }

        public IReadOnlyList<TaskInstance> GetTodayTasks()
        {
            return _taskManager.GetTodayTasks();
        }

        public bool SoilIsWet => _save.soilWetThroughDay > TodayIndex;

        public void Water()
        {
            if (!_save.planted || _calendar == null) return;
            _save.soilWetThroughDay = TodayIndex + 2;
            Trigger(MicroGardenEventIds.Water);
        }

        public void LoosenSoil()
        {
            Trigger(MicroGardenEventIds.LoosenSoil);
        }

        public void Observe()
        {
            Trigger(MicroGardenEventIds.Observe);
        }

        public void Fertilize()
        {
            Trigger(MicroGardenEventIds.Fertilize);
        }

        public void Prune()
        {
            Trigger(MicroGardenEventIds.Prune);
        }

        public void Pollinate()
        {
            Trigger(MicroGardenEventIds.Pollinate);
        }

        public void HarvestFruit()
        {
            Trigger(MicroGardenEventIds.Harvest);
        }

        public bool CompleteTask(string taskId)
        {
            if (!_save.planted || _calendar == null)
            {
                return false;
            }

            TaskInstance task = _taskManager.GetTask(taskId);
            if (task == null)
            {
                return false;
            }

            if (!task.IsCompleted && !task.Definition.IsManual)
            {
                _taskManager.NotifyEvent(task.Definition.TriggerEventId);
            }

            bool completed = task.IsCompleted || _taskManager.TryCompleteTask(taskId);
            if (completed)
            {
                Save();
            }

            return completed;
        }

        public bool ForceCompleteTask(string taskId)
        {
            if (!_save.planted || _calendar == null)
            {
                return false;
            }

            bool completed = _taskManager.ForceCompleteTask(taskId);
            if (completed)
            {
                Save();
            }

            return completed;
        }

        public bool UndoTask(string taskId)
        {
            if (!_save.planted || _calendar == null)
            {
                return false;
            }

            bool undone = _taskManager.UndoTask(taskId);
            if (undone)
            {
                Save();
            }

            return undone;
        }

        public AssistantAnswer Ask(string question)
        {
            _save.assistantQuestionCount++;
            return _assistant.Answer(question);
        }

        public void AdvanceDay()
        {
            if (_calendar == null) return;
            SetDayIndex(_calendar.DayIndex + 1);
        }

        public void PreviousDay()
        {
            if (_calendar == null) return;
            SetDayIndex(_calendar.DayIndex - 1);
        }

        public void SetDayIndex(int targetDayIndex)
        {
            if (_calendar == null) return;
            targetDayIndex = Math.Max(0, targetDayIndex);
            DateTime newStartDate = _time.Now.Date.AddDays(-targetDayIndex);
            string dateStr = newStartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            _save.plantingStartDate = dateStr;
            if (_save.taskSave != null)
            {
                _save.taskSave.plantingStartDate = dateStr;
            }
            StartPlanting(newStartDate, _save.careTime, true);
            Save();
        }

        /// <summary>今天是否仍在 28 天计划内（用于“加到今天”）。</summary>
        public bool IsTodayInPlan
        {
            get { return _save.planted && _calendar != null && !_calendar.IsFinished; }
        }

        public int TodayIndex
        {
            get { return _calendar == null ? -1 : _calendar.DayIndex; }
        }

        public IReadOnlyList<TaskInstance> GetTasksOfDay(int dayIndex)
        {
            return _taskManager.GetTasksOfDay(dayIndex);
        }

        /// <summary>某天的完成情况：总数 / 已完成数。</summary>
        public void GetDayProgress(int dayIndex, out int completed, out int total)
        {
            completed = 0;
            total = 0;
            if (_calendar == null)
            {
                return;
            }

            IReadOnlyList<TaskInstance> tasks = _taskManager.GetTasksOfDay(dayIndex);
            total = tasks.Count;
            for (int i = 0; i < tasks.Count; i++)
            {
                if (tasks[i].Status == TaskStatus.Completed)
                {
                    completed++;
                }
            }
        }

        /// <summary>当天是否至少有一项任务且全部完成（用于叶片章）。</summary>
        public bool IsDayStamped(int dayIndex)
        {
            int completed;
            int total;
            GetDayProgress(dayIndex, out completed, out total);
            return total > 0 && completed == total;
        }

        public bool IsAdviceAddedToday(string adviceId)
        {
            return GetTodayAdviceTask(adviceId) != null;
        }

        public string GetTodayAdviceTaskId(string adviceId)
        {
            TaskInstance task = GetTodayAdviceTask(adviceId);
            return task == null ? string.Empty : task.Definition.Id;
        }

        /// <summary>
        /// 把急救建议转成今天的待办。同一天同一条建议只加入一次。
        /// </summary>
        public bool AddEmergencyAdviceToToday(EmergencyAdvice advice, out string taskId)
        {
            taskId = string.Empty;
            if (advice == null || !IsTodayInPlan)
            {
                return false;
            }

            if (GetTodayAdviceTask(advice.Id) != null)
            {
                return false;
            }

            int dayIndex = _calendar.DayIndex;
            string dateText = _calendar.GetDate(dayIndex).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string id = BuildEmergencyTaskId(dateText, advice.Id);
            TaskDefinition definition = new TaskDefinition(id, advice.TaskTitle, advice.TaskDescription, dayIndex,
                0, 1, null, false);
            TaskInstance task = _taskManager.AddRuntimeTask(definition);
            if (task == null)
            {
                return false;
            }

            if (_save.emergencyTasks == null)
            {
                _save.emergencyTasks = new List<EmergencyTaskSaveData>();
            }

            _save.emergencyTasks.Add(new EmergencyTaskSaveData
            {
                date = dateText,
                adviceId = advice.Id,
                title = advice.TaskTitle,
                description = advice.TaskDescription,
            });
            taskId = id;
            Save();
            return true;
        }

        internal TaskInstance GetTodayAdviceTask(string adviceId)
        {
            if (_calendar == null || string.IsNullOrEmpty(adviceId))
            {
                return null;
            }

            string dateText = _calendar.GetDate(_calendar.DayIndex).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return _taskManager.GetTask(BuildEmergencyTaskId(dateText, adviceId));
        }

        public bool IsReadyForFollowUp(EmergencyTaskSaveData record)
        {
            if (record == null) return false;
            var task = _taskManager.GetTask(BuildEmergencyTaskId(record.date, record.adviceId));
            return task != null && task.Status == TaskStatus.Completed;
        }

        private static string BuildEmergencyTaskId(string dateText, string adviceId)
        {
            return "E" + dateText.Replace("-", string.Empty) + "_" + adviceId;
        }

        public void Save()
        {
            if (!_save.planted)
            {
                return;
            }

            if (_calendar != null)
            {
                _save.taskSave = _taskManager.GetSaveData();
            }

            _save.savedAtUtc = _time.Now.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
            _storage.Write(SaveKey, _serializer.Serialize(_save));
            _autoSaveTimer = 0f;
        }

        internal void EnterHarvest()
        {
            if (_procedureManager.Current is ProcedureHarvest)
            {
                return;
            }

            _procedureManager.ChangeProcedure<ProcedureHarvest>();
            Save();
        }

        private void StartPlanting(DateTime startDate, string careTime, bool restore)
        {
            _calendar = new PlantingCalendar(_time, startDate);
            _taskManager.Initialize(MicroGardenTaskCatalog.Build(careTime), _calendar);

            if (restore)
            {
                RestoreEmergencyTasks();
            }

            if (restore && _save.taskSave != null)
            {
                _save.taskSave.plantingStartDate = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                _taskManager.ApplySaveData(_save.taskSave);
            }

            if (_calendar.IsFinished)
            {
                _procedureManager.ChangeProcedure<ProcedureHarvest>();
            }
            else
            {
                _procedureManager.ChangeProcedure<ProcedureWeeklyPlan>();
            }
        }

        /// <summary>存档里的急救任务先恢复成运行期任务，再套用完成记录。</summary>
        private void RestoreEmergencyTasks()
        {
            if (_save.emergencyTasks == null)
            {
                _save.emergencyTasks = new List<EmergencyTaskSaveData>();
                return;
            }

            for (int i = 0; i < _save.emergencyTasks.Count; i++)
            {
                EmergencyTaskSaveData record = _save.emergencyTasks[i];
                if (record == null || string.IsNullOrEmpty(record.date) || string.IsNullOrEmpty(record.adviceId))
                {
                    continue;
                }

                DateTime date;
                if (!DateTime.TryParseExact(record.date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out date))
                {
                    continue;
                }

                int dayIndex = (date.Date - _calendar.StartDate).Days;
                if (dayIndex < 0 || dayIndex >= PlantingCalendar.TotalDays)
                {
                    continue;
                }

                string id = BuildEmergencyTaskId(record.date, record.adviceId);
                if (_taskManager.GetTask(id) != null)
                {
                    continue;
                }

                _taskManager.AddRuntimeTask(new TaskDefinition(id, record.title, record.description, dayIndex, 0, 1,
                    null, false));
            }
        }

        private void Trigger(int eventId)
        {
            if (!_save.planted || _calendar == null)
            {
                return;
            }

            _taskManager.NotifyEvent(eventId);
            Save();
        }

        private MicroGardenSaveData Load()
        {
            try
            {
                if (!_storage.Exists(SaveKey))
                {
                    return null;
                }

                MicroGardenSaveData data = _serializer.Deserialize<MicroGardenSaveData>(_storage.Read(SaveKey));
                if (data == null || !data.planted || string.IsNullOrEmpty(data.plantingStartDate))
                {
                    return null;
                }

                return data;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static DateTime ParseDate(string text, DateTime fallback)
        {
            DateTime result;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out result))
            {
                return result;
            }

            return fallback.Date;
        }
    }
}
