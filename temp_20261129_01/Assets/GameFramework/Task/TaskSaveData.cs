using System;
using System.Collections.Generic;

namespace GameFramework.Task
{
    [Serializable]
    public sealed class TaskRecordSaveData
    {
        public string taskId;
        public int status;
        public int progress;
    }

    /// <summary>
    /// 任务模块存档。用公开字段 + [Serializable]，兼容 Unity JsonUtility。
    /// </summary>
    [Serializable]
    public sealed class TaskSaveData
    {
        /// <summary>种植开始日期，格式 yyyy-MM-dd。</summary>
        public string plantingStartDate = string.Empty;

        public List<TaskRecordSaveData> tasks = new List<TaskRecordSaveData>();
    }
}
