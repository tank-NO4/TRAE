using System.Collections.Generic;
using GameFramework;
using GameFramework.Event;
using GameFramework.Save;
using GameFramework.Task;
using GameFramework.Time;
using MicroGarden.Scene;
using UnityEngine;

namespace GameSample.MicroGarden.Unity
{
    /// <summary>
    /// 把 GameFramework 的任务 / 流程 / 存档接到 Unity 生命周期上，并提供一个可点击的 OnGUI 调试界面。
    /// 挂到场景任意 GameObject 即可运行。
    /// </summary>
    public sealed class MicroGardenBootstrap : MonoBehaviour
    {
        private EventManager _eventManager;
        private MicroGardenGame _game;
        private string _question = string.Empty;
        private string _answer = string.Empty;
        private Vector2 _scroll;
        private int _viewDayIndex = -1;

        private void Awake()
        {
            _eventManager = new EventManager();
            _eventManager.Subscribe(TaskCompletedEventArgs.EventId, OnTaskCompleted);

            _game = new MicroGardenGame(_eventManager, new SystemTimeProvider(), new FileSaveStorage(),
                new JsonUtilitySaveSerializer());
            _game.Boot();
        }

        private void Update()
        {
            _game.Update(Time.deltaTime, Time.unscaledDeltaTime);
        }

        private void Start()
        {
            // 场景里的日历由 MicroGardenSceneBuilder 生成，这里把任务系统接上去。
            CalendarPanel panel = FindObjectOfType<CalendarPanel>();
            if (panel != null)
            {
                panel.BindTasks(_game.Tasks);
            }
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                _game.Save();
            }
        }

        private void OnApplicationQuit()
        {
            _game.Save();
        }

        private void OnDestroy()
        {
            _eventManager.Shutdown();
        }

        private void OnTaskCompleted(object sender, GameFrameworkEventArgs e)
        {
            TaskCompletedEventArgs args = e as TaskCompletedEventArgs;
            if (args != null)
            {
                Debug.Log("[任务完成] " + args.TaskId);
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20f, 20f, 480f, Screen.height - 40f), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("阳台「微菜园」· AI 种植伙伴");

            switch (_game.Screen)
            {
                case MicroGardenScreen.ChooseOrientation:
                    DrawChooseOrientation();
                    break;
                case MicroGardenScreen.ChooseCareTime:
                    DrawChooseCareTime();
                    break;
                case MicroGardenScreen.WeeklyPlan:
                    DrawWeeklyPlan();
                    break;
                case MicroGardenScreen.Harvest:
                    DrawHarvest();
                    break;
                default:
                    GUILayout.Label("初始化中...");
                    break;
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawChooseOrientation()
        {
            GUILayout.Label("第 1 步：选择阳台朝向（影响日照与浇水建议）");
            if (GUILayout.Button("朝南 · 全天光照"))
            {
                _game.SelectOrientation("朝南");
            }

            if (GUILayout.Button("朝东 · 上午光照"))
            {
                _game.SelectOrientation("朝东");
            }

            if (GUILayout.Button("朝西 · 下午光照"))
            {
                _game.SelectOrientation("朝西");
            }
        }

        private void DrawChooseCareTime()
        {
            GUILayout.Label("第 2 步：选择打理时间");
            if (GUILayout.Button("晨间 · 出门前 10 分钟"))
            {
                _game.SelectCareTime("晨间");
            }

            if (GUILayout.Button("傍晚 · 下班后 10 分钟"))
            {
                _game.SelectCareTime("傍晚");
            }
        }

        private void DrawWeeklyPlan()
        {
            PlantingCalendar calendar = _game.Calendar;
            if (calendar == null)
            {
                GUILayout.Label("正在生成 4 周周历...");
                return;
            }

            int today = calendar.DayIndex;
            int weekStart = calendar.WeekIndex * 7;
            if (_viewDayIndex < weekStart || _viewDayIndex >= weekStart + 7)
            {
                _viewDayIndex = today;
            }

            GUILayout.Label(string.Format("{0} · 完成 {1}/{2}", calendar.GetPhaseName(), _game.Tasks.CompletedCount,
                _game.Tasks.Tasks.Count));

            GUILayout.Label("本周周历（点击某天查看任务）");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 7; i++)
            {
                int dayIndex = weekStart + i;
                string label = (dayIndex + 1).ToString();
                if (dayIndex == today)
                {
                    label += "*";
                }

                if (GUILayout.Button(label, GUILayout.Width(56f)))
                {
                    _viewDayIndex = dayIndex;
                }
            }

            GUILayout.EndHorizontal();

            bool isToday = _viewDayIndex == today;
            GUILayout.Label(string.Format("{0} · 第 {1} 天任务", isToday ? "今天" : calendar.GetDate(_viewDayIndex).ToString("MM-dd"),
                _viewDayIndex + 1));

            IReadOnlyList<TaskInstance> tasks = _game.Tasks.GetTasksOfDay(_viewDayIndex);
            if (!calendar.IsDayReached(_viewDayIndex))
            {
                GUILayout.Label("还没到这一天，任务未解锁。");
            }
            else if (tasks.Count == 0)
            {
                GUILayout.Label("这天没有任务。");
            }
            else
            {
                for (int i = 0; i < tasks.Count; i++)
                {
                    DrawTask(tasks[i], isToday);
                }
            }

            GUILayout.Space(8f);
            GUILayout.Label("今天做了什么？（推进事件任务）");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("浇水"))
            {
                _game.Water();
            }

            if (GUILayout.Button("观察"))
            {
                _game.Observe();
            }

            if (GUILayout.Button("追肥"))
            {
                _game.Fertilize();
            }

            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("打杈"))
            {
                _game.Prune();
            }

