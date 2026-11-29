using System;
using System.Collections.Generic;
using GameFramework.Task;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 日历面板：按种植起始日高亮“今天”，并按任务系统状态显示每天的完成情况。
    /// 未绑定任务系统时退化为“今天高亮 / 过去置灰”的静态日历。
    /// </summary>
    public sealed class CalendarPanel : MonoBehaviour
    {
        public sealed class CellView
        {
            public int DayIndex;
            public MeshRenderer Renderer;
        }

        private enum DayTaskState
        {
            NoTasks,
            None,
            Partial,
            AllCompleted,
        }

        private readonly List<CellView> _cells = new List<CellView>();

        private ITaskManager _tasks;
        private DateTime _startDate;
        private Material _normalMaterial;
        private Material _todayMaterial;
        private Material _pastMaterial;
        private Material _completedMaterial;
        private Material _partialMaterial;
        private int _lastTodayIndex = int.MinValue;
        private int _lastSignature = int.MinValue;

        public void Setup(DateTime startDate, List<CellView> cells, Material normalMaterial, Material todayMaterial,
            Material pastMaterial, Material completedMaterial, Material partialMaterial)
        {
            _startDate = startDate.Date;
            _cells.Clear();
            if (cells != null)
            {
                _cells.AddRange(cells);
            }

            _normalMaterial = normalMaterial;
            _todayMaterial = todayMaterial;
            _pastMaterial = pastMaterial;
            _completedMaterial = completedMaterial;
            _partialMaterial = partialMaterial;
            Refresh(true);
        }

        /// <summary>
        /// 绑定任务系统：日历格会按“当天任务全部完成 / 部分完成 / 未开始”变色。
        /// </summary>
        public void BindTasks(ITaskManager taskManager)
        {
            _tasks = taskManager;
            Refresh(true);
        }

        private void Update()
        {
            if (_cells.Count == 0)
            {
                return;
            }

            Refresh(false);
        }

        private void Refresh(bool force)
        {
            if (_tasks != null && _tasks.Calendar != null)
            {
                DateTime taskStartDate = _tasks.Calendar.StartDate;
                if (taskStartDate != _startDate)
                {
                    _startDate = taskStartDate;
                }
            }

            int todayIndex = (DateTime.Now.Date - _startDate).Days;
            int signature = ComputeSignature(todayIndex);
            if (!force && todayIndex == _lastTodayIndex && signature == _lastSignature)
            {
                return;
            }

            _lastTodayIndex = todayIndex;
            _lastSignature = signature;

            for (int i = 0; i < _cells.Count; i++)
            {
                CellView cell = _cells[i];
                if (cell == null || cell.Renderer == null)
                {
                    continue;
                }

                cell.Renderer.sharedMaterial = ResolveMaterial(cell.DayIndex, todayIndex);
            }
        }

        private Material ResolveMaterial(int dayIndex, int todayIndex)
        {
            if (dayIndex > todayIndex)
            {
                return _normalMaterial;
            }

            DayTaskState state = GetDayState(dayIndex);
            if (state == DayTaskState.AllCompleted)
            {
                return _completedMaterial;
            }

            if (state == DayTaskState.Partial)
            {
                return _partialMaterial;
            }

            return dayIndex == todayIndex ? _todayMaterial : _pastMaterial;
        }

        private DayTaskState GetDayState(int dayIndex)
        {
            if (_tasks == null)
            {
                return DayTaskState.NoTasks;
            }

            IReadOnlyList<TaskInstance> dayTasks = _tasks.GetTasksOfDay(dayIndex);
            if (dayTasks.Count == 0)
            {
                return DayTaskState.NoTasks;
            }

            int completed = 0;
            int started = 0;
            for (int i = 0; i < dayTasks.Count; i++)
            {
                TaskInstance task = dayTasks[i];
                if (task.Status == TaskStatus.Completed)
                {
                    completed++;
                }
                else if (task.Status != TaskStatus.Locked)
                {
                    started++;
                }
            }

            if (completed == dayTasks.Count)
            {
                return DayTaskState.AllCompleted;
            }

            if (completed > 0 || started > 0)
            {
                return DayTaskState.Partial;
            }

            return DayTaskState.None;
        }

        private int ComputeSignature(int todayIndex)
        {
            if (_tasks == null)
            {
                return 0;
            }

            int hash = 17;
            IReadOnlyList<TaskInstance> tasks = _tasks.Tasks;
            for (int i = 0; i < tasks.Count; i++)
            {
                TaskInstance task = tasks[i];
                if (task.Definition.UnlockDayIndex > todayIndex)
                {
                    continue;
                }

                hash = hash * 31 + (int)task.Status * 7 + task.Progress;
            }

            return hash;
        }
    }
}
