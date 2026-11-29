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

        public void Water()
        {
            Trigger(MicroGardenEventIds.Water);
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

            bool completed = _taskManager.TryCompleteTask(taskId);
            if (completed)
            {
                Save();
            }

            return completed;
        }

        public AssistantAnswer Ask(string question)
        {
            _save.assistantQuestionCount++;
            return _assistant.Answer(question);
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

            if (restore && _save.taskSave != null)
            {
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
