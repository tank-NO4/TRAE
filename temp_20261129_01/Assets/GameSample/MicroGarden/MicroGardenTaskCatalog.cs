using System.Collections.Generic;
using System.Globalization;
using GameFramework.Task;

namespace GameSample.MicroGarden
{
    /// <summary>
    /// 4 周（28 天）阳台小番茄种植任务目录：每天 1 个主任务，每周 1 个周检任务。
    /// </summary>
    public static class MicroGardenTaskCatalog
    {
        private struct TaskSeed
        {
            public TaskSeed(int day, string title, string description, int eventId, int prerequisiteDay)
            {
                Day = day;
                Title = title;
                Description = description;
                EventId = eventId;
                PrerequisiteDay = prerequisiteDay;
            }

            public int Day;
            public string Title;
            public string Description;
            public int EventId;
            public int PrerequisiteDay;
        }

        private static readonly TaskSeed[] DailySeeds =
        {
            new TaskSeed(1, "浇定根水", "沿盆边缓慢浇透，直到托盘有水；{careTime}操作，之后 2 天不追肥。", MicroGardenEventIds.Water, 0),
            new TaskSeed(2, "观察叶片", "看新叶是否挺立、有无打卷；拍照记录，方便对比。", MicroGardenEventIds.Observe, 1),
            new TaskSeed(3, "记录日照", "记录今天阳台直射光时长（上午 / 下午），拍照留存。", 0, 2),
            new TaskSeed(4, "浇水（见干见湿）", "手指插入土 2cm，干了再浇；{careTime}浇透。", MicroGardenEventIds.Water, 0),
            new TaskSeed(5, "通风检查", "开窗通风 2 小时，观察叶片是否恢复挺立。", 0, 4),
            new TaskSeed(6, "浇水", "{careTime}检查土壤湿度，偏干就浇透。", MicroGardenEventIds.Water, 4),
            new TaskSeed(7, "周检：缓苗总结", "确认没有萎蔫、黄叶扩大；总结本周光照与浇水。", 0, 6),
            new TaskSeed(8, "观察新叶", "数一数新叶数量，记录茎粗变化。", MicroGardenEventIds.Observe, 7),
            new TaskSeed(9, "浇水", "{careTime}浇水，保持土壤微湿不积水。", MicroGardenEventIds.Water, 6),
            new TaskSeed(10, "第一次追肥", "均衡肥按 1/2 浓度沿盆边施入，避免沾叶。", MicroGardenEventIds.Fertilize, 9),
            new TaskSeed(11, "松土与查虫", "轻松表土，翻看叶背是否有蚜虫、白粉虱。", MicroGardenEventIds.LoosenSoil, 10),
            new TaskSeed(12, "绑蔓 / 插支架", "插 1.2m 支架，用软绳 8 字绑蔓，留出生长空间。", 0, 11),
            new TaskSeed(13, "浇水", "{careTime}浇水，绑蔓后检查是否勒伤茎秆。", MicroGardenEventIds.Water, 12),
            new TaskSeed(14, "摘侧芽", "抹掉主茎与叶腋间的侧芽，集中养分。", MicroGardenEventIds.Prune, 13),
            new TaskSeed(15, "观察花穗", "看第一穗花是否开放，记录开花日期。", MicroGardenEventIds.Observe, 14),
            new TaskSeed(16, "浇水（控水防徒长）", "开花期适当控水，{careTime}少量浇，避免大水。", MicroGardenEventIds.Water, 14),
            new TaskSeed(17, "人工授粉", "上午轻弹花序或用毛笔轻扫花蕊，帮助坐果。", MicroGardenEventIds.Pollinate, 16),
            new TaskSeed(18, "疏花疏果", "每穗保留 4-5 个果，摘掉畸形花与小果。", 0, 17),
            new TaskSeed(19, "追钾肥", "高钾肥按说明 1/2 浓度施用，促果膨大。", MicroGardenEventIds.Fertilize, 18),
            new TaskSeed(20, "浇水", "{careTime}浇水，保持稳定湿度，忌忽干忽湿。", MicroGardenEventIds.Water, 19),
            new TaskSeed(21, "检查裂果", "轻捏果实查看是否有裂纹，发现即摘除。", 0, 20),
            new TaskSeed(22, "观察果实", "记录果径与转色情况，拍照对比。", MicroGardenEventIds.Observe, 21),
            new TaskSeed(23, "补钙防脐腐", "傍晚叶面喷施钙肥，并保持浇水稳定。", 0, 22),
            new TaskSeed(24, "浇水（少量多次）", "{careTime}少量多次浇水，避免积水闷根。", MicroGardenEventIds.Water, 23),
            new TaskSeed(25, "清理老叶", "剪掉下部黄叶、病叶，改善通风透光。", MicroGardenEventIds.Prune, 24),
            new TaskSeed(26, "采收第一批果实", "果实全红后带蒂采收，尝味并记录。", MicroGardenEventIds.Harvest, 25),
            new TaskSeed(27, "记录口感", "记录甜度、皮厚、产量，作为下次调整依据。", 0, 26),
            new TaskSeed(28, "4 周复盘", "对照通关目标：4 周内没有死苗，总结光照 / 浇水 / 施肥。", 0, 27),
        };

        public static List<TaskDefinition> Build(string careTime)
        {
            string care = string.IsNullOrEmpty(careTime) ? "晨间" : careTime;
            List<TaskDefinition> definitions = new List<TaskDefinition>();

            for (int i = 0; i < DailySeeds.Length; i++)
            {
                TaskSeed seed = DailySeeds[i];
                List<ITaskCondition> conditions = new List<ITaskCondition>();
                if (seed.PrerequisiteDay > 0)
                {
                    conditions.Add(new PriorTaskCompletedCondition(DayTaskId(seed.PrerequisiteDay)));
                }

                string title = string.Format(CultureInfo.InvariantCulture, "第 {0} 天 · {1}", seed.Day, seed.Title);
                string description = seed.Description.Replace("{careTime}", care);
                definitions.Add(new TaskDefinition(DayTaskId(seed.Day), title, description, seed.Day - 1,
                    seed.EventId, 1, conditions, true));
            }

            for (int week = 1; week <= 4; week++)
            {
                List<ITaskCondition> conditions = new List<ITaskCondition>();
                for (int day = (week - 1) * 7 + 1; day <= week * 7; day++)
                {
                    conditions.Add(new PriorTaskCompletedCondition(DayTaskId(day)));
                }

                string title = string.Format(CultureInfo.InvariantCulture, "第 {0} 周 · 周检", week);
                string description = string.Format(CultureInfo.InvariantCulture,
                    "回顾第 {0} 周每日任务，确认没有死苗、异常黄叶与积水。", week);
                definitions.Add(new TaskDefinition("R" + week, title, description, week * 7 - 1, 0, 1, conditions));
            }

            return definitions;
        }

        public static string DayTaskId(int day)
        {
            return "D" + day.ToString("D2", CultureInfo.InvariantCulture);
        }
    }
}
