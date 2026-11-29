using System;
using GameFramework.Task;

namespace GameSample.MicroGarden
{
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
        public int assistantQuestionCount;
        public TaskSaveData taskSave;
    }
}
