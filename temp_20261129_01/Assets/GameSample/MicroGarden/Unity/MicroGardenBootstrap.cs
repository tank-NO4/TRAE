using System;
using System.Collections.Generic;
using GameFramework.Event;
using GameFramework.Save;
using GameFramework.Task;
using GameFramework.Time;
using MicroGarden.Scene;
using UnityEngine;

namespace GameSample.MicroGarden.Unity
{
    /// <summary>
    /// 把 GameFramework 的任务 / 流程 / 存档接到 Unity 生命周期上，并按策划案搭出：
    /// 左侧盆栽互动区、右侧「今天做什么」、底部四周日历、首次设置弹窗与植物急救面板。
    /// </summary>
    public sealed class MicroGardenBootstrap : MonoBehaviour
    {
        private const float PanelMargin = 16f;
        private const float PanelMinWidth = 320f;
        private const float PanelMaxWidth = 470f;
        private const float BottomMinHeight = 146f;
        private const float BottomMaxHeight = 178f;

        private static readonly Color PaperColor = new Color(0.973f, 0.949f, 0.882f, 1f);
        private static readonly Color CardColor = new Color(1f, 0.988f, 0.953f, 1f);
        private static readonly Color TealColor = new Color(0.235f, 0.549f, 0.443f, 1f);
        private static readonly Color TealLightColor = new Color(0.878f, 0.933f, 0.886f, 1f);
        private static readonly Color TomatoColor = new Color(0.776f, 0.267f, 0.176f, 1f);
        private static readonly Color InkColor = new Color(0.176f, 0.153f, 0.129f, 1f);
        private static readonly Color MutedColor = new Color(0.42f, 0.39f, 0.34f, 1f);
        private static readonly Color LineColor = new Color(0.25f, 0.23f, 0.19f, 0.16f);
        private static readonly Color HighlightColor = new Color(1f, 0.886f, 0.792f, 1f);
        private static readonly Color DimColor = new Color(0.55f, 0.53f, 0.49f, 1f);

        private EventManager _eventManager;
        private MicroGardenGame _game;
        private Camera _camera;
        private BoxCollider2D _plantCollider;
        private PlantStageView _stageView;

        private int _viewDayIndex = -1;
        private int _returnDayIndex = -1;
        private string _highlightTaskId = string.Empty;
        private float _highlightUntil;
        private string _toast = string.Empty;
        private float _toastUntil;
        private Vector2 _taskScroll;
        private Vector2 _emergencyScroll;

        private bool _showEmergency;
        private EmergencySymptom _symptom = EmergencySymptom.None;
        private string _symptomText = string.Empty;
        private string _emergencyMessage = string.Empty;
        private string _selectedOptionId = string.Empty;
        private EmergencyAdvice _advice;

        private string _setupOrientation = string.Empty;
        private string _setupCareTime = string.Empty;

        private bool _stylesReady;
        private Font _font;
        private GUIStyle _title;
        private GUIStyle _heading;
        private GUIStyle _body;
        private GUIStyle _small;
        private GUIStyle _smallRight;
        private GUIStyle _taskTitle;
        private GUIStyle _taskTitleDone;
        private GUIStyle _taskDesc;
        private GUIStyle _button;
        private GUIStyle _primaryButton;
        private GUIStyle _choice;
        private GUIStyle _choiceActive;
        private GUIStyle _symptom;
        private GUIStyle _symptomActive;
        private GUIStyle _option;
        private GUIStyle _optionActive;
        private GUIStyle _checkOff;
        private GUIStyle _checkOn;
        private GUIStyle _weekTab;
        private GUIStyle _weekTabActive;
        private GUIStyle _dayDay;
        private GUIStyle _dayDate;
        private GUIStyle _dayDateDim;
        private GUIStyle _dayStamp;
        private GUIStyle _stampBadge;
        private GUIStyle _hint;
        private GUIStyle _toast;
        private GUIStyle _input;
        private GUIStyle _warn;
        private GUIStyle _panelStyle;
        private GUIStyle _barStyle;
        private GUIStyle _dayStyle;
        private GUIStyle _daySelectedStyle;
        private GUIStyle _dayTodayStyle;
        private GUIStyle _adviceCardStyle;

        private Texture2D _texPanel;
        private Texture2D _texButton;
        private Texture2D _texCheckOff;
        private Texture2D _texCheckOn;
        private Texture2D _texStamp;
        private Texture2D _texEmergencyCard;
        private Texture2D _texCalendarBase;
        private Texture2D _texDayDefault;
        private Texture2D _texDaySelected;
        private Texture2D _texDayToday;
        private Texture2D _texYellowLeaf;
        private Texture2D _texWiltLeaf;

