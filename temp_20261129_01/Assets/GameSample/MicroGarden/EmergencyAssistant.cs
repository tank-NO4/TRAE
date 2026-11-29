using System;
using System.Collections.Generic;

namespace GameSample.MicroGarden
{
    public enum EmergencySymptom
    {
        None,
        YellowLeaf,
        Wilt,
    }

    public sealed class EmergencyAdvice
    {
        public EmergencyAdvice(string id, string action, string reason, string taskTitle, string taskDescription)
        {
            Id = id;
            Action = action;
            Reason = reason;
            TaskTitle = taskTitle;
            TaskDescription = taskDescription;
        }

        public string Id { get; private set; }

        /// <summary>一条可执行的下一步动作。</summary>
        public string Action { get; private set; }

        /// <summary>简短原因，说明为什么这样做。</summary>
        public string Reason { get; private set; }

        public string TaskTitle { get; private set; }

        public string TaskDescription { get; private set; }
    }

    public sealed class EmergencyOption
    {
        public EmergencyOption(string id, string label, EmergencyAdvice advice)
        {
            Id = id;
            Label = label;
            Advice = advice;
        }

        public string Id { get; private set; }

        public string Label { get; private set; }

        public EmergencyAdvice Advice { get; private set; }
    }

    public sealed class DetectResult
    {
        public EmergencySymptom Symptom { get; internal set; }

        /// <summary>同时提到两种症状时无法判断，需要用户先选一个。</summary>
        public bool Ambiguous { get; internal set; }
    }

    public sealed class AssistantAnswer
    {
        public bool InScope { get; internal set; }

        public string Text { get; internal set; }

        public string TaskTip { get; internal set; }
    }

    /// <summary>
    /// 急救助手：只回答家庭阳台种植的日常问题，不做农业技术推广。
    /// 黄叶 / 蔫叶各有一道观察题，选择后给出“一项动作 + 一句原因”的建议。
    /// </summary>
    public sealed class EmergencyAssistant
    {
        private static readonly EmergencyOption[] YellowOptions =
        {
            new EmergencyOption("yellow_lower", "下部老叶",
                new EmergencyAdvice("yellow_lower",
                    "剪掉下部黄叶，今天正常浇水，暂停施肥。",
                    "下部老叶发黄多是正常代谢，及时摘除能减少养分消耗。",
                    "清理下部黄叶",
                    "剪掉下部 1-2 片发黄老叶，正常浇水，暂停施肥，观察新叶状态。")),
            new EmergencyOption("yellow_new", "新叶或多处",
                new EmergencyAdvice("yellow_new",
                    "先停肥、控水，松土通风，观察 2 天。",
                    "新叶发黄常见于浇水过多或施肥过量，先让根系缓一缓。",
                    "停肥控水观察新叶",
                    "暂停施肥，等盆土表面干了再少量浇水；松松表土、开窗通风，2 天后再对比新叶。")),
            new EmergencyOption("yellow_unsure", "不确定",
                new EmergencyAdvice("yellow_unsure",
                    "今天先拍一张叶片照片，明天同一时间再对比一次。",
                    "黄叶原因需要看变化，补一次对比记录再判断更稳妥。",
                    "拍照记录黄叶变化",
                    "给发黄叶片拍近照，记下位置与数量；明天同一时间用同样的角度再拍一张对比。")),
        };

        private static readonly EmergencyOption[] WiltOptions =
        {
            new EmergencyOption("wilt_dry", "偏干",
                new EmergencyAdvice("wilt_dry",
                    "一次浇透，移到散射光处，1 小时后看是否恢复。",
                    "缺水的萎蔫在补水后通常能较快恢复。",
                    "浇透水并观察恢复",
                    "沿盆边缓慢浇透直到托盘有水，移到散射光处，1 小时后观察叶片是否挺立。")),
            new EmergencyOption("wilt_wet", "仍湿",
                new EmergencyAdvice("wilt_wet",
                    "停水 1-2 天，开窗通风，别施肥。",
                    "土湿还蔫多为闷根，继续浇水会加重。",
                    "通风停水观察",
                    "暂停浇水 1-2 天，开窗通风、松松表土，不要施肥，观察叶片是否恢复。")),
            new EmergencyOption("wilt_unsure", "不确定",
                new EmergencyAdvice("wilt_unsure",
                    "先用手指插土 2cm 感受湿度，再决定浇不浇水。",
                    "不确定湿度时先别浇水，避免造成二次伤害。",
                    "检查盆土湿度",
                    "手指插入盆土 2cm：明显干就浇透；还湿就停水通风，并记录今天的判断。")),
        };

