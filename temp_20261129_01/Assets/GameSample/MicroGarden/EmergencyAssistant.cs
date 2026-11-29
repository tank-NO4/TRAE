using System;

namespace GameSample.MicroGarden
{
    public sealed class AssistantAnswer
    {
        public bool InScope { get; internal set; }

        public string Text { get; internal set; }

        public string TaskTip { get; internal set; }
    }

    /// <summary>
    /// 急救助手：只回答家庭阳台种植的日常问题，不做农业技术推广。
    /// </summary>
    public sealed class EmergencyAssistant
    {
        private sealed class Rule
        {
            public Rule(string[] keywords, string advice, string taskTip)
            {
                Keywords = keywords;
                Advice = advice;
                TaskTip = taskTip;
            }

            public string[] Keywords;
            public string Advice;
            public string TaskTip;
        }

        private const string DefaultAdvice =
            "我主要处理阳台番茄的日常问题，可以问我：黄叶、打蔫、裂果、脐腐、徒长、掉花、虫害、浇水、施肥、光照。";

        private const string OutOfScopeAdvice =
            "我只陪你打理家里阳台的这盆小番茄，不做农业技术推广；大田 / 规模化种植问题建议咨询当地农技站。";

        private static readonly string[] OutOfScopeKeywords =
        {
            "大田", "规模化", "大棚", "农药配比", "农资", "农业技术推广", "商业种植", "批发",
        };

        private static readonly Rule[] Rules =
        {
            new Rule(new[] { "黄叶", "发黄", "叶子黄" },
                "老叶从下往上黄多属正常代谢，剪掉即可；新叶发黄先停肥、控水松土、加强通风，观察 2 天。",
                "对应任务：观察叶片 / 清理老叶"),
            new Rule(new[] { "蔫", "萎蔫", "打蔫", "耷拉", "软了" },
                "先摸土：干就一次浇透并移到散射光；土湿还蔫多为闷根，停水 1-2 天、开窗通风，别施肥。",
                "对应任务：浇水（见干见湿）/ 通风检查"),
            new Rule(new[] { "裂果", "开裂", "裂纹" },
                "忽干忽湿是主因：固定浇水节奏、少量多次，补充钙肥，避免一次大水。",
                "对应任务：检查裂果 / 补钙防脐腐"),
            new Rule(new[] { "脐腐", "黑屁股", "底部黑" },
                "缺钙加上浇水不稳导致：保持土壤湿度稳定，傍晚叶面补钙，摘除病果。",
                "对应任务：补钙防脐腐"),
            new Rule(new[] { "徒长", "细长", "又高又细", "光不够" },
                "光照不足加氮肥偏多：移到日照更长的位置，减少氮肥，适当控水。",
                "对应任务：记录日照 / 摘侧芽"),
            new Rule(new[] { "掉花", "落花", "不坐果", "不开花" },
                "阳台缺风缺虫：上午轻弹花序人工授粉，控制夜温，避免花期大水。",
                "对应任务：人工授粉 / 疏花疏果"),
            new Rule(new[] { "虫", "蚜虫", "白粉虱", "红蜘蛛" },
                "先用清水冲洗叶背，挂黄板；家庭阳台优先物理防治，必要时用低毒药剂并按说明使用。",
                "对应任务：松土与查虫"),
            new Rule(new[] { "浇水", "浇多少", "几天浇", "多久浇" },
                "见干见湿：手指插土 2cm 干了再浇透，托盘不积水；夏天早晚浇，冬天中午浇。",
                "对应任务：浇水"),
            new Rule(new[] { "施肥", "追肥", "肥" },
                "薄肥勤施：按 1/2 浓度，7-10 天一次；开花后转高钾，高温时段不施肥。",
                "对应任务：第一次追肥 / 追钾肥"),
            new Rule(new[] { "日照", "阳光", "光照", "晒" },
                "每天保证 4-6 小时直射光；缺光就补光灯，盛夏中午适当遮阴。",
                "对应任务：记录日照"),
        };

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

            for (int i = 0; i < Rules.Length; i++)
            {
                Rule rule = Rules[i];
                for (int j = 0; j < rule.Keywords.Length; j++)
                {
                    if (text.IndexOf(rule.Keywords[j], StringComparison.Ordinal) >= 0)
                    {
                        answer.Text = rule.Advice;
                        answer.TaskTip = rule.TaskTip;
                        return answer;
                    }
                }
            }

            answer.Text = DefaultAdvice;
            return answer;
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
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }

                buffer[length++] = char.ToLowerInvariant(c);
            }

            return new string(buffer, 0, length);
        }
    }
}