        private void Awake()
        {
            _eventManager = new EventManager();
            _eventManager.Subscribe(TaskCompletedEventArgs.EventId, OnTaskCompleted);

            _game = new MicroGardenGame(_eventManager, new SystemTimeProvider(), new FileSaveStorage(),
                new JsonUtilitySaveSerializer());
            _game.Boot();
        }

        private void Start()
        {
            _camera = Camera.main;

            GameObject plant = GameObject.Find("盆栽");
            if (plant != null)
            {
                _plantCollider = plant.GetComponent<BoxCollider2D>();
                _stageView = plant.GetComponent<PlantStageView>();
            }

            if (_game.Calendar != null)
            {
                _viewDayIndex = Mathf.Clamp(_game.Calendar.DayIndex, 0, PlantingCalendar.TotalDays - 1);
                if (_stageView != null)
                {
                    _stageView.SetWeek(Mathf.Clamp(_viewDayIndex / 7, 0, 3));
                }
            }

            CalendarPanel panel = FindObjectOfType<CalendarPanel>();
            if (panel != null)
            {
                panel.BindTasks(_game.Tasks);
            }
        }

        private void Update()
        {
            _game.Update(Time.deltaTime, Time.unscaledDeltaTime);

            if (!_game.SaveData.planted || _showEmergency)
            {
                return;
            }

            if (Input.GetMouseButtonDown(0) && !IsPointerOverUi(Input.mousePosition) && IsPlantHit(Input.mousePosition))
            {
                OpenEmergency();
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
            EnsureStyles();

            float bottomHeight = GetBottomBarHeight();

            if (!_game.SaveData.planted)
            {
                DrawSetupModal();
                DrawToast();
                return;
            }

            DrawPlantHint();
            DrawRightPanel(bottomHeight);
            DrawBottomBar(bottomHeight);
            DrawToast();
        }

        // ---------- 右侧面板 ----------

        private void DrawRightPanel(float bottomHeight)
        {
            float width = GetPanelWidth();
            Rect rect = new Rect(Screen.width - width - PanelMargin, PanelMargin, width,
                Screen.height - bottomHeight - PanelMargin * 2f);
            GUI.Box(rect, GUIContent.none, _panelStyle);

            GUILayout.BeginArea(new Rect(rect.x + 18f, rect.y + 14f, rect.width - 36f, rect.height - 28f));
            if (_showEmergency)
            {
                DrawEmergencyPanel();
            }
            else
            {
                DrawTasksPanel();
            }

            GUILayout.EndArea();
        }

        private void DrawTasksPanel()
        {
            int today = _game.TodayIndex;
            bool ended = _game.Calendar != null && _game.Calendar.IsFinished;
            int viewDay = _viewDayIndex < 0 ? today : _viewDayIndex;
            bool isToday = !ended && viewDay == today;
            int viewWeek = Mathf.Clamp(viewDay / 7, 0, 3);

            GUILayout.BeginHorizontal();
            GUILayout.Label(isToday ? "今天做什么" : "第 " + (viewDay + 1) + " 天", _title, GUILayout.Height(32f));
            GUILayout.FlexibleSpace();
            if (!isToday && GUILayout.Button("回到今天", _button, GUILayout.Width(84f), GUILayout.Height(28f)))
            {
                GoToday();
            }

            GUILayout.EndHorizontal();

            string dateText = _game.Calendar == null ? string.Empty : _game.Calendar.GetDate(viewDay).ToString("MM 月 dd 日");
            GUILayout.Label(dateText + " · 第 " + (viewDay + 1) + " 天", _small);
            GUILayout.Space(4f);

            if (ended)
            {
                Rect notice = GUILayoutUtility.GetRect(10f, 46f, GUILayout.ExpandWidth(true));
                Fill(notice, TealLightColor);
                GUI.Label(new Rect(notice.x + 10f, notice.y + 6f, notice.width - 20f, 36f),
                    "4 周计划已结束。仍可翻看记录，也可以查询急救建议。", _body);
            }
            else
            {
                GUILayout.Label(string.Format("第 {0} 周 · {1} · {2}（生长阶段示意）", viewWeek + 1,
                    PhaseName(viewWeek), PlantStageView.GetStageName(viewWeek)), _small);
            }

            GUILayout.Space(6f);

            int completed;
            int total;
            _game.GetDayProgress(viewDay, out completed, out total);

            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format("完成 {0}/{1}", completed, total), _heading);
            GUILayout.FlexibleSpace();
            if (isToday && total > 0 && completed == total)
            {
                Rect stampRect = GUILayoutUtility.GetRect(28f, 28f, GUILayout.Width(28f), GUILayout.Height(28f));
                GUI.DrawTexture(stampRect, _texStamp, ScaleMode.ScaleToFit, true);
                GUILayout.Label("今日达成", _smallRight, GUILayout.Height(28f));
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            _taskScroll = GUILayout.BeginScrollView(_taskScroll, GUILayout.ExpandHeight(true));

            IReadOnlyList<TaskInstance> tasks = _game.GetTasksOfDay(viewDay);
            if (tasks.Count == 0)
            {
                GUILayout.Label(ended ? "这天没有任务记录。" : "今天还没有任务。点画面里的叶片，或打开植物急救。", _body);
            }
            else
            {
                for (int i = 0; i < tasks.Count; i++)
                {
                    DrawTaskRow(tasks[i], isToday);
                    GUILayout.Space(6f);
                }
            }

            GUILayout.EndScrollView();
            GUILayout.Space(8f);

            if (ended)
            {
                GUILayout.Label("今日不在计划内，急救建议不能加入清单。", _small);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("植物急救", _primaryButton, GUILayout.Height(38f)))
            {
                OpenEmergency();
            }

            if (!isToday && GUILayout.Button("回到今天", _button, GUILayout.Width(96f), GUILayout.Height(38f)))
            {
                GoToday();
            }

            GUILayout.EndHorizontal();
            GUILayout.Label(isToday ? "提示：点画面里的叶片也能直接求助。" : "过去与未来日期只读，勾选请回到今天。", _small);
        }

        private void DrawTaskRow(TaskInstance task, bool editable)
        {
            bool completed = task.Status == TaskStatus.Completed;
            bool highlight = _highlightTaskId == task.Definition.Id && Time.unscaledTime < _highlightUntil;

            Rect row = GUILayoutUtility.GetRect(10f, 78f, GUILayout.ExpandWidth(true));
            Fill(row, highlight ? HighlightColor : CardColor);
            Border(row, LineColor);

            float titleWidth = row.width - 58f - (editable ? 0f : 56f);
            GUI.Label(new Rect(row.x + 44f, row.y + 7f, titleWidth, 22f), task.Definition.Title,
                completed ? _taskTitleDone : _taskTitle);
            GUI.Label(new Rect(row.x + 44f, row.y + 30f, row.width - 56f, 42f), task.Definition.Description,
                _taskDesc);

            if (editable)
            {
                if (GUI.Button(new Rect(row.x + 8f, row.y + 25f, 28f, 28f), GUIContent.none,
                        completed ? _checkOn : _checkOff))
                {
                    ToggleTask(task);
                }
            }
            else
            {
                string status = completed ? "已完成" : (task.Status == TaskStatus.Locked ? "未解锁" : "安排");
                GUI.Label(new Rect(row.x + row.width - 58f, row.y + 8f, 50f, 18f), status, _smallRight);
                GUI.Label(new Rect(row.x + 8f, row.y + 25f, 26f, 26f), completed ? "✓" : "·", _smallRight);
            }
        }

        private void ToggleTask(TaskInstance task)
        {
            if (task.Status == TaskStatus.Completed)
            {
                _game.UndoTask(task.Definition.Id);
                return;
            }

            _game.CompleteTask(task.Definition.Id);
        }

        // ---------- 植物急救 ----------

        private void OpenEmergency()
        {
            _showEmergency = true;
            _returnDayIndex = _viewDayIndex;
            _symptom = EmergencySymptom.None;
            _symptomText = string.Empty;
            _emergencyMessage = string.Empty;
            _selectedOptionId = string.Empty;
            _advice = null;
            _emergencyScroll = Vector2.zero;
        }

        private void CloseEmergency()
        {
            _showEmergency = false;
            if (_returnDayIndex >= 0)
            {
                _viewDayIndex = _returnDayIndex;
            }

            _symptom = EmergencySymptom.None;
            _selectedOptionId = string.Empty;
            _advice = null;
        }

        private void DrawEmergencyPanel()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("植物急救", _title, GUILayout.Height(32f));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("返回清单", _button, GUILayout.Width(84f), GUILayout.Height(28f)))
            {
                CloseEmergency();
                return;
            }