        private const string DefaultAdvice =
            "我主要处理阳台番茄的日常问题，可以问我：黄叶、打蔫、裂果、脐腐、徒长、掉花、虫害、浇水、施肥、光照。";

        private const string OutOfScopeAdvice =
            "我只陪你打理家里阳台的这盆小番茄，不做农业技术推广；大田 / 规模化种植问题建议咨询当地农技站。";

        private static readonly string[] OutOfScopeKeywords =
        {
            "大田", "规模化", "大棚", "农药配比", "农资", "农业技术推广", "商业种植", "批发",
        };

        private static readonly string[] YellowKeywords = { "黄叶", "发黄", "叶子黄", "老叶黄" };

        private static readonly string[] WiltKeywords = { "蔫", "萎蔫", "打蔫", "耷拉", "软了" };

        private static readonly string[] YellowTaskKeywords = { "黄叶", "发黄", "叶子黄" };

        private static readonly string[] WiltTaskKeywords = { "蔫", "萎蔫", "打蔫", "耷拉", "软了" };

        public DetectResult Detect(string text)
        {
            DetectResult result = new DetectResult();
            string normalized = Normalize(text);
            if (normalized.Length == 0)
            {
                return result;
            }

            bool yellow = ContainsAny(normalized, YellowKeywords);
            bool wilt = ContainsAny(normalized, WiltKeywords);
            if (yellow && wilt)
            {
                result.Ambiguous = true;
                return result;
            }

            result.Symptom = yellow
                ? EmergencySymptom.YellowLeaf
                : wilt ? EmergencySymptom.Wilt : EmergencySymptom.None;
            return result;
        }

        public string GetQuestion(EmergencySymptom symptom)
        {
            if (symptom == EmergencySymptom.YellowLeaf)
            {
                return "黄叶主要在什么位置？";
            }

            if (symptom == EmergencySymptom.Wilt)
            {
                return "盆土表层摸起来怎样？";
            }

            return string.Empty;
        }

        public IReadOnlyList<EmergencyOption> GetOptions(EmergencySymptom symptom)
        {
            if (symptom == EmergencySymptom.YellowLeaf)
            {
                return YellowOptions;
            }

            if (symptom == EmergencySymptom.Wilt)
            {
                return WiltOptions;
            }

            return new EmergencyOption[0];
        }

        public EmergencyAdvice GetAdvice(EmergencySymptom symptom, string optionId)
        {
            IReadOnlyList<EmergencyOption> options = GetOptions(symptom);
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].Id == optionId)
                {
                    return options[i].Advice;
                }
            }

            return null;
        }

        public static string GetSymptomName(EmergencySymptom symptom)
        {
            if (symptom == EmergencySymptom.YellowLeaf)
            {
                return "叶子发黄";
            }

            if (symptom == EmergencySymptom.Wilt)
            {
                return "叶子蔫了";
            }

            return string.Empty;
        }

        /// <summary>兼容旧版文本问答，保留给非急救场景使用。</summary>
        public AssistantAnswer Answer(string question)
        {
            AssistantAnswer answer = new AssistantAnswer();
            answer.InScope = true;

            string text = Normalize(question);
            if (text.Length == 0)
            {
                answer.Text = DefaultAdvice;
                return answer;
            }

            for (int i = 0; i < OutOfScopeKeywords.Length; i++)
            {
                if (text.IndexOf(OutOfScopeKeywords[i], StringComparison.Ordinal) >= 0)
                {
                    answer.InScope = false;
                    answer.Text = OutOfScopeAdvice;
                    return answer;
                }
            }

            if (ContainsAny(text, YellowTaskKeywords))
            {
                answer.Text = YellowOptions[0].Advice.Action + YellowOptions[0].Advice.Reason;
                answer.TaskTip = "对应任务：清理下部黄叶";
                return answer;
            }

            if (ContainsAny(text, WiltTaskKeywords))
            {
                answer.Text = WiltOptions[0].Advice.Action;
                answer.TaskTip = "对应任务：浇透水并观察恢复";
                return answer;
            }

            answer.Text = DefaultAdvice;
            return answer;
        }

        private static bool ContainsAny(string text, string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (text.IndexOf(keywords[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string Normalize(string question)
        {
            if (string.IsNullOrEmpty(question))
            {
                return string.Empty;
            }

            char[] buffer = new char[question.Length];
            int length = 0;
            for (int i = 0; i < question.Length; i++)
            {
                char c = question[i];
                if (char.IsWhiteSpace(c) || char.IsPunctuation(c) || char.IsSymbol(c))
                {
                    continue;
                }

                buffer[length++] = c;
            }

            return new string(buffer, 0, length);
        }
    }
}