            if (GUILayout.Button("授粉"))
            {
                _game.Pollinate();
            }

            if (GUILayout.Button("采收"))
            {
                _game.HarvestFruit();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.Label("急救助手：叶黄 / 蔫了，先问一句");
            GUILayout.BeginHorizontal();
            _question = GUILayout.TextField(_question, GUILayout.Width(340f));
            if (GUILayout.Button("询问"))
            {
                AssistantAnswer answer = _game.Ask(_question);
                _answer = (answer.InScope ? string.Empty : "【超出范围】") + answer.Text;
                if (!string.IsNullOrEmpty(answer.TaskTip))
                {
                    _answer += "\n" + answer.TaskTip;
                }
            }

            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_answer))
            {
                GUILayout.Label(_answer);
            }
        }

        private void DrawTask(TaskInstance task, bool isToday)
        {
            GUILayout.Label(string.Format("[{0}] {1}", StatusText(task.Status), task.Definition.Title));
            GUILayout.Label("    " + task.Definition.Description);

            if (!isToday || task.Status == TaskStatus.Completed)
            {
                return;
            }

            if (task.Definition.IsManual)
            {
                if (GUILayout.Button("勾选完成"))
                {
                    _game.CompleteTask(task.Definition.Id);
                }
            }
            else
            {
                GUILayout.Label(string.Format("    进度 {0}/{1}", task.Progress, task.Definition.TargetProgress));
            }
        }

        private void DrawHarvest()
        {
            GUILayout.Label("4 周完成！");
            GUILayout.Label(string.Format("已完成任务 {0}/{1}", _game.Tasks.CompletedCount, _game.Tasks.Tasks.Count));
            GUILayout.Label("对照通关：点今天能看到任务；问「黄叶 / 蔫了」能得到处理建议。");
            GUILayout.Label("存档位置：" + Application.persistentDataPath);
        }

        private static string StatusText(TaskStatus status)
        {
            switch (status)
            {
                case TaskStatus.Locked:
                    return "未解锁";
                case TaskStatus.Unlocked:
                    return "待完成";
                case TaskStatus.InProgress:
                    return "进行中";
                default:
                    return "已完成";
            }
        }
    }
}
