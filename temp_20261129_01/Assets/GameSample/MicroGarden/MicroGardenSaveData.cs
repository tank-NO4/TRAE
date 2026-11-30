using System;
using System.Collections.Generic;
using GameFramework.Task;

namespace GameSample.MicroGarden
{
    /// <summary>
    /// “加到今天”的急救任务记录。日期 + 建议编号用于按天去重。
    /// </summary>
    [Serializable]
    public sealed class EmergencyTaskSaveData
    {
        public string date = string.Empty;
        public string reminder;
        public string followUp;
        public string followUpDate;
        public string adviceId = string.Empty;
        public string title = string.Empty;
        public string description = string.Empty;
    }

    /// <summary>
    /// 微菜园存档。字段保持 public + [Serializable]，兼容 Unity JsonUtility。
    /// </summary>
    [Serializable]
    public sealed class MicroGardenSaveData
    {
        public int version = 1;
        public string savedAtUtc = string.Empty;
        public bool planted;
        public string plantingStartDate = string.Empty;
        public string orientation = string.Empty;
        public string careTime = string.Empty;
        public string beeSeenDate;
        public string mothSeenDate;
        public string firstHarvestDate;
        public int soilWetThroughDay;
        public string plantNickname;
        public List<HeightMark> heightMarks = new List<HeightMark>();

        [Serializable]
        public sealed class HeightMark
        {
            public string date;
            public int centimeters;
        }
        public int assistantQuestionCount;
        public TaskSaveData taskSave;
        public List<EmergencyTaskSaveData> emergencyTasks = new List<EmergencyTaskSaveData>();
    }
}
