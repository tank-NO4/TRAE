using System;

namespace GameFramework.Time
{
    /// <summary>
    /// 4 周（28 天）种植周历。DayIndex 从 0 开始，0 表示种植第一天。
    /// </summary>
    public sealed class PlantingCalendar
    {
        public const int DaysPerWeek = 7;
        public const int TotalDays = 28;

        private readonly IGameTimeProvider _timeProvider;

        public PlantingCalendar(IGameTimeProvider timeProvider, DateTime startDate)
        {
            if (timeProvider == null)
            {
                throw new GameFrameworkException("Time provider is invalid.");
            }

            _timeProvider = timeProvider;
            StartDate = startDate.Date;
        }

        public DateTime StartDate { get; private set; }

        /// <summary>今天是种植第几天（0 起）。</summary>
        public int DayIndex
        {
            get
            {
                int days = (_timeProvider.Now.Date - StartDate).Days;
                return days < 0 ? 0 : days;
            }
        }

        public int WeekIndex
        {
            get { return DayIndex / DaysPerWeek; }
        }

        public bool IsFinished
        {
            get { return DayIndex >= TotalDays; }
        }

        public void Replant(DateTime startDate)
        {
            StartDate = startDate.Date;
        }

        public bool IsDayReached(int dayIndex)
        {
            return DayIndex >= dayIndex;
        }

        public DateTime GetDate(int dayIndex)
        {
            return StartDate.AddDays(dayIndex);
        }

        public string GetPhaseName()
        {
            int day = DayIndex;
            if (day >= TotalDays)
            {
                return "4 周完成";
            }

            if (day < 7)
            {
                return "第 1 周 · 缓苗期";
            }

            if (day < 14)
            {
                return "第 2 周 · 生长期";
            }

            if (day < 21)
            {
                return "第 3 周 · 开花期";
            }

            return "第 4 周 · 结果期";
        }
    }
}