            GUILayout.EndHorizontal();
            GUILayout.Label("选一个最明显的症状，或写一句你看到的情况。", _small);
            GUILayout.Space(8f);

            _emergencyScroll = GUILayout.BeginScrollView(_emergencyScroll, GUILayout.ExpandHeight(true));

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("叶子发黄", _symptom == EmergencySymptom.YellowLeaf ? _symptomActive : _symptom,
                    GUILayout.Height(42f)))
            {
                SelectSymptom(EmergencySymptom.YellowLeaf);
            }

            if (GUILayout.Button("叶子蔫了", _symptom == EmergencySymptom.Wilt ? _symptomActive : _symptom,
                    GUILayout.Height(42f)))
            {
                SelectSymptom(EmergencySymptom.Wilt);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            _symptomText = GUILayout.TextField(_symptomText, _input, GUILayout.Height(32f));
            if (GUILayout.Button("识别", _button, GUILayout.Width(64f), GUILayout.Height(32f)))
            {
                DetectSymptom();
            }

            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_emergencyMessage))
            {
                GUILayout.Space(4f);
                GUILayout.Label(_emergencyMessage, _warn);
            }

            if (_symptom != EmergencySymptom.None)
            {
                GUILayout.Space(10f);
                Rect illustration = GUILayoutUtility.GetRect(10f, 94f, GUILayout.ExpandWidth(true));
                Texture2D picture = _symptom == EmergencySymptom.YellowLeaf ? _texYellowLeaf : _texWiltLeaf;
                if (picture != null)
                {
                    GUI.DrawTexture(new Rect(illustration.center.x - 52f, illustration.y, 104f, 94f), picture,
                        ScaleMode.ScaleToFit, true);
                }

                GUILayout.Space(8f);
                Separator();
                GUILayout.Space(8f);
                GUILayout.Label(EmergencyAssistant.GetSymptomName(_symptom) + " · 先确认一件事", _small);
                GUILayout.Label(_game.Assistant.GetQuestion(_symptom), _heading);
                GUILayout.Space(6f);

                IReadOnlyList<EmergencyOption> options = _game.Assistant.GetOptions(_symptom);
                for (int i = 0; i < options.Count; i++)
                {
                    EmergencyOption option = options[i];
                    bool selected = _selectedOptionId == option.Id;
                    if (GUILayout.Button(option.Label, selected ? _optionActive : _option, GUILayout.Height(36f)))
                    {
                        _selectedOptionId = option.Id;
                        _advice = null;
                    }

                    GUILayout.Space(4f);
                }

                GUILayout.Space(6f);
                bool canView = !string.IsNullOrEmpty(_selectedOptionId);
                bool previousEnabled = GUI.enabled;
                GUI.enabled = canView;
                if (GUILayout.Button("查看建议", _primaryButton, GUILayout.Height(36f)))
                {
                    _advice = _game.Assistant.GetAdvice(_symptom, _selectedOptionId);
                }

                GUI.enabled = previousEnabled;

                if (GUILayout.Button("返回重选症状", _button, GUILayout.Height(30f)))
                {
                    _symptom = EmergencySymptom.None;
                    _selectedOptionId = string.Empty;
                    _advice = null;
                }

                if (_advice != null)
                {
                    GUILayout.Space(12f);
                    Rect card = GUILayoutUtility.GetRect(10f, 150f, GUILayout.ExpandWidth(true));
                    GUI.Box(card, GUIContent.none, _adviceCardStyle);
                    GUI.Label(new Rect(card.x + 12f, card.y + 8f, card.width - 24f, 20f), "下一步", _small);
                    GUI.Label(new Rect(card.x + 12f, card.y + 28f, card.width - 24f, 46f), _advice.Action, _heading);
                    GUI.Label(new Rect(card.x + 12f, card.y + 76f, card.width - 24f, 44f), "为什么：" + _advice.Reason,
                        _small);
                    GUI.Label(new Rect(card.x + 12f, card.y + 118f, card.width - 24f, 24f),
                        "将加入今日：" + _advice.TaskTitle, _small);

                    GUILayout.Space(8f);
                    DrawAddAdviceButton();
                }
            }

            GUILayout.EndScrollView();
        }

        private void DrawAddAdviceButton()
        {
            if (!_game.IsTodayInPlan)
            {
                GUILayout.Label("今日不在计划内，不能加入清单。", _warn);
                return;
            }

            if (_game.IsAdviceAddedToday(_advice.Id))
            {
                GUILayout.Label("今日已添加", _small);
                if (GUILayout.Button("查看今日任务", _primaryButton, GUILayout.Height(38f)))
                {
                    _highlightTaskId = _game.GetTodayAdviceTaskId(_advice.Id);
                    _highlightUntil = Time.unscaledTime + 3f;
                    _showEmergency = false;
                    _viewDayIndex = _game.TodayIndex;
                    SetStageForDay(_viewDayIndex);
                }

                return;
            }

            if (GUILayout.Button("加到今天", _primaryButton, GUILayout.Height(38f)))
            {
                string taskId;
                if (_game.AddEmergencyAdviceToToday(_advice, out taskId))
                {
                    _highlightTaskId = taskId;
                    _highlightUntil = Time.unscaledTime + 3f;
                    _showEmergency = false;
                    _viewDayIndex = _game.TodayIndex;
                    SetStageForDay(_viewDayIndex);
                    Toast("已加入今天：" + _advice.TaskTitle);
                }
                else
                {
                    _emergencyMessage = "今天已经有同一条建议了。";
                }
            }
        }

        private void SelectSymptom(EmergencySymptom symptom)
        {
            _symptom = symptom;
            _selectedOptionId = string.Empty;
            _advice = null;
            _emergencyMessage = string.Empty;
        }

        private void DetectSymptom()
        {
            DetectResult result = _game.Assistant.Detect(_symptomText);
            if (result.Ambiguous)
            {
                _emergencyMessage = "同时提到两种症状，先选一个最明显的症状。";
                return;
            }

            if (result.Symptom == EmergencySymptom.None)
            {
                _emergencyMessage = "没太认出来，先选一个最明显的症状。";
                return;
            }

            SelectSymptom(result.Symptom);
        }

        // ---------- 底部四周日历 ----------

        private void DrawBottomBar(float bottomHeight)
        {
            Rect bar = new Rect(PanelMargin, Screen.height - bottomHeight - PanelMargin,
                Screen.width - PanelMargin * 2f, bottomHeight);
            GUI.Box(bar, GUIContent.none, _barStyle);

            float pad = 14f;
            GUILayout.BeginArea(new Rect(bar.x + pad, bar.y + 10f, bar.width - pad * 2f, bar.height - 18f));

            int today = _game.TodayIndex;
            int viewDay = _viewDayIndex < 0 ? today : _viewDayIndex;
            int viewWeek = Mathf.Clamp(viewDay / 7, 0, 3);

            GUILayout.BeginHorizontal();
            GUILayout.Label("4 周日历", _heading, GUILayout.Width(82f), GUILayout.Height(26f));
            for (int week = 0; week < 4; week++)
            {
                if (GUILayout.Button("第 " + (week + 1) + " 周", week == viewWeek ? _weekTabActive : _weekTab,
                        GUILayout.Width(62f), GUILayout.Height(26f)))
                {
                    SelectWeek(week);
                }
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("回到今天", _button, GUILayout.Width(88f), GUILayout.Height(26f)))
            {
                GoToday();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            int weekStart = viewWeek * 7;
            float cellWidth = (bar.width - pad * 2f - 6f * 8f) / 7f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 7; i++)
            {
                int dayIndex = weekStart + i;
                Rect cell = GUILayoutUtility.GetRect(cellWidth, 84f, GUILayout.Width(cellWidth));
                DrawDayCell(cell, dayIndex, today, viewDay);
                if (i < 6)
                {
                    GUILayout.Space(8f);
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawDayCell(Rect cell, int dayIndex, int today, int viewDay)
        {
            bool isToday = dayIndex == today;
            bool isSelected = dayIndex == viewDay;
            bool inPlan = dayIndex >= 0 && dayIndex < PlantingCalendar.TotalDays;

            GUI.Box(cell, GUIContent.none, _dayStyle);
            if (isSelected)
            {
                GUI.Box(cell, GUIContent.none, _daySelectedStyle);
            }

            if (isToday)
            {
                GUI.Box(cell, GUIContent.none, _dayTodayStyle);
            }

            string dayLabel = inPlan ? "第 " + (dayIndex + 1) + " 天" : "—";
            GUI.Label(new Rect(cell.x + 8f, cell.y + 8f, cell.width - 12f, 16f), dayLabel,
                isToday ? _dayDay : _dayDateDim);

            string dateLabel = inPlan && _game.Calendar != null
                ? _game.Calendar.GetDate(dayIndex).ToString("MM-dd")
                : string.Empty;
            GUI.Label(new Rect(cell.x + 8f, cell.y + 26f, cell.width - 12f, 22f), dateLabel,
                isToday ? _dayDate : _dayDateDim);

            if (isToday)
            {
                GUI.Label(new Rect(cell.x + 8f, cell.y + 50f, 40f, 18f), "今天", _dayDay);
            }

            if (inPlan && _game.Calendar != null && dayIndex <= today && _game.IsDayStamped(dayIndex))
            {
                GUI.DrawTexture(new Rect(cell.x + cell.width - 32f, cell.y + 6f, 24f, 24f), _texStamp,
                    ScaleMode.ScaleToFit, true);
            }

            if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
            {
                SelectDay(dayIndex);
            }
        }

        private void SelectWeek(int week)
        {
            int day = Mathf.Clamp(week * 7, 0, PlantingCalendar.TotalDays - 1);
            _viewDayIndex = day;
            SetStageForDay(day);
        }

        private void SelectDay(int dayIndex)
        {
            if (dayIndex < 0 || dayIndex >= PlantingCalendar.TotalDays)
            {
                return;
            }

            _viewDayIndex = dayIndex;
            SetStageForDay(dayIndex);
        }

        private void GoToday()
        {
            int today = _game.TodayIndex;
            if (today < 0)
            {
                today = 0;
            }

            if (today >= PlantingCalendar.TotalDays)
            {
                today = PlantingCalendar.TotalDays - 1;
            }

            _viewDayIndex = today;
            SetStageForDay(today);
        }

        private void SetStageForDay(int dayIndex)
        {
            if (_stageView != null)
            {
                _stageView.SetWeek(Mathf.Clamp(dayIndex / 7, 0, 3));
            }
        }

        // ---------- 首次设置弹窗 ----------

        private void DrawSetupModal()
        {
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.32f));

            float width = Mathf.Min(470f, Screen.width - 60f);
            float height = Mathf.Min(452f, Screen.height - 60f);
            Rect box = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(box, GUIContent.none, _panelStyle);

            GUILayout.BeginArea(new Rect(box.x + 26f, box.y + 20f, box.width - 52f, box.height - 40f));
            GUILayout.Label("窗边小番茄", _title, GUILayout.Height(34f));
            GUILayout.Label("第一次来，先认识你的阳台：选朝向和每天能花的时间，生成从今天起的 28 天计划。", _body);
            GUILayout.Space(10f);

            GUILayout.Label("1. 阳台朝向（影响观察重点）", _heading);
            GUILayout.BeginHorizontal();
            DrawOrientationButton("朝东", "上午光照");
            DrawOrientationButton("朝南", "全天光照");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawOrientationButton("朝西", "下午光照");
            DrawOrientationButton("朝北", "散射光为主");
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.Label("2. 每天能花的时间", _heading);
            GUILayout.BeginHorizontal();
            DrawCareTimeButton("5 分钟", "每天 1 个主任务");
            DrawCareTimeButton("15 分钟", "主任务 + 检查项");
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            bool ready = !string.IsNullOrEmpty(_setupOrientation) && !string.IsNullOrEmpty(_setupCareTime);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = ready;
            if (GUILayout.Button(ready ? "生成 28 天计划" : "选好朝向和时间后生成计划", _primaryButton,
                    GUILayout.Height(46f)))
            {
                _game.SelectOrientation(_setupOrientation);
                _game.SelectCareTime(_setupCareTime);
                _viewDayIndex = _game.TodayIndex;
                SetStageForDay(_viewDayIndex);
                Toast("计划已生成，从今天开始。");
            }

            GUI.enabled = previousEnabled;
            GUILayout.Space(6f);
            GUILayout.Label("生成的计划会保存在本地；之后再进来会直接回到今天。", _small);
            GUILayout.EndArea();
        }

        private void DrawOrientationButton(string orientation, string description)
        {
            bool selected = _setupOrientation == orientation;
            string label = orientation + "\n" + description;
            if (GUILayout.Button(label, selected ? _choiceActive : _choice, GUILayout.Height(58f)))
            {
                _setupOrientation = orientation;
            }
        }

        private void DrawCareTimeButton(string time, string description)
        {
            bool selected = _setupCareTime == time;
            string label = time + "\n" + description;
            if (GUILayout.Button(label, selected ? _choiceActive : _choice, GUILayout.Height(58f)))
            {
                _setupCareTime = time;
            }
        }

        // ---------- 场景提示 ----------

        private void DrawPlantHint()
        {
            if (_camera == null || _plantCollider == null || _showEmergency)
            {
                return;
            }

            Bounds bounds = _plantCollider.bounds;
            Vector3 screen = _camera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y + 0.15f, 0f));
            float x = screen.x - 70f;
            float y = Screen.height - screen.y - 34f;
            Rect hint = new Rect(Mathf.Clamp(x, 8f, Screen.width - 148f), Mathf.Clamp(y, 8f, Screen.height - 40f),
                140f, 26f);
            GUI.Label(hint, "点叶片，向我求助", _hint);
        }

        private void DrawToast()
        {
            if (string.IsNullOrEmpty(_toast) || Time.unscaledTime > _toastUntil)
            {
                return;
            }

            float width = Mathf.Min(420f, Screen.width - 40f);
            Rect rect = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.16f, width, 34f);
            GUI.Label(rect, _toast, _toast);
        }

        private void Toast(string message)
        {
            _toast = message;
            _toastUntil = Time.unscaledTime + 2.6f;
        }

        // ---------- 命中检测 ----------

        private bool IsPointerOverUi(Vector3 mousePosition)
        {
            if (mousePosition.x >= Screen.width - GetPanelWidth() - PanelMargin)
            {
                return true;
            }

            return mousePosition.y <= GetBottomBarHeight() + PanelMargin;
        }

        private bool IsPlantHit(Vector3 mousePosition)
        {
            if (_camera == null || _plantCollider == null)
            {
                return false;
            }

            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(mousePosition.x, mousePosition.y, 10f));
            return _plantCollider.OverlapPoint(new Vector2(world.x, world.y));
        }

        private static float GetPanelWidth()
        {
            return Mathf.Max(PanelMinWidth, Screen.width * 0.3f);
        }

        private static float GetBottomBarHeight()
        {
            return Mathf.Clamp(Screen.height * 0.16f, BottomMinHeight, BottomMaxHeight);
        }

        private static string PhaseName(int week)
        {
            switch (week)
            {
                case 0:
                    return "缓苗期";
                case 1:
                    return "生长期";
                case 2:
                    return "开花期";
                default:
                    return "结果期";
            }
        }

        // ---------- 样式 ----------

        private void EnsureStyles()
        {
            if (_stylesReady)
            {
                return;
            }

            _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "PingFang SC", "Arial" }, 16);
            if (_font == null)
            {
                _font = GUI.skin.font;
            }

            GUI.skin.font = _font;

            _title = MakeLabel(22, InkColor, FontStyle.Bold, false);
            _heading = MakeLabel(16, InkColor, FontStyle.Bold, true);
            _body = MakeLabel(14, InkColor, FontStyle.Normal, true);
            _small = MakeLabel(12, MutedColor, FontStyle.Normal, true);
            _smallRight = MakeLabel(11, MutedColor, FontStyle.Normal, false);
            _smallRight.alignment = TextAnchor.MiddleRight;
            _taskTitle = MakeLabel(14, InkColor, FontStyle.Bold, false);
            _taskTitle.alignment = TextAnchor.UpperLeft;
            _taskTitleDone = MakeLabel(14, DimColor, FontStyle.Normal, false);
            _taskTitleDone.alignment = TextAnchor.UpperLeft;
            _taskDesc = MakeLabel(11, MutedColor, FontStyle.Normal, true);
            _taskDesc.alignment = TextAnchor.UpperLeft;
            _warn = MakeLabel(12, TomatoColor, FontStyle.Normal, true);

            _texPanel = LoadTexture("MicroGarden/Art/UI/PanelTask");
            _texButton = LoadTexture("MicroGarden/Art/UI/ButtonBase");
            _texCheckOff = LoadTexture("MicroGarden/Art/UI/CheckOff");
            _texCheckOn = LoadTexture("MicroGarden/Art/UI/CheckOn");
            _texStamp = LoadTexture("MicroGarden/Art/UI/StampLeaf");
            _texEmergencyCard = LoadTexture("MicroGarden/Art/UI/EmergencyCard");
            _texCalendarBase = LoadTexture("MicroGarden/Art/Calendar/CalendarBase");
            _texDayDefault = LoadTexture("MicroGarden/Art/Calendar/DayDefault");
            _texDaySelected = LoadTexture("MicroGarden/Art/Calendar/DaySelected");
            _texDayToday = LoadTexture("MicroGarden/Art/Calendar/DayToday");
            _texYellowLeaf = LoadTexture("MicroGarden/Art/Emergency/YellowLeaf");
            _texWiltLeaf = LoadTexture("MicroGarden/Art/Emergency/WiltLeaf");

            _panelStyle = MakeBoxStyle(_texPanel, 36, PaperColor);
            _barStyle = MakeBoxStyle(_texCalendarBase, 30, PaperColor);
            _adviceCardStyle = MakeBoxStyle(_texEmergencyCard, 28, CardColor);
            _dayStyle = MakeBoxStyle(_texDayDefault, 34, CardColor);
            _daySelectedStyle = MakeBoxStyle(_texDaySelected, 34, TealLightColor);
            _dayTodayStyle = MakeBoxStyle(_texDayToday, 34, Color.clear);

            _button = MakeArtButton(13, InkColor, _texButton, Color.white, new Color(0.97f, 0.97f, 0.94f, 1f),
                new Color(0.9f, 0.94f, 0.9f, 1f));
            _primaryButton = MakeArtButton(15, Color.white, _texButton, new Color(0.42f, 0.72f, 0.6f, 1f),
                new Color(0.36f, 0.66f, 0.55f, 1f), new Color(0.3f, 0.58f, 0.48f, 1f));
            _choice = MakeArtButton(13, InkColor, _texButton, Color.white, new Color(0.97f, 0.97f, 0.94f, 1f),
                new Color(0.9f, 0.94f, 0.9f, 1f));
            _choiceActive = MakeArtButton(13, Color.white, _texButton, new Color(0.42f, 0.72f, 0.6f, 1f),
                new Color(0.36f, 0.66f, 0.55f, 1f), new Color(0.3f, 0.58f, 0.48f, 1f));
            _symptom = MakeArtButton(14, TomatoColor, _texButton, Color.white, new Color(1f, 0.95f, 0.92f, 1f),
                new Color(1f, 0.9f, 0.86f, 1f));
            _symptomActive = MakeArtButton(14, Color.white, _texButton, new Color(0.9f, 0.5f, 0.4f, 1f),
                new Color(0.84f, 0.44f, 0.34f, 1f), new Color(0.76f, 0.36f, 0.26f, 1f));
            _option = MakeArtButton(13, InkColor, _texButton, Color.white, new Color(0.95f, 0.97f, 0.94f, 1f),
                new Color(0.88f, 0.94f, 0.9f, 1f));
            _option.alignment = TextAnchor.MiddleLeft;
            _option.padding = new RectOffset(18, 18, 6, 6);
            _optionActive = MakeArtButton(13, Color.white, _texButton, new Color(0.42f, 0.72f, 0.6f, 1f),
                new Color(0.36f, 0.66f, 0.55f, 1f), new Color(0.3f, 0.58f, 0.48f, 1f));
            _optionActive.alignment = TextAnchor.MiddleLeft;
            _optionActive.padding = new RectOffset(18, 18, 6, 6);

            _checkOff = MakeIconButton(_texCheckOff);
            _checkOn = MakeIconButton(_texCheckOn);

            _weekTab = MakeArtButton(12, MutedColor, _texButton, Color.white, new Color(0.96f, 0.98f, 0.95f, 1f),
                new Color(0.9f, 0.94f, 0.9f, 1f));
            _weekTabActive = MakeArtButton(12, Color.white, _texButton, new Color(0.42f, 0.72f, 0.6f, 1f),
                new Color(0.36f, 0.66f, 0.55f, 1f), new Color(0.3f, 0.58f, 0.48f, 1f));

            _dayDay = MakeLabel(11, TomatoColor, FontStyle.Bold, false);
            _dayDate = MakeLabel(13, InkColor, FontStyle.Bold, false);
            _dayDateDim = MakeLabel(13, MutedColor, FontStyle.Normal, false);

            _hint = MakeLabel(12, Color.white, FontStyle.Bold, false);
            _hint.alignment = TextAnchor.MiddleCenter;
            _hint.normal.background = MakeTexture(new Color(0.235f, 0.549f, 0.443f, 0.95f));

            _toast = MakeLabel(14, Color.white, FontStyle.Bold, false);
            _toast.alignment = TextAnchor.MiddleCenter;
            _toast.normal.background = MakeTexture(TomatoColor);

            _input = new GUIStyle(GUI.skin.textField);
            _input.font = _font;
            _input.fontSize = 13;
            _input.padding = new RectOffset(8, 8, 4, 4);

            _stylesReady = true;
        }

        private GUIStyle MakeLabel(int size, Color color, FontStyle fontStyle, bool wordWrap)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.font = _font;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.normal.textColor = color;
            style.wordWrap = wordWrap;
            style.richText = true;
            return style;
        }

        private GUIStyle MakeArtButton(int size, Color textColor, Texture2D source, Color normalTint,
            Color hoverTint, Color activeTint)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.font = _font;
            style.fontSize = size;
            style.normal.background = TintTexture(source, normalTint);
            style.hover.background = TintTexture(source, hoverTint);
            style.active.background = TintTexture(source, activeTint);
            style.normal.textColor = textColor;
            style.hover.textColor = textColor;
            style.active.textColor = textColor;
            style.border = new RectOffset(28, 28, 26, 26);
            style.padding = new RectOffset(14, 14, 8, 8);
            style.alignment = TextAnchor.MiddleCenter;
            style.richText = true;
            return style;
        }

        private static GUIStyle MakeBoxStyle(Texture2D texture, int border, Color fallback)
        {
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.normal.background = texture != null ? texture : MakeTexture(fallback);
            style.border = new RectOffset(border, border, border, border);
            return style;
        }

        private GUIStyle MakeIconButton(Texture2D texture)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.normal.background = texture != null ? texture : MakeTexture(CardColor);
            style.hover.background = style.normal.background;
            style.active.background = style.normal.background;
            style.border = new RectOffset(0, 0, 0, 0);
            style.padding = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private static Texture2D LoadTexture(string path)
        {
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogWarning("[微菜园] 缺少贴图：" + path);
            }

            return texture;
        }

        private static Texture2D TintTexture(Texture2D source, Color tint)
        {
            if (source == null)
            {
                return MakeTexture(tint);
            }

            try
            {
                Color32[] pixels = source.GetPixels32();
                Color32[] tinted = new Color32[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 pixel = pixels[i];
                    tinted[i] = new Color32((byte)(pixel.r * tint.r), (byte)(pixel.g * tint.g),
                        (byte)(pixel.b * tint.b), (byte)(pixel.a * tint.a));
                }

                Texture2D texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                texture.SetPixels32(tinted);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;
                return texture;
            }
            catch (Exception)
            {
                return MakeTexture(tint);
            }
        }

        private static Texture2D MakeTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void Border(Rect rect, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, 1f), color);
            Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
            Fill(new Rect(rect.x, rect.y, 1f, rect.height), color);
            Fill(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
        }

        private static void Separator()
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true));
            Fill(rect, LineColor);
        }
    }
}
