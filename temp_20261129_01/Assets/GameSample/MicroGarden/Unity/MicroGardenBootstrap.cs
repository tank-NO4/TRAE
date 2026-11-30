using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Event;
using GameFramework.Save;
using GameFramework.Task;
using GameFramework.Time;
using MicroGarden.Scene;
using UnityEngine;
using DeviceApplication = UnityEngine.Device.Application;
using Screen = UnityEngine.Device.Screen;

namespace GameSample.MicroGarden.Unity
{
    /// <summary>
    /// 全新手绘手账本任务系统（大弹窗版 + 底部小工具栏交互）：
    /// 1. 弹窗大幅度做大，自适应屏幕比例（占据约 88% 宽度与 90% 高度），气派舒展；
    /// 2. 屏幕下方常驻「阳台小工具栏」（浇水壶、修枝剪、小铲子、放大镜、手账本），点击小工具即可真实使用打理；
    /// 3. 任务卡片左侧的小工具图标做成可点击交互，点击小工具即可直接使用并强制推进完成任务；
    /// 4. 居中大弹窗手账本，带半透明暗色遮罩，右侧活页装订环、顶部木匾悬挂、左侧凸出书签标签，点击右上角 ✖ 或外部遮罩均可关闭；
    /// 5. 纯 C# 原生渲染，零外部包依赖，100% 离线独立运行！
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MicroGardenBootstrap : MonoBehaviour
    {
        // ---------- 调色板（温馨手绘治愈风） ----------
        private static readonly Color PaperColor = new Color(0.976f, 0.953f, 0.898f, 1f);       // 纸张底色
        private static readonly Color CardBgColor = new Color(1f, 0.995f, 0.98f, 1f);          // 任务条目纯白底
        private static readonly Color CardBorderColor = new Color(0.85f, 0.79f, 0.70f, 1f);     // 卡片柔和边框
        private static readonly Color TealColor = new Color(0.235f, 0.549f, 0.443f, 1f);         // 青绿色（主强调/打理）
        private static readonly Color TealLightColor = new Color(0.88f, 0.94f, 0.89f, 1f);      // 浅青绿（激活书签）
        private static readonly Color TomatoColor = new Color(0.88f, 0.32f, 0.20f, 1f);        // 番茄红（重点/关闭纽扣）
        private static readonly Color OrangeBtnColor = new Color(0.94f, 0.54f, 0.22f, 1f);     // 活力暖橙（打理按钮）
        private static readonly Color InkDark = new Color(0.20f, 0.17f, 0.14f, 1f);             // 墨黑正文
        private static readonly Color MutedBrown = new Color(0.48f, 0.43f, 0.38f, 1f);          // 灰褐说明文字
        private static readonly Color DoneGrey = new Color(0.60f, 0.58f, 0.54f, 1f);            // 完成灰

        // ---------- 游戏核心服务 ----------
        private EventManager _eventManager;
        private MicroGardenGame _game;
        private const float ReferenceWidth = 1280f;
        private const float ReferenceHeight = 720f;
        private const float NotebookTabWidth = 116f;
        private const int ToolCount = 6;
        private Camera _camera;
        private Rect _safeArea;
        private Rect _gardenViewport;
        private bool _gardenAspectApplied;
        private Vector2 _layoutSize;
        private Vector2 _layoutOrigin;
        private float _layoutScale = 1f;
        private Rect _notebookScrollRect;
        private int _scrollRectTab = -1;
        private Vector2 _scrollStart;
        private bool _wateringSelected;
        private float _wateringStart = -1f;
        private Texture2D _wetSoil, _drySoil;
        private bool _inspectWiltSoil;
        private bool _scrollPressed;
        private bool _scrollDragging;
        private Collider2D _plantCollider;
        private PlantStageView _stageView;

        // ---------- 底部工具栏布局参数（随时在此或 Inspector 中调整工具位置与大小） ----------
        [Header("底部小工具栏位置配置（可在 Inspector 或代码中自由微调）")]
        [Tooltip("距离屏幕底部的偏移像素（数值越大，工具栏越往上抬）")]
        public float toolBarOffsetY = 14f;
        [Tooltip("水平中心偏移像素（正数偏右，负数偏左，0为绝对水平居中）")]
        public float toolBarOffsetX = 0f;
        [Tooltip("单个小工具按钮的宽度")]
        public float toolBtnWidth = 84f;
        [Tooltip("单个小工具按钮的高度")]
        public float toolBtnHeight = 88f;
        [Tooltip("各个小工具之间的水平间距")]
        public float toolSpacing = 18f;

        // ---------- 手账弹窗状态 ----------
        private bool _notebookOpen = false;      // 手账大弹窗是否打开（默认关闭，点击调出按钮或底部小工具才弹出）
        private int _currentTab = 0;             // 0: 今日打理, 1: 四周日历, 2: 植物急救
        private int _viewDayIndex = -1;
        private Texture2D _beeIcon, _mothIcon, _fruitIcon;
        private Texture2D[] _milestoneImages;
        private SunCycle _visitorSun;
        private float _visitorClock;
        private bool _visitorCollected;
        private string _nicknameDraft;
        private int _viewWeek = 0;
        private Vector2 _taskScrollPos;
        private Vector2 _emergencyScrollPos;
        private EmergencyTaskSaveData _focusedReminder;
        private EmergencyTaskSaveData _editingReminder;
        private string _reminderDraft;
        private int _heightDraft = -1;
        private string _heightDay;
        private bool _rulerOpen;
        private GUIStyle _controlCaption;
        private Rect _rulerBounds, _reminderBounds;
        private string _expandedDetailTaskId = string.Empty;

        // ---------- 首次设置向导临时状态 ----------
        private string _setupOrientation = string.Empty;
        private string _setupCareTime = string.Empty;

        // ---------- 植物急救临时状态 ----------
        private EmergencySymptom _symptom = EmergencySymptom.None;
        private string _selectedOptionId = string.Empty;
        private EmergencyAdvice _currentAdvice;
        private string _emergencyTipMessage = string.Empty;

        // ---------- 动态视觉反馈（水花/剪刀/铲子特效） ----------
        private string _activeFxType = string.Empty;
        private float _activeFxTimer = 0f;
        private const float FxDuration = 1.3f;

        // ---------- 浮动提示（Toast） ----------
        private string _toastMessage = string.Empty;
        private float _toastTimer = 0f;

        // ---------- 美术资源与样式缓存 ----------
        private bool _stylesReady;
        private Font _font;
        private Texture2D _texPanel;
        private Texture2D _texButton;
        private Texture2D _texStamp;
        private Texture2D _texEmergencyCard;
        private Texture2D _texCalendarBase;
        private Texture2D _texDayDefault;
        private Texture2D _texDaySelected;
        private Texture2D _texDayToday;
        private Texture2D _texWeekTab;
        private Texture2D _texYellowLeaf;
        private Texture2D _texWiltLeaf;
        private Texture2D _texArrowPrev;
        private Texture2D _texArrowNext;
        private Texture2D _texWateringCan;
        private Texture2D _texPruner;
        private Texture2D _texTrowel;
        private Texture2D _texRake;
        private Texture2D _texSprayer;
        private Texture2D _texWaterDrop;
        private Texture2D _texWaterRipple;
        private Texture2D _texMarkLeafRing;
        private Texture2D _texMarkSoilRing;

        private GUIStyle _styleNotebookPanel;
        private GUIStyle _styleNotebookTitle;
        private GUIStyle _styleTaskTitle;
        private GUIStyle _styleTaskTitleDone;
        private GUIStyle _styleDetailText;
        private GUIStyle _styleSectionHeader;
        private GUIStyle _styleSmallBrown;
        private GUIStyle _stylePageInfo;
        private GUIStyle _styleTabNormal;
        private GUIStyle _styleTabActive;
        private GUIStyle _styleActionBtn;
        private GUIStyle _styleActionBtnOrange;
        private GUIStyle _styleStampText;
        private GUIStyle _styleCloseBtn;
        private GUIStyle _styleLinkBtn;
        private GUIStyle _styleToolBtn;
        private GUIStyle _styleToast;

        private void Awake()
        {
            _eventManager = new EventManager();
            SystemTimeProvider timeProvider = new SystemTimeProvider();
            FileSaveStorage storage = new FileSaveStorage();
            JsonUtilitySaveSerializer serializer = new JsonUtilitySaveSerializer();

            _game = new MicroGardenGame(_eventManager, timeProvider, storage, serializer);
            _eventManager.Subscribe(TaskCompletedEventArgs.EventId, OnTaskCompleted);

            _game.Boot();
            _visitorSun = FindObjectOfType<SunCycle>();
            if (_visitorSun != null) _visitorSun.DayElapsed += OnGardenDayElapsed;

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = FindObjectOfType<Camera>();
            }

            _stageView = GetPlantStageView();
            _plantCollider = GetPlantCollider();

            if (_game.Calendar != null)
            {
                _viewDayIndex = Mathf.Clamp(_game.TodayIndex, 0, PlantingCalendar.TotalDays - 1);
                _viewWeek = Mathf.Clamp(_viewDayIndex / 7, 0, 3);
                SetStageForDay(_viewDayIndex);
            }

            // 联动 3D 场景日历
            CalendarPanel panel = FindObjectOfType<CalendarPanel>();
            if (panel != null)
            {
                panel.BindTasks(_game.Tasks);
            }

            // 检查当前是否有未完成的黄叶急救任务，有则展现发黄病征
            SyncPlantHealthWithEmergencyTasks();

            _notebookOpen = false;
        }

        private void SyncPlantHealthWithEmergencyTasks()
        {
            PlantStageView view = GetPlantStageView();
            if (view == null || _game == null || _game.Tasks == null || _game.Tasks.Tasks == null) return;

            IReadOnlyList<TaskInstance> list = _game.Tasks.Tasks;
            bool hasUncompletedYellowTask = false;
            for (int i = 0; i < list.Count; i++)
            {
                TaskInstance t = list[i];
                if (t.Status != TaskStatus.Completed &&
                    (t.Definition.Title.Contains("黄叶") || t.Definition.Id.Contains("yellow")))
                {
                    hasUncompletedYellowTask = true;
                    break;
                }
            }

            if (hasUncompletedYellowTask)
            {
                view.SetYellowing(true);
            }
        }

        private void Update()
        {
            _game.Update(Time.deltaTime, Time.unscaledDeltaTime);
            if (_game.SaveData.planted && !_notebookOpen)
            {
                _visitorClock += Time.unscaledDeltaTime;
                if (_visitorClock >= 32f)
                {
                    _visitorClock = 0f;
                    _visitorCollected = false;
                }
            }

            // 更新特效倒计时
            if (_activeFxTimer > 0f)
            {
                _activeFxTimer -= Time.deltaTime;
                if (_activeFxTimer <= 0f)
                {
                    _activeFxType = string.Empty;
                }
            }

            // 更新 Toast 倒计时
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f)
                {
                    _toastMessage = string.Empty;
                }
            }

            // ESC 键关闭手账弹窗
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_notebookOpen)
                {
                    _notebookOpen = false;
                }
            }

            // 键盘快捷键快进/退回日期（方便测试 28 天植物生长全程）：[ 退回，] 快进
            if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.Equals))
            {
                AdvanceDay();
            }
            else if (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.Minus))
            {
                PreviousDay();
            }

            UpdateScreenLayout();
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

        private void OnGardenDayElapsed()
        {
            if (_game.SaveData.planted && _game.TodayIndex < PlantingCalendar.TotalDays - 1)
                AdvanceDay();
        }

        private void OnDestroy()
        {
            if (_visitorSun != null) _visitorSun.DayElapsed -= OnGardenDayElapsed;
            if (_eventManager != null)
            {
                _eventManager.Shutdown();
            }
        }

        private void OnTaskCompleted(object sender, GameFrameworkEventArgs e)
        {
            TaskCompletedEventArgs args = e as TaskCompletedEventArgs;
            if (args != null)
            {
                ShowToast("打理完成！已盖章达成：" + args.TaskId);
            }
        }

        // ==========================================
        // 核心绘制入口
        // ==========================================
        private void UpdateScreenLayout()
        {
            float width = Mathf.Max(1, Screen.width);
            float height = Mathf.Max(1, Screen.height);
            Rect safeArea = Screen.safeArea;
            bool mobile = DeviceApplication.isMobilePlatform;
            if (!mobile || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                safeArea = new Rect(0f, 0f, width, height);
            }

            _safeArea = safeArea;
            _layoutOrigin = new Vector2(safeArea.xMin, height - safeArea.yMax);
            float fit = Mathf.Min(safeArea.width / ReferenceWidth, safeArea.height / ReferenceHeight);
            _layoutScale = mobile ? fit : Mathf.Min(1f, fit);
            _layoutSize = safeArea.size / _layoutScale;

            // 把 16:9 的场景完整放进安全区。工具栏仍可使用整个安全区。
            _gardenViewport = new Rect(0f, 0f, width, height);
            if (mobile)
            {
                Vector2 size = new Vector2(ReferenceWidth, ReferenceHeight) * fit;
                _gardenViewport = new Rect(safeArea.center - size * 0.5f, size);
            }

            if (_camera != null)
            {
                Rect viewport = new Rect(_gardenViewport.x / width, _gardenViewport.y / height,
                    _gardenViewport.width / width, _gardenViewport.height / height);
                if (_camera.rect != viewport)
                {
                    _camera.rect = viewport;
                }

                if (mobile && !_gardenAspectApplied)
                {
                    _camera.aspect = ReferenceWidth / ReferenceHeight;
                    _gardenAspectApplied = true;
                }
                else if (!mobile && _gardenAspectApplied)
                {
                    _camera.ResetAspect();
                    _gardenAspectApplied = false;
                }
            }
        }

        private void OnGUI()
        {
            UpdateScreenLayout();
            EnsureStyles();

            if (DeviceApplication.isMobilePlatform)
            {
                DrawGardenMargins();
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = previousMatrix * Matrix4x4.TRS(
                new Vector3(_layoutOrigin.x, _layoutOrigin.y, 0f), Quaternion.identity,
                new Vector3(_layoutScale, _layoutScale, 1f));
            try
            {
                DrawInterface();
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private void DrawGardenMargins()
        {
            float width = Screen.width;
            float height = Screen.height;
            float left = _gardenViewport.xMin;
            float right = _gardenViewport.xMax;
            float top = height - _gardenViewport.yMax;
            float bottom = height - _gardenViewport.yMin;
            Color color = _camera != null ? _camera.backgroundColor : PaperColor;
            Fill(new Rect(0f, 0f, width, top), color);
            Fill(new Rect(0f, bottom, width, height - bottom), color);
            Fill(new Rect(0f, top, left, bottom - top), color);
            Fill(new Rect(right, top, width - right, bottom - top), color);
        }

        private Rect FullScreenLayoutRect()
        {
            return new Rect(-_layoutOrigin / _layoutScale,
                new Vector2(Screen.width, Screen.height) / _layoutScale);
        }

        private Vector2 ScreenToLayout(Vector2 point)
        {
            return (new Vector2(point.x, Screen.height - point.y) - _layoutOrigin) / _layoutScale;
        }

        private Vector2 LayoutToScreen(Vector2 point)
        {
            Vector2 screenPoint = _layoutOrigin + point * _layoutScale;
            return new Vector2(screenPoint.x, Screen.height - screenPoint.y);
        }

        private void DrawInterface()
        {

            // 1. 首次进入向导弹窗（只有第一次未选朝向时居中弹出）
            if (!_game.SaveData.planted)
            {
                DrawSetupModal();
                DrawToast();
                return;
            }

            _rulerBounds = _reminderBounds = Rect.zero;
            if (!_notebookOpen && !_wateringSelected)
            {
                DrawPotJournal();
                if (!_notebookOpen && !_rulerOpen) DrawBalconyDiscoveries();
            }
            DrawWateringGesture();
            Event evt = Event.current;
            if (!_notebookOpen && evt.type == EventType.MouseDown && evt.button == 0
                && !_rulerBounds.Contains(evt.mousePosition) && !_reminderBounds.Contains(evt.mousePosition)
                && !GetRightControlsRect().Contains(evt.mousePosition)
                && !GetToolBarRect().Contains(evt.mousePosition))
            {
                Vector2 screenPoint = LayoutToScreen(evt.mousePosition);
                if (_safeArea.Contains(screenPoint) && _gardenViewport.Contains(screenPoint)
                    && IsPlantHit(screenPoint))
                {
                    OpenEmergencyTab();
                    ShowToast("已为您翻开【植物急救】手账页！");
                    evt.Use();
                }
            }

            // 手账打开时，遮罩拦截下方按钮和盆栽的点按。
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !_notebookOpen;
            try
            {
                DrawFloatingNotebookButton();
                DrawBottomToolBar();
            }
            finally
            {
                GUI.enabled = wasEnabled;
            }

            DrawPlantFx();
            if (_notebookOpen)
            {
                DrawBigNotebookModal();
            }
            else
            {
                _scrollPressed = false;
                _scrollDragging = false;
                _scrollRectTab = -1;
            }
            DrawToast();
        }

        // ==========================================
        // 1. 右上角常驻手账调出按钮
        // ==========================================
        private void DrawFloatingNotebookButton()
        {
            int today = _game.TodayIndex;
            int completed, total;
            _game.GetDayProgress(today, out completed, out total);

            Rect controls = GetRightControlsRect();
            float btnW = controls.width;
            float rightX = controls.x;
            Rect btnRect = new Rect(rightX, controls.y, btnW, 64f);
            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = _notebookOpen ? OrangeBtnColor : Color.white;

            string btnText = _notebookOpen ? "✕ 收起手账" : string.Format(" 养护手账 [{0}/{1}]", completed, total);
            if (DrawPaperButton(btnRect, btnText))
            {
                _notebookOpen = !_notebookOpen;
            }
            GUI.backgroundColor = oldBg;

            // 若弹窗未展开，旁边配一个植物急救快速调出按钮与太阳光影切换按钮
            if (!_notebookOpen)
            {
                Rect emBtnRect = new Rect(rightX, btnRect.yMax + 10f, btnW, 60f);
                if (DrawPaperButton(emBtnRect, "植物急救"))
                {
                    OpenEmergencyTab();
                }

                Rect sunBtnRect = new Rect(rightX, emBtnRect.yMax + 8f, btnW, 60f);
                if (DrawPaperButton(sunBtnRect, "切换日照"))
                {
                    CycleSunTime();
                }

                PlantStageView view = GetPlantStageView();
                bool isYellow = view != null && view.IsYellow;
                Rect yellowBtnRect = new Rect(rightX, sunBtnRect.yMax + 8f, btnW, 60f);
                GUI.backgroundColor = isYellow ? new Color(1f, 0.88f, 0.45f, 1f) : Color.white;
                string leafStatusText = isYellow ? "黄叶 · 切为绿叶" : "绿叶 · 切为黄叶";
                if (DrawPaperButton(yellowBtnRect, leafStatusText))
                {
                    if (view != null)
                    {
                        view.SetYellowing(!isYellow);
                        if (!isYellow)
                        {
                            ShowToast("🍂 叶子变黄了！植株整体泛黄，下部挂有发黄老叶");
                        }
                        else
                        {
                            ShowToast("🌱 叶片恢复健康！由黄变绿，翠绿生机盎然");
                        }
                    }
                }
                GUI.backgroundColor = oldBg;

                // ---------- 日期推进/退回控制（Android 触屏 & 便捷体验） ----------
                string curDateText = _game.Calendar == null ? "" : _game.Calendar.GetDate(today).ToString("MM/dd");
                float halfW = (btnW - 6f) * 0.5f;
                float dayY = yellowBtnRect.yMax + 8f;

                Rect prevDayRect = new Rect(rightX, dayY, halfW, 60f);
                Rect nextDayRect = new Rect(rightX + halfW + 6f, dayY, halfW, 60f);

                GUI.backgroundColor = CardBgColor;
                if (DrawPaperButton(prevDayRect, "上一天"))
                {
                    PreviousDay();
                }

                GUI.backgroundColor = TealColor;
                if (DrawPaperButton(nextDayRect, "下一天"))
                {
                    AdvanceDay();
                }
                GUI.backgroundColor = oldBg;

                // 当前种植第几天状态按钮（点击直接翻开四周日历手账）
                Rect dateTagRect = new Rect(rightX, prevDayRect.yMax + 6f, btnW, 56f);
                GUI.backgroundColor = new Color(0.96f, 0.94f, 0.90f, 0.95f);
                if (DrawPaperButton(dateTagRect, string.Format("种植第 {0} 天 ({1})", today + 1, curDateText)))
                {
                    OpenCalendarTab();
                }
                GUI.backgroundColor = oldBg;
            }
        }

        public void AdvanceDay()
        {
            _game.AdvanceDay();
            _viewDayIndex = _game.TodayIndex;
            _viewWeek = Mathf.Clamp(_viewDayIndex / 7, 0, 3);
            SetStageForDay(_viewDayIndex);
            ShowToast(string.Format("⏩ 已快进至种植第 {0} 天！", _game.TodayIndex + 1));
        }

        public void PreviousDay()
        {
            _game.PreviousDay();
            _viewDayIndex = _game.TodayIndex;
            _viewWeek = Mathf.Clamp(_viewDayIndex / 7, 0, 3);
            SetStageForDay(_viewDayIndex);
            ShowToast(string.Format("⏪ 已返回种植第 {0} 天！", _game.TodayIndex + 1));
        }

        private int _sunCycleIndex = 0;
        public void CycleSunTime()
        {
            SunCycle sun = FindObjectOfType<SunCycle>();
            if (sun == null) return;
            _sunCycleIndex = (_sunCycleIndex + 1) % 4;
            switch (_sunCycleIndex)
            {
                case 0:
                    sun.SetMorning();
                    ShowToast("🌅 切换至：清晨日出（朝霞微光、晨曦拂面）");
                    break;
                case 1:
                    sun.SetNoon();
                    ShowToast("☀️ 切换至：正午暖阳（金光流淌、日照正浓）");
                    break;
                case 2:
                    sun.SetSunset();
                    ShowToast("🌇 切换至：傍晚日落（暮色熔金、晚霞映窗）");
                    break;
                case 3:
                    sun.SetNight();
                    ShowToast("🌙 切换至：静谧月夜（幽蓝星空、微风晚安）");
                    break;
            }
        }

        // ==========================================
        // 2. 屏幕底部常驻「阳台小工具栏」（参考图核心：点击小工具能真实使用打理！）
        // ==========================================
        private void DrawBottomToolBar()
        {
            // 底部悬浮排列 5 个园艺小工具：浇水壶、修枝剪、小铲子、观察放大镜、养护手账
            float toolW = toolBtnWidth;
            float toolH = toolBtnHeight;
            float spacing = toolSpacing;
            Rect barRect = GetToolBarRect();

            // 工具栏底板（圆角托盘）
            if (_texCalendarBase != null)
            {
                GUI.DrawTexture(barRect, _texCalendarBase, ScaleMode.StretchToFill, true);
            }
            else
            {
                Fill(barRect, new Color(0.98f, 0.95f, 0.90f, 0.94f));
                Border(barRect, CardBorderColor);
            }

            float startX = barRect.x + 22f;
            float iconY = barRect.y + 8f;

            // 1. 浇水壶小工具
            DrawSingleToolButton(new Rect(startX, iconY, toolW, toolH), _texWateringCan, _wateringSelected ? "收起水壶" : "浇水", () =>
            {
                _wateringSelected = !_wateringSelected;
                _wateringStart = -1f;
                if (_wateringSelected) ShowToast("按住盆土一秒，再松手浇水");
            });

            // 2. 修枝剪小工具
            DrawSingleToolButton(new Rect(startX + (toolW + spacing), iconY, toolW, toolH), _texPruner, "打杈", () =>
            {
                _game.Prune();
                TriggerVisualFx("prune");
                PlantStageView view = GetPlantStageView();
                if (view != null && view.IsYellow)
                {
                    view.SetYellowing(false);
                    ShowToast("✂️ 拿起了修枝剪，摘除下部发黄老叶，番茄叶片恢复鲜绿！");
                }
                else
                {
                    TryAutoCompleteMatchingTodayTask(104, "✂️ 拿起了修枝剪，摘除植株弱枝侧芽，小番茄更挺拔了！");
                }
            });

            // 3. 园艺铲小工具
            DrawSingleToolButton(new Rect(startX + (toolW + spacing) * 2f, iconY, toolW, toolH), _texTrowel, "施肥", () =>
            {
                _game.Fertilize();
                TriggerVisualFx("fertilize");
                TryAutoCompleteMatchingTodayTask(103, "🥄 拿起了园艺铲松土施肥，番茄根系吸收更充足！");
            });

            // 4. 观察放大镜小工具
            DrawSingleToolButton(new Rect(startX + (toolW + spacing) * 3f, iconY, toolW, toolH), _texStamp, "观察", () =>
            {
                _game.Observe();
                TriggerVisualFx("observe");
                TryAutoCompleteMatchingTodayTask(102, "🔍 仔细观察了番茄植株，新叶挺立舒展，长势良好！");
            });

            DrawSingleToolButton(new Rect(startX + (toolW + spacing) * 4f, iconY, toolW, toolH), _texRake, "松土", () =>
            {
                _game.LoosenSoil();
                TriggerVisualFx("loosen");
                TryAutoCompleteMatchingTodayTask(MicroGardenEventIds.LoosenSoil, "已轻轻耙松表土。");
            });

            // 养护手账小工具（一键调出/收起手账弹窗）
            DrawSingleToolButton(new Rect(startX + (toolW + spacing) * 5f, iconY, toolW, toolH), _texPanel, "手账", () =>
            {
                _notebookOpen = !_notebookOpen;
            });
        }

        private void DrawSingleToolButton(Rect rect, Texture2D icon, string toolName, Action onUse)
        {
            // 工具外圈按钮底框
            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = CardBgColor;
            if (GUI.Button(rect, GUIContent.none, _styleToolBtn))
            {
                if (onUse != null)
                {
                    onUse();
                }
            }
            GUI.backgroundColor = oldBg;

            // 工具图标
            if (icon != null)
            {
                Rect iconRect = new Rect(rect.x + 15f, rect.y + 6f, rect.width - 30f, rect.height - 36f);
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
            }

            // 工具名小标签
            Rect labelRect = new Rect(rect.x, rect.yMax - 26f, rect.width, 22f);
            GUI.Label(labelRect, toolName, _stylePageInfo);
        }

        // ==========================================
        // 3. 大尺寸手账大弹窗（弹窗做大！适配屏幕高宽）
        // ==========================================
        private void DrawBigNotebookModal()
        {
            Fill(FullScreenLayoutRect(), new Color(0f, 0f, 0f, 0.52f));

            float tabW = NotebookTabWidth;
            float modalW = Mathf.Min(_layoutSize.x * 0.88f, 1220f);
            float modalH = Mathf.Min(_layoutSize.y * 0.90f, 860f);
            float modalX = Mathf.Max(tabW + 10f, (_layoutSize.x - modalW) * 0.5f + tabW * 0.45f);
            float modalY = (_layoutSize.y - modalH) * 0.5f;
            modalW = Mathf.Min(modalW, _layoutSize.x - modalX - 20f);
            Rect modalRect = new Rect(modalX, modalY, modalW, modalH);

            HandleNotebookSwipe();

            // 点击外部遮罩直接收起手账
            if (Event.current.type == EventType.MouseDown)
            {
                Rect hitZone = new Rect(modalX - tabW - 4f, modalY - 24f, modalW + tabW + 24f, modalH + 48f);
                if (!hitZone.Contains(Event.current.mousePosition))
                {
                    _notebookOpen = false;
                    Event.current.Use();
                    return;
                }
            }

            // C. 外层皮革装订封皮（参考图暗褐皮革带缝线质感）
            Rect coverRect = new Rect(modalRect.x - 10f, modalRect.y - 10f, modalRect.width + 20f, modalRect.height + 20f);
            Fill(coverRect, new Color(0.48f, 0.31f, 0.17f, 1f));
            Border(coverRect, new Color(0.36f, 0.22f, 0.11f, 1f));

            // D. 左侧凸出的书签标签页（Tabs）：竖排 3 个书签
            DrawSideTabs(modalRect, tabW);

            // E. 手账本主体纸张底板（九宫格 PanelTask）
            GUI.Box(modalRect, GUIContent.none, _styleNotebookPanel);

            // F. 右侧 5 个金属装订活页环（完全还原参考图右侧装订环效果）
            DrawSpiralRings(modalRect);

            // G. 顶部木质牌匾标题（挂在弹窗正中上方）
            float bannerW = 230f;
            float bannerH = 54f;
            Rect bannerRect = new Rect(modalRect.center.x - bannerW * 0.5f, modalRect.y - 18f, bannerW, bannerH);
            if (_texButton != null)
            {
                Color oldBg = GUI.backgroundColor;
                GUI.backgroundColor = OrangeBtnColor;
                GUI.Box(bannerRect, GUIContent.none, _styleActionBtn);
                GUI.backgroundColor = oldBg;
            }
            GUI.Label(bannerRect, "养护任务", _styleNotebookTitle);

            // H. 右上角圆形关闭纽扣 ✖（参考图右上橙色圆纽扣）
            Rect closeRect = new Rect(modalRect.xMax - 34f, modalRect.y - 14f, 50f, 50f);
            Color oldBtnBg = GUI.backgroundColor;
            GUI.backgroundColor = TomatoColor;
            if (GUI.Button(closeRect, "✖", _styleCloseBtn))
            {
                _notebookOpen = false;
            }
            GUI.backgroundColor = oldBtnBg;

            // I. 手账弹窗内部工作区（宽裕呼吸边距）
            Rect contentArea = new Rect(modalRect.x + 36f, modalRect.y + 46f, modalRect.width - 80f, modalRect.height - 64f);
            int tab = _currentTab;
            GUILayout.BeginArea(contentArea);

            switch (tab)
            {
                case 0:
                    DrawTodayTaskTab(contentArea.width, contentArea.height);
                    break;
                case 1:
                    DrawCalendarHistoryTab(contentArea.width, contentArea.height);
                    break;
                case 2:
                    DrawEmergencyTab(contentArea.width, contentArea.height);
                    break;
                case 3:
                    DrawBalconyJournal();
                    break;
            }

            GUILayout.EndArea();

            if (Event.current.type == EventType.Repaint && tab != 3)
            {
                _notebookScrollRect.position += contentArea.position;
                _scrollRectTab = tab;
            }
        }

        private void EndNotebookScrollView()
        {
            GUILayout.EndScrollView();
            if (Event.current.type == EventType.Repaint)
            {
                _notebookScrollRect = GUILayoutUtility.GetLastRect();
            }
        }

        private void HandleNotebookSwipe()
        {
            if (!DeviceApplication.isMobilePlatform)
            {
                return;
            }

            Event evt = Event.current;
            if (evt.type == EventType.MouseDown)
            {
                _scrollPressed = _currentTab != 3 && _scrollRectTab == _currentTab && _notebookScrollRect.Contains(evt.mousePosition);
                _scrollDragging = false;
                _scrollStart = evt.mousePosition;
            }
            else if (evt.type == EventType.MouseDrag && _scrollPressed)
            {
                float distance = _scrollStart.y - evt.mousePosition.y;
                if (_scrollDragging || Mathf.Abs(distance) >= 14f)
                {
                    _scrollDragging = true;
                    _scrollStart = evt.mousePosition;
                    if (_currentTab == 2)
                    {
                        _emergencyScrollPos.y = Mathf.Max(0f, _emergencyScrollPos.y + distance);
                    }
                    else
                    {
                        _taskScrollPos.y = Mathf.Max(0f, _taskScrollPos.y + distance);
                    }
                    GUIUtility.hotControl = 0;
                    evt.Use();
                }
            }
            else if (evt.type == EventType.MouseUp)
            {
                _scrollPressed = false;
                if (_scrollDragging)
                {
                    _scrollDragging = false;
                    evt.Use();
                }
            }
        }

        // ---------- 绘制右侧 5 个金属活页装订环（还原参考图真实手账本感觉） ----------
        private void DrawSpiralRings(Rect bookRect)
        {
            int ringCount = 5;
            float ringW = 26f;
            float ringH = 16f;
            float ringX = bookRect.xMax - 14f;

            for (int i = 0; i < ringCount; i++)
            {
                float ringY = bookRect.y + bookRect.height * (i + 1) / (float)(ringCount + 1) - ringH * 0.5f;

                // 活页打孔黑洞
                Fill(new Rect(ringX - 4f, ringY + 2f, 12f, 12f), new Color(0.22f, 0.16f, 0.11f, 0.8f));

                // 银灰色金属环
                Fill(new Rect(ringX, ringY, ringW, ringH), new Color(0.72f, 0.74f, 0.76f, 1f));

                // 金属高光亮线
                Fill(new Rect(ringX + 4f, ringY + 4f, ringW - 8f, 3f), new Color(0.92f, 0.94f, 0.96f, 1f));

                // 金属暗影底边
                Fill(new Rect(ringX, ringY + ringH - 3f, ringW, 3f), new Color(0.45f, 0.47f, 0.50f, 1f));
            }
        }

        // ---------- 左侧凸出书签标签（参考图侧边主线/支线标签样式，改为阳台养护逻辑） ----------
        private static readonly string[] TabNames = { "今日\n打理", "四周\n日历", "植物\n急救", "阳台\n见闻" };

        private void DrawSideTabs(Rect bookRect, float tabW)
        {
            const float height = 82f;
            const float gap = 12f;
            float startY = bookRect.center.y - (TabNames.Length * height + (TabNames.Length - 1) * gap) * 0.5f;
            for (int i = 0; i < TabNames.Length; i++)
            {
                bool active = i == _currentTab;
                float width = active ? tabW : tabW - 10f;
                Rect tab = new Rect(bookRect.x - width, startY + i * (height + gap), width, height);
                Color tint = GUI.color;
                if (active) GUI.color = tint * new Color(1f, 0.83f, 0.57f);
                if (_texButton != null) GUI.DrawTexture(tab, _texButton, ScaleMode.StretchToFill);
                else Fill(tab, PaperColor);
                GUI.color = tint;
                GUI.Label(tab, TabNames[i], active ? _styleTabActive : _styleTabNormal);
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) _currentTab = i;
            }
        }

        // ==========================================
        // 标签页 1：今日打理任务列表（参考图核心卡片布局）
        // ==========================================
        private void DrawTodayTaskTab(float width, float height)
        {
            int today = _game.TodayIndex;
            string dateStr = _game.Calendar == null ? "" : _game.Calendar.GetDate(today).ToString("MM月dd日");
            int week = Mathf.Clamp(today / 7, 0, 3);
            string phase = PlantStageView.GetStageName(week);

            // 头部概览栏与日期微调
            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format("🌱 第 {0} 天 · {1}", today + 1, dateStr), _styleSectionHeader);
            GUILayout.Space(10f);

            if (GUILayout.Button("◀ 前一天", _styleLinkBtn, GUILayout.Width(66f), GUILayout.Height(30f)))
            {
                PreviousDay();
            }
            if (GUILayout.Button("下一天 ▶", _styleLinkBtn, GUILayout.Width(66f), GUILayout.Height(30f)))
            {
                AdvanceDay();
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(string.Format("第 {0} 周 ({1})", week + 1, phase), _styleSmallBrown);
            GUILayout.EndHorizontal();

            int completed, total;
            _game.GetDayProgress(today, out completed, out total);
            GUILayout.Label(string.Format("今日打理进度：已完成 {0} / 共 {1} 项（点击条目左侧小工具图标或右侧【打理】按钮均可使用）", completed, total), _styleSmallBrown);

            GUILayout.Space(10f);

            // 任务列表滚动区（预留底部翻页栏空间）
            float bottomBarH = 68f;
            float scrollH = height - 90f - bottomBarH;
            _taskScrollPos = GUILayout.BeginScrollView(_taskScrollPos, GUILayout.Height(scrollH));

            IReadOnlyList<TaskInstance> tasks = _game.GetTasksOfDay(today);
            if (tasks.Count == 0)
            {
                GUILayout.Space(40f);
                GUILayout.Label("今天的小番茄状态良好，暂无特别安排！\n可使用屏幕下方小工具浇水，或翻阅「四周日历」查看后继安排。", _styleDetailText);
            }
            else
            {
                for (int i = 0; i < tasks.Count; i++)
                {
                    DrawNotebookTaskItem(tasks[i], true);
                    GUILayout.Space(12f);
                }
            }

            EndNotebookScrollView();

            GUILayout.Space(6f);

            // 底部四周历程引导栏（带翻页提示）
            DrawNotebookBottomBar(week, false);
        }

        // ==========================================
        // 标签页 2：四周日历手账翻页（参考图底部的 < 1/4 > 翻页设计）
        // ==========================================
        private void DrawCalendarHistoryTab(float width, float height)
        {
            int today = _game.TodayIndex;
            int viewWeek = _viewWeek;
            string phase = PlantStageView.GetStageName(viewWeek);

            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format("第 {0} 周种植历程 · {1}", viewWeek + 1, phase), _styleSectionHeader);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("⏪ 上一天", _styleActionBtn, GUILayout.Width(84f), GUILayout.Height(36f)))
            {
                PreviousDay();
            }
            GUILayout.Space(6f);
            if (GUILayout.Button("⏩ 下一天", _styleActionBtn, GUILayout.Width(84f), GUILayout.Height(36f)))
            {
                AdvanceDay();
            }
            GUILayout.Space(6f);
            if (GUILayout.Button("回到今天", _styleActionBtn, GUILayout.Width(84f), GUILayout.Height(36f)))
            {
                _viewWeek = Mathf.Clamp(today / 7, 0, 3);
                _viewDayIndex = today;
                SetStageForDay(today);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            // 本周 7 天的快速切换横排
            int weekStart = viewWeek * 7;
            float cellW = (width - 6f * 8f) / 7f;
            GUILayout.BeginHorizontal();
            for (int d = 0; d < 7; d++)
            {
                int day = weekStart + d;
                bool isCur = day == _viewDayIndex;
                bool isTod = day == today;

                string dayStr = (day + 1).ToString();
                Color oldBg = GUI.backgroundColor;
                GUI.backgroundColor = isCur ? TealLightColor : (isTod ? TomatoColor : CardBgColor);

                if (GUILayout.Button("第 " + dayStr + " 天", _styleActionBtn, GUILayout.Width(cellW), GUILayout.Height(44f)))
                {
                    _viewDayIndex = day;
                    SetStageForDay(day);
                }
                GUI.backgroundColor = oldBg;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);

            // 选定日期的任务卡片
            int targetDay = _viewDayIndex < 0 ? today : _viewDayIndex;
            string dateStr = _game.Calendar == null ? "" : _game.Calendar.GetDate(targetDay).ToString("MM月dd日");
            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format("第 {0} 天 ({1}) 的养护记录：", targetDay + 1, dateStr), _styleSmallBrown);
            if (targetDay != today)
            {
                GUILayout.FlexibleSpace();
                Color oldC = GUI.backgroundColor;
                GUI.backgroundColor = TealColor;
                if (GUILayout.Button(string.Format("⏩ 推进至第 {0} 天 (设为今天)", targetDay + 1), _styleActionBtn, GUILayout.Width(220f), GUILayout.Height(32f)))
                {
                    _game.SetDayIndex(targetDay);
                    _viewDayIndex = targetDay;
                    _viewWeek = Mathf.Clamp(targetDay / 7, 0, 3);
                    SetStageForDay(targetDay);
                    ShowToast(string.Format("⏩ 已将当前种植推进至第 {0} 天！", targetDay + 1));
                }
                GUI.backgroundColor = oldC;
            }
            GUILayout.EndHorizontal();

            float scrollH = height - 130f - 68f;
            _taskScrollPos = GUILayout.BeginScrollView(_taskScrollPos, GUILayout.Height(scrollH));

            IReadOnlyList<TaskInstance> dayTasks = _game.GetTasksOfDay(targetDay);
            if (dayTasks.Count == 0)
            {
                GUILayout.Space(24f);
                GUILayout.Label("这一天没有记录任务。", _styleDetailText);
            }
            else
            {
                for (int i = 0; i < dayTasks.Count; i++)
                {
                    DrawNotebookTaskItem(dayTasks[i], targetDay == today);
                    GUILayout.Space(12f);
                }
            }

            EndNotebookScrollView();

            GUILayout.Space(6f);

            // 底部手绘箭头翻页栏（< 1/4 周 >）
            DrawNotebookBottomBar(viewWeek, true);
        }

        // ---------- 底部翻页栏（完全还原参考图底部的 < 1/4 > 翻页组件） ----------
        private void DrawNotebookBottomBar(int currentWeek, bool allowPageSwitch)
        {
            Rect barRect = GUILayoutUtility.GetRect(10f, 58f, GUILayout.ExpandWidth(true));

            float btnSize = 44f;

            // 左箭头 <
            Rect prevRect = new Rect(barRect.center.x - 110f, barRect.y + 6f, btnSize, btnSize);
            if (allowPageSwitch && currentWeek > 0)
            {
                if (_texArrowPrev != null)
                {
                    if (GUI.Button(prevRect, _texArrowPrev, GUIStyle.none))
                    {
                        _viewWeek--;
                        _viewDayIndex = _viewWeek * 7;
                        SetStageForDay(_viewDayIndex);
                    }
                }
                else if (GUI.Button(prevRect, "◀", _styleActionBtn))
                {
                    _viewWeek--;
                    _viewDayIndex = _viewWeek * 7;
                    SetStageForDay(_viewDayIndex);
                }
            }

            // 中间页码牌（如：第 1 / 4 周）
            Rect pageRect = new Rect(barRect.center.x - 56f, barRect.y + 8f, 112f, 40f);
            if (_texButton != null)
            {
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = OrangeBtnColor;
                GUI.Box(pageRect, GUIContent.none, _styleActionBtn);
                GUI.backgroundColor = old;
            }
            GUI.Label(pageRect, string.Format("{0} / 4 周", currentWeek + 1), _stylePageInfo);

            // 右箭头 >
            Rect nextRect = new Rect(barRect.center.x + 66f, barRect.y + 6f, btnSize, btnSize);
            if (allowPageSwitch && currentWeek < 3)
            {
                if (_texArrowNext != null)
                {
                    if (GUI.Button(nextRect, _texArrowNext, GUIStyle.none))
                    {
                        _viewWeek++;
                        _viewDayIndex = _viewWeek * 7;
                        SetStageForDay(_viewDayIndex);
                    }
                }
                else if (GUI.Button(nextRect, "▶", _styleActionBtn))
                {
                    _viewWeek++;
                    _viewDayIndex = _viewWeek * 7;
                    SetStageForDay(_viewDayIndex);
                }
            }
        }

        // ==========================================
        // 核心条目：单个任务手账卡片（左侧小工具可直接点击使用！）
        // ==========================================
        private void DrawNotebookTaskItem(TaskInstance task, bool editable)
        {
            bool isCompleted = task.Status == TaskStatus.Completed;
            bool isExpanded = _expandedDetailTaskId == task.Definition.Id;
            float cardH = isExpanded ? 168f : 96f;

            Rect cardRect = GUILayoutUtility.GetRect(10f, cardH, GUILayout.ExpandWidth(true));

            // 卡片纯白底与细致圆角边框
            Fill(cardRect, CardBgColor);
            Border(cardRect, CardBorderColor);

            // 1. 左侧手绘小工具图标徽章（做成可点击按钮！点击小工具直接使用打理！）
            Rect toolBadgeRect = new Rect(cardRect.x + 14f, cardRect.y + 17f, 62f, 62f);
            Texture2D icon = GetTaskIcon(task.Definition.TriggerEventId);

            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = isCompleted ? new Color(0.88f, 0.92f, 0.88f, 1f) : new Color(1f, 0.94f, 0.86f, 1f);
            if (GUI.Button(toolBadgeRect, GUIContent.none, _styleToolBtn))
            {
                UseTaskTool(task);
            }
            GUI.backgroundColor = oldBg;

            if (icon != null)
            {
                Rect iconPicRect = new Rect(toolBadgeRect.x + 7f, toolBadgeRect.y + 7f, 48f, 48f);
                GUI.DrawTexture(iconPicRect, icon, ScaleMode.ScaleToFit, true);
            }

            // 2. 任务标题（大字 21pt Bold）
            float titleX = cardRect.x + 88f;
            float titleW = cardRect.width - 88f - 130f;
            GUI.Label(new Rect(titleX, cardRect.y + 14f, titleW, 30f), task.Definition.Title,
                isCompleted ? _styleTaskTitleDone : _styleTaskTitle);

            // 状态文字与展开链接
            string statusDesc = isCompleted ? "<color=#3C8E75>已达成 · 植株茁壮成长</color>" : "<color=#30769A>进行中 · 点击小工具打理</color>";
            GUI.Label(new Rect(titleX, cardRect.y + 44f, 185f, 24f), statusDesc, _styleSmallBrown);

            Rect detailLinkRect = new Rect(titleX + 190f, cardRect.y + 44f, 80f, 24f);
            if (GUI.Button(detailLinkRect, isExpanded ? "收起 <<" : "详细 >>", _styleLinkBtn))
            {
                _expandedDetailTaskId = isExpanded ? string.Empty : task.Definition.Id;
            }

            // 3. 右侧交互区（参考图核心：未完成为亮眼橙色【打理】大按钮；已完成为可爱印章！）
            Rect actionRect = new Rect(cardRect.xMax - 118f, cardRect.y + 22f, 104f, 52f);
            if (isCompleted)
            {
                // 已完成：印上一枚可爱的绿色叶片印章（StampLeaf）+「完成」红字！（参考图红猫印章）
                Rect stampRect = new Rect(actionRect.center.x - 30f, actionRect.center.y - 30f, 60f, 60f);
                if (_texStamp != null)
                {
                    GUI.DrawTexture(stampRect, _texStamp, ScaleMode.ScaleToFit, true);
                }
                GUI.Label(actionRect, "完成", _styleStampText);
            }
            else if (editable)
            {
                // 未完成且当天：亮眼暖橙圆角大按钮【打理】（参考图橙色“接受”按钮）
                oldBg = GUI.backgroundColor;
                GUI.backgroundColor = OrangeBtnColor;
                if (GUI.Button(actionRect, "打理", _styleActionBtnOrange))
                {
                    UseTaskTool(task);
                }
                GUI.backgroundColor = oldBg;
            }
            else
            {
                // 非今天：显示「待打理」
                GUI.Label(actionRect, "待打理", _styleSmallBrown);
            }

            // 4. 展开的养护详细指引（折叠面板）
            if (isExpanded)
            {
                Rect expandRect = new Rect(titleX, cardRect.y + 80f, cardRect.width - 98f, 74f);
                GUI.Label(expandRect, "【养护指引】：\n" + task.Definition.Description, _styleDetailText);
            }
        }

        // ---------- 点击小工具使用打理（100% 确保生效与完成） ----------
        private void UseTaskTool(TaskInstance task)
        {
            if (task.Status == TaskStatus.Completed)
            {
                ShowToast("该任务已经完成打理了！");
                return;
            }

            // 执行对应工具动作并触发动态特效
            switch (task.Definition.TriggerEventId)
            {
                case MicroGardenEventIds.LoosenSoil:
                    _game.LoosenSoil();
                    TriggerVisualFx("loosen");
                    ShowToast("已完成松土与查虫");
                    break;
                case 101:
                    _game.Water();
                    TriggerVisualFx("water");
                    ShowToast("💧 拿起浇水壶，沿盆边给小番茄浇透了定根水！");
                    break;
                case 104:
                    _game.Prune();
                    TriggerVisualFx("prune");
                    ShowToast("✂️ 拿起修枝剪，摘除多余侧芽，小番茄更挺拔了！");
                    break;
                case 103:
                    _game.Fertilize();
                    TriggerVisualFx("fertilize");
                    ShowToast("🥄 拿起园艺铲施入肥料，促进枝叶强壮生长！");
                    break;
                case 102:
                    _game.Observe();
                    TriggerVisualFx("observe");
                    ShowToast("🔍 仔细观察叶片，小番茄长势健康！");
                    break;
                case MicroGardenEventIds.Pollinate:
                    _game.Pollinate();
                    ShowToast("已记录人工授粉");
                    break;
                case MicroGardenEventIds.Harvest:
                    _game.HarvestFruit();
                    ShowToast("已记录采收");
                    break;
                default:
                    ShowToast("✓ 认真记录与打理完毕：" + task.Definition.Title);
                    break;
            }

            // 强制将此任务标记为完成并持久化存档
            _game.ForceCompleteTask(task.Definition.Id);
            if (task.Definition.Title.Contains("黄叶") || task.Definition.Id.Contains("yellow"))
            {
                PlantStageView view = GetPlantStageView();
                if (view != null) view.SetYellowing(false);
            }
        }

        // ---------- 底部工具栏点击时，若当天有匹配任务则一并完成 ----------
        private void TryAutoCompleteMatchingTodayTask(int eventId, string defaultMsg)
        {
            int today = _game.TodayIndex;
            IReadOnlyList<TaskInstance> tasks = _game.GetTasksOfDay(today);
            TaskInstance match = null;

            for (int i = 0; i < tasks.Count; i++)
            {
                if (tasks[i].Status != TaskStatus.Completed && tasks[i].Definition.TriggerEventId == eventId)
                {
                    match = tasks[i];
                    break;
                }
            }

            if (match != null)
            {
                _game.ForceCompleteTask(match.Definition.Id);
                if (match.Definition.Title.Contains("黄叶") || match.Definition.Id.Contains("yellow"))
                {
                    PlantStageView view = GetPlantStageView();
                    if (view != null) view.SetYellowing(false);
                }
                ShowToast(defaultMsg + "\n已达成任务：" + match.Definition.Title);
            }
            else
            {
                ShowToast(defaultMsg);
            }
        }

        private Texture2D GetTaskIcon(int eventId)
        {
            switch (eventId)
            {
                case MicroGardenEventIds.LoosenSoil: return _texRake;
                case 101: return _texWateringCan; // 浇水
                case 104: return _texPruner;      // 修枝打杈
                case 103: return _texTrowel;      // 施肥松土
                default: return _texStamp;        // 默认观察/打卡
            }
        }

        // ==========================================
        // 动态特效渲染（水花水滴 / 剪刀 / 铲子）
        // ==========================================
        private void TriggerVisualFx(string type)
        {
            _activeFxType = type;
            _activeFxTimer = FxDuration;
        }

        private PlantStageView GetPlantStageView()
        {
            if (_stageView != null) return _stageView;
            _stageView = FindObjectOfType<PlantStageView>();
            if (_stageView != null) return _stageView;
            GameObject pot = GameObject.Find("盆栽");
            if (pot != null)
            {
                _stageView = pot.GetComponent<PlantStageView>();
                if (_stageView != null) return _stageView;
            }
            return null;
        }

        private Collider2D GetPlantCollider()
        {
            if (_plantCollider != null) return _plantCollider;
            PlantStageView view = GetPlantStageView();
            if (view != null)
            {
                _plantCollider = view.GetComponent<BoxCollider2D>();
                if (_plantCollider != null) return _plantCollider;
                _plantCollider = view.GetComponent<Collider2D>();
                if (_plantCollider != null) return _plantCollider;
            }
            GameObject pot = GameObject.Find("盆栽");
            if (pot != null)
            {
                _plantCollider = pot.GetComponent<BoxCollider2D>();
                if (_plantCollider != null) return _plantCollider;
                _plantCollider = pot.GetComponent<Collider2D>();
                if (_plantCollider != null) return _plantCollider;
            }
            return null;
        }

        private Vector2 GetPlantScreenPos(out Vector2 leavesPos, out Vector2 soilPos)
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null)
                {
                    _camera = FindObjectOfType<Camera>();
                }
            }

            Vector3 potWorldPos = new Vector3(-2.95f, -1.17f, 0f);
            PlantStageView view = GetPlantStageView();
            if (view != null)
            {
                potWorldPos = view.transform.position;
            }
            else
            {
                GameObject pot = GameObject.Find("盆栽");
                if (pot != null)
                {
                    potWorldPos = pot.transform.position;
                }
            }

            if (_camera != null)
            {
                // 花盆中心
                Vector3 spPot = _camera.WorldToScreenPoint(potWorldPos);
                // 花盆土壤表层（水波涟漪、水滴落点、小铲翻土）
                Vector3 spSoil = _camera.WorldToScreenPoint(potWorldPos + new Vector3(0f, 0.45f, 0f));
                // 番茄植株中上部繁茂枝叶（剪刀修枝、观察镜聚焦点）
                Vector3 spLeaves = _camera.WorldToScreenPoint(potWorldPos + new Vector3(0f, 1.35f, 0f));

                soilPos = ScreenToLayout(spSoil);
                leavesPos = ScreenToLayout(spLeaves);
                return ScreenToLayout(spPot);
            }

            // 备用屏幕坐标（阳台花盆位于画面左下方）
            float fallbackX = _layoutSize.x * 0.334f;
            float fallbackY = _layoutSize.y * 0.62f;
            soilPos = new Vector2(fallbackX, fallbackY - 45f);
            leavesPos = new Vector2(fallbackX, fallbackY - 110f);
            return new Vector2(fallbackX, fallbackY);
        }

        private void DrawPlantFx()
        {
            if (_activeFxTimer <= 0f || string.IsNullOrEmpty(_activeFxType))
            {
                return;
            }

            Vector2 leavesPos, soilPos;
            Vector2 potPos = GetPlantScreenPos(out leavesPos, out soilPos);
            float progress = 1f - Mathf.Clamp01(_activeFxTimer / FxDuration);

            Color oldColor = GUI.color;
            Matrix4x4 oldMat = GUI.matrix;

            if (_activeFxType == "water")
            {
                // ==========================================
                // 1. 浇水壶动画：入场倾斜倒水 + 潺潺水流瀑布 + 土壤水波涟漪 + 滋润蓝光环
                // ==========================================
                // A. 浇水壶实体动作
                if (_texWateringCan != null)
                {
                    float canW = 105f;
                    float canH = 84f;
                    // 水壶悬停于花盆土壤左上方
                    Vector2 canCenter = new Vector2(soilPos.x - 72f, soilPos.y - 120f);

                    float canTilt = 0f;
                    float canAlpha = 1f;

                    if (progress < 0.22f)
                    {
                        // 入场倾斜：0° -> -32°
                        float t = progress / 0.22f;
                        canTilt = Mathf.Lerp(0f, -32f, t);
                        canAlpha = Mathf.Clamp01(t * 1.5f);
                    }
                    else if (progress <= 0.72f)
                    {
                        // 倒水倾倒状态：保持 -32° 伴随微小水流颤动
                        float wobble = Mathf.Sin((progress - 0.22f) * 35f) * 2f;
                        canTilt = -32f + wobble;
                        canAlpha = 1f;
                    }
                    else
                    {
                        // 倒完回正并渐隐退场
                        float t = (progress - 0.72f) / 0.28f;
                        canTilt = Mathf.Lerp(-32f, 0f, t);
                        canAlpha = Mathf.Clamp01(1f - t);
                    }

                    GUI.color = new Color(1f, 1f, 1f, canAlpha);
                    RotateLayoutAroundPivot(canTilt, canCenter);
                    GUI.DrawTexture(new Rect(canCenter.x - canW * 0.5f, canCenter.y - canH * 0.5f, canW, canH), _texWateringCan, ScaleMode.ScaleToFit, true);
                    GUI.matrix = oldMat;
                }

                // B. 水花与多颗水滴下落（带加速度落入花盆土壤）
                if (_texWaterDrop != null && progress >= 0.15f && progress <= 0.88f)
                {
                    float streamProgress = (progress - 0.15f) / 0.73f;
                    int numDrops = 4;
                    float[] xOffsets = { -16f, 4f, 18f, -4f };
                    float[] phaseDelays = { 0.0f, 0.25f, 0.50f, 0.75f };
                    float[] sizes = { 24f, 30f, 22f, 26f };

                    float startY = soilPos.y - 130f;
                    float targetY = soilPos.y;

                    for (int i = 0; i < numDrops; i++)
                    {
                        float dropCycle = (streamProgress * 2.2f + phaseDelays[i]) % 1f;
                        float dropY = startY + (targetY - startY) * (dropCycle * dropCycle);
                        float dropX = soilPos.x + xOffsets[i] + Mathf.Sin(dropCycle * 6f) * 4f;

                        float dropAlpha = 1f;
                        if (dropCycle < 0.1f) dropAlpha = dropCycle / 0.1f;
                        else if (dropCycle > 0.85f) dropAlpha = (1f - dropCycle) / 0.15f;

                        GUI.color = new Color(1f, 1f, 1f, dropAlpha * 0.95f);
                        GUI.DrawTexture(new Rect(dropX - sizes[i] * 0.5f, dropY - sizes[i] * 0.6f, sizes[i], sizes[i] * 1.3f), _texWaterDrop, ScaleMode.ScaleToFit, true);
                    }
                }

                // C. 土壤表面水波涟漪与淡蓝润泽光环
                if (progress > 0.30f)
                {
                    float rippleP = (progress - 0.30f) / 0.70f;
                    float rippleAlpha = Mathf.Clamp01(1f - rippleP);

                    // 1. 水波涟漪扩散
                    if (_texWaterRipple != null)
                    {
                        float rippleW = 75f + rippleP * 115f;
                        float rippleH = rippleW * 0.36f;
                        GUI.color = new Color(1f, 1f, 1f, rippleAlpha * 0.85f);
                        GUI.DrawTexture(new Rect(soilPos.x - rippleW * 0.5f, soilPos.y - rippleH * 0.5f, rippleW, rippleH), _texWaterRipple, ScaleMode.ScaleToFit, true);
                    }

                    // 2. 润泽土壤水汽环
                    if (_texMarkSoilRing != null)
                    {
                        float ringW = 90f + rippleP * 125f;
                        float ringH = ringW * 0.38f;
                        GUI.color = new Color(0.40f, 0.78f, 1f, rippleAlpha * 0.75f);
                        GUI.DrawTexture(new Rect(soilPos.x - ringW * 0.5f, soilPos.y - ringH * 0.5f, ringW, ringH), _texMarkSoilRing, ScaleMode.ScaleToFit, true);
                    }
                }
            }
            else if (_activeFxType == "prune")
            {
                // ==========================================
                // 2. 修枝剪动画：飞入侧芽 + 咔嚓合拢剪切2次 + 绿叶光环扩散 + 落叶飘落
                // ==========================================
                // A. 修剪剪刀动作
                if (_texPruner != null)
                {
                    float pSize = 92f;
                    Vector2 cutCenter = new Vector2(leavesPos.x + 22f, leavesPos.y - 12f);

                    float scale = 1f;
                    float prunerAlpha = 1f;

                    if (progress < 0.25f)
                    {
                        float t = progress / 0.25f;
                        prunerAlpha = t;
                        scale = Mathf.Lerp(1.3f, 1.0f, t);
                    }
                    else if (progress <= 0.65f)
                    {
                        float subP = (progress - 0.25f) / 0.40f;
                        float snip = Mathf.Abs(Mathf.Sin(subP * Mathf.PI * 4f));
                        scale = 1.0f - snip * 0.18f;
                        prunerAlpha = 1f;
                    }
                    else
                    {
                        float t = (progress - 0.65f) / 0.35f;
                        prunerAlpha = Mathf.Clamp01(1f - t);
                        scale = Mathf.Lerp(1.0f, 0.85f, t);
                    }

                    GUI.color = new Color(1f, 1f, 1f, prunerAlpha);
                    float curW = pSize * scale;
                    float curH = pSize * scale;
                    RotateLayoutAroundPivot(-20f, cutCenter);
                    GUI.DrawTexture(new Rect(cutCenter.x - curW * 0.5f, cutCenter.y - curH * 0.5f, curW, curH), _texPruner, ScaleMode.ScaleToFit, true);
                    GUI.matrix = oldMat;
                }

                // B. 修剪瞬间：绿叶生命力光环向外爆开
                if (_texMarkLeafRing != null && progress > 0.30f)
                {
                    float ringP = (progress - 0.30f) / 0.70f;
                    float ringSize = 40f + ringP * 110f;
                    float ringAlpha = Mathf.Clamp01(1f - ringP);

                    GUI.color = new Color(0.35f, 0.95f, 0.45f, ringAlpha * 0.9f);
                    GUI.DrawTexture(new Rect(leavesPos.x - ringSize * 0.5f, leavesPos.y - ringSize * 0.5f, ringSize, ringSize), _texMarkLeafRing, ScaleMode.ScaleToFit, true);
                }

                // C. 修剪下落的小叶片
                if (_texYellowLeaf != null && progress > 0.32f)
                {
                    float leafP = (progress - 0.32f) / 0.68f;
                    float fallY = leavesPos.y + leafP * (soilPos.y - leavesPos.y + 15f);
                    float fallX1 = leavesPos.x - 15f - leafP * 25f + Mathf.Sin(leafP * 8f) * 6f;
                    float fallX2 = leavesPos.x + 18f + leafP * 20f - Mathf.Sin(leafP * 7f) * 5f;
                    float leafAlpha = Mathf.Clamp01((1f - leafP) * 1.3f);

                    GUI.color = new Color(1f, 1f, 1f, leafAlpha);
                    RotateLayoutAroundPivot(leafP * 90f, new Vector2(fallX1, fallY));
                    GUI.DrawTexture(new Rect(fallX1 - 14f, fallY - 14f, 28f, 28f), _texYellowLeaf, ScaleMode.ScaleToFit, true);
                    GUI.matrix = oldMat;

                    RotateLayoutAroundPivot(-leafP * 75f, new Vector2(fallX2, fallY - 8f));
                    GUI.DrawTexture(new Rect(fallX2 - 12f, fallY - 20f, 24f, 24f), _texYellowLeaf, ScaleMode.ScaleToFit, true);
                    GUI.matrix = oldMat;
                }
            }
            else if (_activeFxType == "loosen")
            {
                if (_texRake != null)
                {
                    float sweep = 22f * Mathf.Sin(progress * Mathf.PI * 4f);
                    GUI.DrawTexture(new Rect(soilPos.x - 38f + sweep, soilPos.y - 60f, 76f, 76f),
                        _texRake, ScaleMode.ScaleToFit, true);
                }
            }
            else if (_activeFxType == "fertilize")
            {
                // ==========================================
                // 3. 施肥松土动画：金铲切入土壤 + 扬起覆土 + 金绿养分光环 + 闪烁粒子微光
                // ==========================================
                // A. 园艺小铲翻土动作
                if (_texTrowel != null)
                {
                    float trowelSize = 88f;
                    Vector2 trowelBase = new Vector2(soilPos.x + 36f, soilPos.y - 12f);

                    float trowelOffsetY = 0f;
                    float trowelAngle = 35f;
                    float trowelAlpha = 1f;

                    if (progress < 0.35f)
                    {
                        float t = progress / 0.35f;
                        trowelOffsetY = Mathf.Lerp(-25f, 8f, t);
                        trowelAngle = Mathf.Lerp(25f, 42f, t);
                        trowelAlpha = Mathf.Clamp01(t * 1.8f);
                    }
                    else if (progress <= 0.70f)
                    {
                        float t = (progress - 0.35f) / 0.35f;
                        trowelOffsetY = Mathf.Lerp(8f, -12f, t);
                        trowelAngle = Mathf.Lerp(42f, 18f, t);
                        trowelAlpha = 1f;
                    }
                    else
                    {
                        float t = (progress - 0.70f) / 0.30f;
                        trowelOffsetY = -12f;
                        trowelAlpha = Mathf.Clamp01(1f - t);
                    }

                    GUI.color = new Color(1f, 1f, 1f, trowelAlpha);
                    Vector2 curTrowelPos = new Vector2(trowelBase.x, trowelBase.y + trowelOffsetY);
                    RotateLayoutAroundPivot(trowelAngle, curTrowelPos);
                    GUI.DrawTexture(new Rect(curTrowelPos.x - trowelSize * 0.5f, curTrowelPos.y - trowelSize * 0.5f, trowelSize, trowelSize), _texTrowel, ScaleMode.ScaleToFit, true);
                    GUI.matrix = oldMat;
                }

                // B. 土壤表面金绿色养分微光环
                if (_texMarkSoilRing != null && progress > 0.32f)
                {
                    float fertP = (progress - 0.32f) / 0.68f;
                    float ringW = 75f + fertP * 120f;
                    float ringH = ringW * 0.38f;
                    float ringAlpha = Mathf.Clamp01(1f - fertP);

                    GUI.color = new Color(0.95f, 0.88f, 0.25f, ringAlpha * 0.9f);
                    GUI.DrawTexture(new Rect(soilPos.x - ringW * 0.5f, soilPos.y - ringH * 0.5f, ringW, ringH), _texMarkSoilRing, ScaleMode.ScaleToFit, true);
                }

                // C. 金黄色养分吸收小星芒微光
                if (progress > 0.38f)
                {
                    float starP = (progress - 0.38f) / 0.62f;
                    float starAlpha = Mathf.Sin(starP * Mathf.PI);
                    GUI.color = new Color(1f, 0.95f, 0.40f, starAlpha);

                    GUI.DrawTexture(new Rect(soilPos.x - 28f, soilPos.y - 12f - starP * 16f, 14f, 14f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(soilPos.x + 8f, soilPos.y - 8f - starP * 22f, 16f, 16f), Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(soilPos.x + 32f, soilPos.y - 10f - starP * 14f, 12f, 12f), Texture2D.whiteTexture);
                }
            }
            else if (_activeFxType == "observe")
            {
                // ==========================================
                // 4. 观察记录动画：绿色健康扫描光圈 + 呼吸缩放 + 盖下合格叶片印章
                // ==========================================
                // A. 绿色扫描光圈从番茄叶片中心扩散
                if (_texMarkLeafRing != null)
                {
                    float ringP = progress;
                    float scanSize = 50f + ringP * 130f;
                    float scanAlpha = Mathf.Clamp01(1f - ringP * 0.8f);

                    GUI.color = new Color(0.20f, 0.85f, 0.55f, scanAlpha * 0.8f);
                    GUI.DrawTexture(new Rect(leavesPos.x - scanSize * 0.5f, leavesPos.y - scanSize * 0.5f, scanSize, scanSize), _texMarkLeafRing, ScaleMode.ScaleToFit, true);
                }

                // B. 观察合格印章：悬停呼吸后稳稳盖在植株中心
                if (_texStamp != null)
                {
                    float stampBase = 76f;
                    float stampScale = 1f;
                    float stampAlpha = 1f;

                    if (progress < 0.45f)
                    {
                        float t = progress / 0.45f;
                        stampScale = 1.0f + Mathf.Sin(t * Mathf.PI) * 0.18f;
                        stampAlpha = Mathf.Clamp01(t * 2f);
                    }
                    else
                    {
                        float t = (progress - 0.45f) / 0.55f;
                        stampScale = Mathf.Lerp(1.18f, 1.0f, Mathf.Clamp01((progress - 0.45f) / 0.15f));
                        stampAlpha = Mathf.Clamp01(1f - t * 0.8f);
                    }

                    GUI.color = new Color(0.25f, 0.72f, 0.48f, stampAlpha);
                    float curSize = stampBase * stampScale;
                    GUI.DrawTexture(new Rect(leavesPos.x - curSize * 0.5f, leavesPos.y - curSize * 0.5f, curSize, curSize), _texStamp, ScaleMode.ScaleToFit, true);
                }
            }

            GUI.color = oldColor;
            GUI.matrix = oldMat;
        }

        // ==========================================
        // 标签页 3：植物急救手账页（整合在大弹窗中）
        // ==========================================
        private void OpenEmergencyTab()
        {
            _focusedReminder = null;
            _editingReminder = null;
            _notebookOpen = true; // 弹出手账大弹窗！
            _currentTab = 2;      // 翻到第 3 个急救标签
            _symptom = EmergencySymptom.None;
            _selectedOptionId = string.Empty;
            _currentAdvice = null;
            _emergencyTipMessage = string.Empty;
        }

        public void OpenCalendarTab()
        {
            _notebookOpen = true; // 弹出手账大弹窗！
            _currentTab = 1;      // 翻到第 2 个四周日历标签
            _viewDayIndex = _game.TodayIndex;
            _viewWeek = Mathf.Clamp(_viewDayIndex / 7, 0, 3);
            SetStageForDay(_viewDayIndex);
        }

        private void EnsureDiscoveryArt()
        {
            if (_milestoneImages != null) return;
            _beeIcon = Resources.Load<Texture2D>("MicroGarden/Art/Scene/BalconyBee");
            _mothIcon = Resources.Load<Texture2D>("MicroGarden/Art/Scene/BalconyMoth");
            _fruitIcon = Resources.Load<Texture2D>("MicroGarden/Art/Scene/FirstTomato");
            _milestoneImages = new Texture2D[3];
            string[] stages = { "Stage1_Seedling", "Stage3_Flower", "Stage4_Fruit" };
            for (int i = 0; i < stages.Length; i++)
                _milestoneImages[i] = Resources.Load<Texture2D>("MicroGarden/Art/Plant/" + stages[i]);
        }

        private void DrawBalconyDiscoveries()
        {
            EnsureDiscoveryArt();
            Vector2 leaves, soil;
            GetPlantScreenPos(out leaves, out soil);
            var save = _game.SaveData;
            int day = _game.TodayIndex;
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            if (day >= 21 && _viewWeek == 3 && string.IsNullOrEmpty(save.firstHarvestDate)
                && TapDiscovery(leaves + new Vector2(32f, 4f), _fruitIcon, "摘下第一颗"))
            {
                save.firstHarvestDate = date;
                _game.Save();
                _currentTab = 3;
                _notebookOpen = true;
                return;
            }

            int hour = _visitorSun != null ? _visitorSun.CurrentHour : DateTime.Now.Hour;
            bool moth = hour >= 17 || hour < 6;
            bool flowering = day >= 14 && day < 21 && _viewWeek == 2;
            if ((!moth && !flowering) || _visitorCollected || _visitorClock < 2f || _visitorClock > 18f) return;
            Vector2 offset = new Vector2(-92f + 8f * Mathf.Sin(_visitorClock), -35f);
            if (TapDiscovery(leaves + offset, moth ? _mothIcon : _beeIcon, null))
            {
                _visitorCollected = true;
                bool first = string.IsNullOrEmpty(moth ? save.mothSeenDate : save.beeSeenDate);
                if (first)
                {
                    if (moth) save.mothSeenDate = date;
                    else save.beeSeenDate = date;
                    _game.Save();
                }
                ShowToast(first ? "已记入手账的「阳台见闻」" : "这位老朋友又来了");
            }
        }

        private bool TapDiscovery(Vector2 center, Texture2D icon, string label)
        {
            Rect target = new Rect(center.x - 54f, center.y - 35f, 108f, 84f);
            if (icon != null) GUI.DrawTexture(new Rect(center.x - 27f, target.y, 54f, 54f), icon, ScaleMode.ScaleToFit);
            if (label != null) GUI.Label(new Rect(target.x, target.y + 52f, target.width, 32f), label, _styleSmallBrown);
            Event evt = Event.current;
            if (evt.type != EventType.MouseDown || evt.button != 0 || !target.Contains(evt.mousePosition)) return false;
            evt.Use();
            return true;
        }

        private void DrawPotJournal()
        {
            Vector2 leaves, soil;
            GetPlantScreenPos(out leaves, out soil);
            // The plant art is authored on a 640 px canvas. The stem meets soil at (318, 440).
            var plant = GetPlantStageView();
            var renderer = plant != null ? plant.GetComponent<SpriteRenderer>() : null;
            float step = Mathf.Max(1f, (soil.y - leaves.y) / 50f);
            if (renderer != null && renderer.sprite != null && _camera != null)
            {
                var sprite = renderer.sprite;
                Vector2 basePixel = Vector2.Scale(new Vector2(318f / 640f, 200f / 640f), sprite.rect.size);
                Vector2 local = (basePixel - sprite.pivot) / sprite.pixelsPerUnit;
                soil = ScreenToLayout(_camera.WorldToScreenPoint(renderer.transform.TransformPoint(local)));
                Vector2 next = local + Vector2.up * (3f * sprite.rect.height / 640f / sprite.pixelsPerUnit);
                step = Mathf.Max(0.01f, soil.y - ScreenToLayout(_camera.WorldToScreenPoint(
                    renderer.transform.TransformPoint(next))).y);
            }
            float x = Mathf.Max(42f, soil.x - 95f * step / 1.75f);
            Rect handle = new Rect(Mathf.Clamp(x - 105f, 8f, _layoutSize.x - 172f),
                Mathf.Min(soil.y + 12f, GetToolBarRect().y - 60f), 164f, 54f);
            _rulerBounds = handle;
            if (DrawPaperButton(handle, _rulerOpen ? "收起量尺" : "量株高"))
            {
                _rulerOpen = !_rulerOpen;
                if (_rulerOpen) ShowToast("从盆土起量，把青线拖到最高的叶尖，松手记录");
            }
            if (_rulerOpen) DrawHeightRuler(x, soil, step);

            var records = _game.SaveData.emergencyTasks;
            if (records == null) return;
            foreach (var record in records)
            {
                if (record == null || string.IsNullOrEmpty(record.reminder)
                    || !_game.IsReadyForFollowUp(record)) continue;
                _reminderBounds = new Rect(Mathf.Clamp(soil.x + 40f, 10f, _layoutSize.x - 200f),
                    Mathf.Clamp(soil.y + 20f, 10f, GetToolBarRect().y - 52f), 188f, 48f);
                string preview = record.reminder.Length > 8 ? record.reminder.Substring(0, 8) + "…" : record.reminder;
                if (GUI.Button(_reminderBounds, "纸条 · " + preview, _styleActionBtn))
                {
                    OpenEmergencyTab();
                    _focusedReminder = record;
                    _emergencyScrollPos = Vector2.zero;
                }
                break;
            }
        }

        private void DrawHeightRuler(float x, Vector2 soil, float step)
        {
            var save = _game.SaveData;
            var marks = save.heightMarks;
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            var latest = marks != null && marks.Count > 0 ? marks[marks.Count - 1] : null;
            if (_heightDay != today)
            {
                _heightDay = today;
                _heightDraft = latest == null ? 10 : latest.centimeters;
            }
            float bottom = soil.y;
            float top = Mathf.Max(8f, bottom - 150f * step);
            Rect track = Rect.MinMaxRect(x - 28f, top - 6f, soil.x + 40f, bottom + 8f);
            Fill(new Rect(x - 7f, top, 14f, bottom - top + 8f), MutedBrown);
            Fill(new Rect(x - 5f, top, 10f, bottom - top + 5f), new Color(0.79f, 0.62f, 0.41f));
            for (int cm = 0; cm <= 150; cm += 10)
            {
                float tickY = bottom - cm * step;
                if (tickY < top) break;
                Fill(new Rect(x - 5f, tickY, cm % 50 == 0 ? 11f : 6f, 1.5f), InkDark);
            }
            if (latest != null)
                Fill(new Rect(x - 12f, Mathf.Max(top, bottom - latest.centimeters * step), 24f, 3f), TomatoColor);

            Event evt = Event.current;
            int id = GUIUtility.GetControlID(752390, FocusType.Passive, track);
            EventType type = evt.GetTypeForControl(id);
            bool pressed = type == EventType.MouseDown && evt.button == 0 && track.Contains(evt.mousePosition);
            bool released = type == EventType.MouseUp && GUIUtility.hotControl == id;
            if (pressed || released || (type == EventType.MouseDrag && GUIUtility.hotControl == id))
            {
                GUIUtility.hotControl = released ? 0 : id;
                _heightDraft = Mathf.Clamp(Mathf.RoundToInt((bottom - evt.mousePosition.y) / step), 0, 150);
                evt.Use();
            }
            float guideY = Mathf.Max(top, bottom - _heightDraft * step);
            Fill(new Rect(x - 12f, guideY - 2f, 24f, 5f), TealColor);
            for (float dash = x + 12f; dash < soil.x + 38f; dash += 12f)
                Fill(new Rect(dash, guideY, 7f, 2f), TealColor);
            Rect reading = new Rect(Mathf.Max(2f, x - 111f), guideY - 22f, 99f, 44f);
            DrawWoodPlaque(reading, _heightDraft + " cm");
            if (released)
            {
                if (marks == null) save.heightMarks = marks = new List<MicroGardenSaveData.HeightMark>();
                var entry = marks.Find(mark => mark.date == today);
                if (entry == null)
                {
                    entry = new MicroGardenSaveData.HeightMark { date = today };
                    marks.Add(entry);
                }
                entry.centimeters = _heightDraft;
                _game.Save();
                ShowToast("记下了今天的株高：" + _heightDraft + " 厘米");
            }
        }

        private void DrawBalconyJournal()
        {
            EnsureDiscoveryArt();
            var save = _game.SaveData;
            GUILayout.Label("阳台见闻", _styleSectionHeader);
            DrawVisitorEntry(_beeIcon, "访花小蜂", save.beeSeenDate, "开花期的白天，留意花朵旁。");
            DrawVisitorEntry(_mothIcon, "窗边飞蛾", save.mothSeenDate, "傍晚以后，看看窗边。");
            GUILayout.Space(12f);
            GUILayout.Label("植株高度", _styleSectionHeader);
            var marks = save.heightMarks;
            if (marks == null || marks.Count == 0)
            {
                GUILayout.Label("点盆边的「量株高」，把青线拖到叶尖，松手即可记下第一次测量。", _styleSmallBrown);
            }
            else
            {
                var latest = marks[marks.Count - 1];
                GUILayout.Label(latest.centimeters + " 厘米  ·  测于 " + latest.date, _styleSmallBrown);
            }
            if (marks != null && marks.Count >= 2)
            {
                int change = marks[marks.Count - 1].centimeters - marks[0].centimeters;
                string growth = change > 0 ? "长了 " + change + " 厘米"
                    : change == 0 ? "高度相同" : "比第一次低了 " + (-change) + " 厘米";
                GUILayout.Label("从第一道线到最近一次测量，" + growth + "。", _styleSmallBrown);
            }
            GUILayout.Space(12f);
            GUILayout.Label("第一颗番茄", _styleSectionHeader);
            if (string.IsNullOrEmpty(save.firstHarvestDate))
            {
                GUILayout.Label("进入结果周后，点枝上的红番茄留下收成纪念。", _styleSmallBrown);
                return;
            }
            GUILayout.Label("采摘于 " + save.firstHarvestDate, _styleSmallBrown);
            GUILayout.BeginHorizontal();
            string[] captions = { "幼苗", "开花", "结果" };
            for (int i = 0; i < captions.Length; i++)
            {
                GUILayout.BeginVertical(GUILayout.Width(130f));
                GUILayout.Label(_milestoneImages[i], GUILayout.Width(110f), GUILayout.Height(100f));
                GUILayout.Label(captions[i], _styleSmallBrown);
                GUILayout.EndVertical();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label("盆栽名字", _styleSmallBrown);
            GUILayout.BeginHorizontal();
            _nicknameDraft = GUILayout.TextField(_nicknameDraft ?? save.plantNickname ?? "窗边小番茄", 16,
                GUILayout.Width(300f), GUILayout.Height(46f));
            if (GUILayout.Button("保存名字", _styleActionBtn, GUILayout.Width(140f), GUILayout.Height(46f)))
            {
                string name = _nicknameDraft.Trim();
                if (name.Length > 0)
                {
                    save.plantNickname = _nicknameDraft = name;
                    _game.Save();
                    ShowToast("已记下盆栽的名字");
                }
                else ShowToast("先写一个名字吧");
            }
            GUILayout.EndHorizontal();
        }

        private void DrawVisitorEntry(Texture2D icon, string name, string date, string hint)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(icon, GUILayout.Width(48f), GUILayout.Height(48f));
            GUILayout.Label(string.IsNullOrEmpty(date) ? hint : name + "  ·  初见于 " + date, _styleSmallBrown);
            GUILayout.EndHorizontal();
        }

        private void DrawFollowUpCards()
        {
            var records = _game.SaveData.emergencyTasks;
            if (records == null) return;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var card = records[i];
                if (!_game.IsReadyForFollowUp(card) || (_focusedReminder != null && card != _focusedReminder)) continue;
                DrawReminderEditor(card);
                GUILayout.Label("回诊 · " + card.date + "  " + card.title, _styleSectionHeader);
                var symptom = card.adviceId.StartsWith("yellow") ? EmergencySymptom.YellowLeaf : EmergencySymptom.Wilt;
                foreach (var option in _game.Assistant.GetOptions(symptom))
                {
                    if (_game.Assistant.GetAdvice(symptom, option.Id).Id == card.adviceId)
                        GUILayout.Label("初次观察：" + option.Label, _styleSmallBrown);
                }
                if (!string.IsNullOrEmpty(card.followUp))
                    GUILayout.Label(card.followUpDate + "  再次观察：" + card.followUp, _styleSmallBrown);
                else
                {
                    GUILayout.BeginHorizontal();
                    foreach (string result in FollowUpChoices)
                    {
                        if (GUILayout.Button(result, _styleActionBtn, GUILayout.Height(44f)))
                        {
                            card.reminder = string.Empty;
                            card.followUp = result;
                            card.followUpDate = DateTime.Now.ToString("yyyy-MM-dd");
                            _game.Save();
                        }
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(10f);
            }
        }

        private void DrawReminderEditor(EmergencyTaskSaveData card)
        {
            if (_focusedReminder == card && GUILayout.Button("返回全部回诊卡", _styleLinkBtn))
                _focusedReminder = null;
            if (!string.IsNullOrEmpty(card.reminder))
                GUILayout.Label("盆沿纸条 · " + card.reminder, _styleSmallBrown);
            if (_editingReminder == card)
            {
                _reminderDraft = GUILayout.TextField(_reminderDraft, 48, GUILayout.Height(42f));
                if (GUILayout.Button("夹到盆沿", _styleActionBtn) && !string.IsNullOrWhiteSpace(_reminderDraft))
                {
                    card.reminder = _reminderDraft.Trim();
                    _game.Save();
                    _editingReminder = null;
                }
            }
            else if (string.IsNullOrEmpty(card.followUp) && GUILayout.Button(
                string.IsNullOrEmpty(card.reminder) ? "给明天夹张纸条" : "改写纸条", _styleLinkBtn))
            {
                _editingReminder = card;
                _reminderDraft = string.IsNullOrEmpty(card.reminder) ? "明天看看最下面那片叶子" : card.reminder;
            }
            if (!string.IsNullOrEmpty(card.reminder) && GUILayout.Button("取下纸条", _styleLinkBtn))
            {
                card.reminder = string.Empty;
                _editingReminder = null;
                _game.Save();
            }
        }

        private static readonly string[] FollowUpChoices = { "好转", "没变化", "更明显" };

        private void DrawEmergencyTab(float width, float height)
        {
            GUILayout.Label("植物急救指南 · 对症排查", _styleSectionHeader);
            GUILayout.Label("发现叶片异常？选一个最明显的症状：", _styleSmallBrown);
            GUILayout.Space(10f);

            _emergencyScrollPos = GUILayout.BeginScrollView(_emergencyScrollPos, GUILayout.ExpandHeight(true));

            DrawFollowUpCards();
            // 症状大卡片（两格横排）
            GUILayout.BeginHorizontal();
            bool isYellow = _symptom == EmergencySymptom.YellowLeaf;
            bool isWilt = _symptom == EmergencySymptom.Wilt;

            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = isYellow ? TealLightColor : Color.white;
            if (GUILayout.Button("🍂 叶子发黄", _styleActionBtn, GUILayout.Height(56f)))
            {
                _symptom = EmergencySymptom.YellowLeaf;
                _selectedOptionId = string.Empty;
                _currentAdvice = null;
                PlantStageView view = GetPlantStageView();
                if (view != null) view.SetYellowing(true);
                ShowToast("🍂 观察到番茄出现发黄叶片，叶片正在变黄！");
            }

            GUI.backgroundColor = isWilt ? TealLightColor : Color.white;
            if (GUILayout.Button("🥀 叶子蔫了", _styleActionBtn, GUILayout.Height(56f)))
            {
                _symptom = EmergencySymptom.Wilt;
                _selectedOptionId = string.Empty;
                _currentAdvice = null;
                PlantStageView view = GetPlantStageView();
                if (view != null) view.SetHealthStatus(PlantHealthStatus.Wilted);
                ShowToast("🥀 叶片有些萎蔫，先摸摸盆土。");
            }
            GUI.backgroundColor = oldBg;
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);

            // 问答排查
            if (_symptom != EmergencySymptom.None)
            {
                GUILayout.Space(6f);
                Texture2D pic = _symptom == EmergencySymptom.YellowLeaf ? _texYellowLeaf : _texWiltLeaf;
                if (pic != null)
                {
                    Rect imgRect = GUILayoutUtility.GetRect(width, 100f, GUILayout.ExpandWidth(true));
                    GUI.DrawTexture(new Rect(imgRect.center.x - 50f, imgRect.y, 100f, 100f), pic, ScaleMode.ScaleToFit, true);
                }

                GUILayout.Label(_game.Assistant.GetQuestion(_symptom), _styleSectionHeader);
                GUILayout.Space(8f);

                IReadOnlyList<EmergencyOption> options = _game.Assistant.GetOptions(_symptom);
                for (int i = 0; i < options.Count; i++)
                {
                    EmergencyOption opt = options[i];
                    if (_symptom == EmergencySymptom.Wilt && opt.Id == "wilt_wet") continue;
                    if (_symptom == EmergencySymptom.Wilt && opt.Id == "wilt_dry")
                    {
                        if (GUILayout.Button("去盆边摸摸土", _styleActionBtn, GUILayout.Height(48f)))
                        {
                            _inspectWiltSoil = true;
                            _notebookOpen = _wateringSelected = _rulerOpen = false;
                            ShowToast("点一下花盆前沿内侧的土面");
                        }
                        if (_currentAdvice != null && _selectedOptionId != "wilt_unsure")
                            GUILayout.Label(_selectedOptionId == "wilt_wet" ? "刚才摸到：仍湿" : "刚才摸到：偏干", _styleSmallBrown);
                        continue;
                    }
                    bool sel = _selectedOptionId == opt.Id;
                    GUI.backgroundColor = sel ? TealLightColor : Color.white;
                    if (GUILayout.Button(opt.Label, _styleActionBtn, GUILayout.Height(48f)))
                    {
                        _selectedOptionId = opt.Id;
                        _currentAdvice = _game.Assistant.GetAdvice(_symptom, _selectedOptionId);
                    }
                    GUI.backgroundColor = oldBg;
                    GUILayout.Space(6f);
                }

                // 诊断建议卡片
                if (_currentAdvice != null)
                {
                    GUILayout.Space(10f);
                    Rect adviceRect = GUILayoutUtility.GetRect(width, 160f, GUILayout.ExpandWidth(true));
                    if (_texEmergencyCard != null)
                    {
                        GUI.DrawTexture(adviceRect, _texEmergencyCard, ScaleMode.StretchToFill, true);
                    }
                    else
                    {
                        Fill(adviceRect, CardBgColor);
                        Border(adviceRect, CardBorderColor);
                    }

                    GUI.Label(new Rect(adviceRect.x + 20f, adviceRect.y + 14f, adviceRect.width - 40f, 26f), "【对症建议】：", _styleSmallBrown);
                    GUI.Label(new Rect(adviceRect.x + 20f, adviceRect.y + 40f, adviceRect.width - 40f, 50f), _currentAdvice.Action, _styleSectionHeader);
                    GUI.Label(new Rect(adviceRect.x + 20f, adviceRect.y + 94f, adviceRect.width - 40f, 58f), "原因：" + _currentAdvice.Reason, _styleDetailText);

                    GUILayout.Space(12f);

                    // 加到今天待办大按钮
                    bool added = _game.IsAdviceAddedToday(_currentAdvice.Id);
                    string addTxt = added ? "✓ 此建议已加入今日手账" : "+ 将此建议加到今天打理";
                    GUI.backgroundColor = added ? TealLightColor : OrangeBtnColor;
                    if (GUILayout.Button(addTxt, _styleActionBtn, GUILayout.Height(54f)))
                    {
                        if (!added)
                        {
                            string tid;
                            if (_game.AddEmergencyAdviceToToday(_currentAdvice, out tid))
                            {
                                ShowToast("已盖入今日手账：" + _currentAdvice.TaskTitle);
                                _currentTab = 0; // 自动翻回今日打理
                            }
                        }
                    }
                    GUI.backgroundColor = oldBg;
                }
            }

            EndNotebookScrollView();
        }

        // ==========================================
        // 首次种植向导弹窗（手账扉页登记）
        // ==========================================
        private void DrawSetupModal()
        {
            Fill(FullScreenLayoutRect(), new Color(0f, 0f, 0f, 0.52f));

            float w = Mathf.Min(640f, _layoutSize.x - 40f);
            float h = Mathf.Min(650f, _layoutSize.y - 40f);
            Rect box = new Rect((_layoutSize.x - w) * 0.5f, (_layoutSize.y - h) * 0.5f, w, h);

            GUI.Box(box, GUIContent.none, _styleNotebookPanel);

            GUILayout.BeginArea(new Rect(box.x + 32f, box.y + 26f, box.width - 64f, box.height - 52f));
            GUILayout.Label("📖 窗边小番茄 · 养护手账登记", _styleSectionHeader);
            GUILayout.Label("第一次开阳台，先登记朝向与打理时间，为你生成专属四周手账日历：", _styleDetailText);
            GUILayout.Space(12f);

            GUILayout.Label("1. 阳台朝向：", _styleSectionHeader);
            GUILayout.BeginHorizontal();
            DrawChoiceBtn("朝东", "上午光照", ref _setupOrientation);
            DrawChoiceBtn("朝南", "全天光照", ref _setupOrientation);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawChoiceBtn("朝西", "下午光照", ref _setupOrientation);
            DrawChoiceBtn("朝北", "散射光为主", ref _setupOrientation);
            GUILayout.EndHorizontal();

            GUILayout.Space(12f);
            GUILayout.Label("2. 每天打理时间：", _styleSectionHeader);
            GUILayout.BeginHorizontal();
            DrawChoiceBtn("5 分钟", "每天 1 个主任务", ref _setupCareTime);
            DrawChoiceBtn("15 分钟", "主任务 + 深度观察", ref _setupCareTime);
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();

            bool ready = !string.IsNullOrEmpty(_setupOrientation) && !string.IsNullOrEmpty(_setupCareTime);
            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = ready ? TealColor : DoneGrey;
            if (GUILayout.Button(ready ? "🌱 开启 28 天养护手账" : "请先选择朝向与时间", _styleActionBtn, GUILayout.Height(56f)))
            {
                if (ready)
                {
                    _game.SelectOrientation(_setupOrientation);
                    _game.SelectCareTime(_setupCareTime);
                    _viewDayIndex = _game.TodayIndex;
                    _viewWeek = Mathf.Clamp(_viewDayIndex / 7, 0, 3);
                    SetStageForDay(_viewDayIndex);
                    _notebookOpen = true; // 开启手账本！
                    ShowToast("手账日历已生成！翻开第一页开始打理。");
                }
            }
            GUI.backgroundColor = oldBg;

            GUILayout.EndArea();
        }

        private void DrawChoiceBtn(string title, string desc, ref string current)
        {
            bool sel = current == title;
            Color oldBg = GUI.backgroundColor;
            GUI.backgroundColor = sel ? TealLightColor : Color.white;
            if (GUILayout.Button(title + "\n<size=15>" + desc + "</size>", _styleActionBtn, GUILayout.Height(60f)))
            {
                current = title;
            }
            GUI.backgroundColor = oldBg;
        }

        // ==========================================
        // 浮动提示（Toast）
        // ==========================================
        private void ShowToast(string message)
        {
            _toastMessage = message;
            _toastTimer = 3.2f;
        }

        private void DrawToast()
        {
            if (_toastTimer <= 0f || string.IsNullOrEmpty(_toastMessage))
            {
                return;
            }

            float toastW = Mathf.Min(560f, _layoutSize.x - 40f);
            float toastH = 54f;
            float toastX = (_layoutSize.x - toastW) * 0.5f;
            float toastY = 82f;

            Rect toastRect = new Rect(toastX, toastY, toastW, toastH);
            GUI.Box(toastRect, _toastMessage, _styleToast);
        }

        // ==========================================
        // 样式与贴图加载
        // ==========================================
        private void EnsureStyles()
        {
            if (_stylesReady)
            {
                return;
            }

            _font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "微软雅黑", "PingFang SC", "SimHei", "Heiti SC", "Arial" }, 20);
            if (_font == null)
            {
                _font = GUI.skin.font;
            }

            GUI.skin.font = _font;

            // 加载素材
            _texPanel = Resources.Load<Texture2D>("MicroGarden/Art/UI/PanelTask");
            _texButton = Resources.Load<Texture2D>("MicroGarden/Art/UI/ButtonBase");
            _texStamp = Resources.Load<Texture2D>("MicroGarden/Art/UI/StampLeaf");
            _texEmergencyCard = Resources.Load<Texture2D>("MicroGarden/Art/UI/EmergencyCard");
            _texCalendarBase = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/CalendarBase");
            _texDayDefault = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/DayDefault");
            _texDaySelected = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/DaySelected");
            _texDayToday = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/DayToday");
            _texWeekTab = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/WeekTab");
            _texYellowLeaf = Resources.Load<Texture2D>("MicroGarden/Art/Emergency/YellowLeaf");
            _texWiltLeaf = Resources.Load<Texture2D>("MicroGarden/Art/Emergency/WiltLeaf");
            _texArrowPrev = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/ArrowPrev");
            _texArrowNext = Resources.Load<Texture2D>("MicroGarden/Art/Calendar/ArrowNext");
            _texWateringCan = Resources.Load<Texture2D>("MicroGarden/Art/Tools/WateringCan");
            _texPruner = Resources.Load<Texture2D>("MicroGarden/Art/Tools/Pruner");
            _texRake = Resources.Load<Texture2D>("MicroGarden/Art/Tools/Rake");
            _wetSoil = Resources.Load<Texture2D>("MicroGarden/Art/Plant/SoilWet");
            _drySoil = Resources.Load<Texture2D>("MicroGarden/Art/Plant/SoilDry");
            _texTrowel = Resources.Load<Texture2D>("MicroGarden/Art/Tools/Trowel");
            _texSprayer = Resources.Load<Texture2D>("MicroGarden/Art/Tools/Sprayer");
            _texWaterDrop = Resources.Load<Texture2D>("MicroGarden/Art/Fx/WaterDrop");
            _texWaterRipple = Resources.Load<Texture2D>("MicroGarden/Art/Fx/WaterRipple");
            _texMarkLeafRing = Resources.Load<Texture2D>("MicroGarden/Art/Emergency/MarkLeafRing");
            _texMarkSoilRing = Resources.Load<Texture2D>("MicroGarden/Art/Emergency/MarkSoilRing");

            // 手账本纸质底板（38px 九宫格）
            _styleNotebookPanel = MakeBoxStyle(_texPanel, 38, PaperColor);

            // 字体样式
            _styleNotebookTitle = MakeLabel(24, Color.white, FontStyle.Bold, false);
            _styleNotebookTitle.alignment = TextAnchor.MiddleCenter;

            _styleTaskTitle = MakeLabel(21, InkDark, FontStyle.Bold, false);
            _styleTaskTitleDone = MakeLabel(21, DoneGrey, FontStyle.Normal, false);

            _styleDetailText = MakeLabel(17, InkDark, FontStyle.Normal, true);
            _styleSectionHeader = MakeLabel(22, InkDark, FontStyle.Bold, false);
            _styleSmallBrown = MakeLabel(16, MutedBrown, FontStyle.Normal, false);
            _stylePageInfo = MakeLabel(18, Color.white, FontStyle.Bold, false);
            _stylePageInfo.alignment = TextAnchor.MiddleCenter;

            // 侧边书签标签
            _styleTabNormal = MakeLabel(19, InkDark, FontStyle.Normal, false);
            _styleTabNormal.alignment = TextAnchor.MiddleCenter;
            _styleTabActive = new GUIStyle(_styleTabNormal) { fontStyle = FontStyle.Bold };

            // 任务操作大按钮（通用）
            _styleActionBtn = MakeArtButton(18, InkDark, _texButton);
            _controlCaption = MakeLabel(21, InkDark, FontStyle.Bold, false);
            _controlCaption.alignment = TextAnchor.MiddleCenter;

            // 任务操作大按钮（亮眼暖橙）
            _styleActionBtnOrange = MakeArtButton(19, Color.white, _texButton);

            // 已完成红色圆印章文字（完全还原参考图猫猫完成红章）
            _styleStampText = MakeLabel(19, new Color(0.78f, 0.18f, 0.16f, 1f), FontStyle.Bold, false);
            _styleStampText.alignment = TextAnchor.MiddleCenter;

            // 关闭按钮
            _styleCloseBtn = MakeArtButton(22, Color.white, _texButton);

            // 详细展开链接
            _styleLinkBtn = new GUIStyle(GUI.skin.button);
            _styleLinkBtn.font = _font;
            _styleLinkBtn.fontSize = 15;
            _styleLinkBtn.normal.textColor = new Color(0.24f, 0.48f, 0.65f, 1f);
            _styleLinkBtn.hover.textColor = OrangeBtnColor;
            _styleLinkBtn.normal.background = null;
            _styleLinkBtn.hover.background = null;
            _styleLinkBtn.alignment = TextAnchor.MiddleLeft;

            // 底部小工具按钮
            _styleToolBtn = new GUIStyle(GUI.skin.button);
            _styleToolBtn.normal.background = _texButton != null ? _texButton : MakeSolidTex(CardBgColor);
            _styleToolBtn.hover.background = _styleToolBtn.normal.background;
            _styleToolBtn.active.background = _styleToolBtn.normal.background;
            _styleToolBtn.border = new RectOffset(20, 20, 20, 20);

            // Toast
            _styleToast = MakeLabel(18, Color.white, FontStyle.Bold, false);
            _styleToast.alignment = TextAnchor.MiddleCenter;
            _styleToast.normal.background = MakeSolidTex(new Color(0.20f, 0.44f, 0.36f, 0.95f));

            _stylesReady = true;
        }

        private GUIStyle MakeLabel(int size, Color color, FontStyle fontStyle, bool wrap)
        {
            GUIStyle s = new GUIStyle(GUI.skin.label);
            s.font = _font;
            s.fontSize = size;
            s.fontStyle = fontStyle;
            s.normal.textColor = color;
            s.wordWrap = wrap;
            s.richText = true;
            return s;
        }

        private GUIStyle MakeArtButton(int size, Color textColor, Texture2D bg)
        {
            GUIStyle s = new GUIStyle(GUI.skin.button);
            s.font = _font;
            s.fontSize = size;
            s.normal.background = bg != null ? bg : MakeSolidTex(CardBgColor);
            s.hover.background = s.normal.background;
            s.active.background = s.normal.background;
            s.normal.textColor = textColor;
            s.hover.textColor = textColor;
            s.active.textColor = textColor;
            s.border = new RectOffset(26, 26, 24, 24);
            s.padding = new RectOffset(10, 10, 6, 6);
            s.alignment = TextAnchor.MiddleCenter;
            s.richText = true;
            return s;
        }

        private static GUIStyle MakeBoxStyle(Texture2D texture, int border, Color fallback)
        {
            GUIStyle s = new GUIStyle(GUI.skin.box);
            s.normal.background = texture != null ? texture : MakeSolidTex(fallback);
            s.border = new RectOffset(border, border, border, border);
            return s;
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static void RotateLayoutAroundPivot(float angle, Vector2 pivot)
        {
            Vector3 point = new Vector3(pivot.x, pivot.y, 0f);
            GUI.matrix = GUI.matrix
                * Matrix4x4.TRS(point, Quaternion.Euler(0f, 0f, angle), Vector3.one)
                * Matrix4x4.Translate(-point);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Border(Rect rect, Color color)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, 1f), color);
            Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
            Fill(new Rect(rect.x, rect.y, 1f, rect.height), color);
            Fill(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
        }

        private void SetStageForDay(int dayIndex)
        {
            PlantStageView view = GetPlantStageView();
            if (view != null)
            {
                view.SetWeek(Mathf.Clamp(dayIndex / 7, 0, 3));
            }
        }

        private Vector2 SoilPixelToLayout(SpriteRenderer renderer, Sprite sprite, float x, float y)
        {
            Vector2 pixel = Vector2.Scale(new Vector2(x / 640f, 1f - y / 640f), sprite.rect.size);
            return ScreenToLayout(_camera.WorldToScreenPoint(renderer.transform.TransformPoint(
                (pixel - sprite.pivot) / sprite.pixelsPerUnit)));
        }

        private void DrawWateringGesture()
        {
            if (_notebookOpen)
            {
                _wateringSelected = false;
                _wateringStart = -1f;
                return;
            }
            var plant = GetPlantStageView();
            var renderer = plant != null ? plant.GetComponent<SpriteRenderer>() : null;
            if (renderer == null || renderer.sprite == null || _camera == null) return;
            var sprite = renderer.sprite;
            // Exposed soil in front of the stem, shared by the four 640px plant illustrations.
            Vector2 tl = SoilPixelToLayout(renderer, sprite, 230f, 439f);
            Vector2 br = SoilPixelToLayout(renderer, sprite, 408f, 489f);
            Rect patch = Rect.MinMaxRect(tl.x, tl.y, br.x, br.y);
            Texture2D surface = _game.SoilIsWet ? _wetSoil : _drySoil;
            if (surface != null) GUI.DrawTexture(patch, surface);
            Rect target = Rect.MinMaxRect(tl.x - 5f, tl.y - 12f, br.x + 5f, br.y + 5f);
            if (!_wateringSelected)
            {
                Event tap = Event.current;
                if (!_rulerOpen && tap.type == EventType.MouseDown && tap.button == 0
                    && target.Contains(tap.mousePosition) && !_reminderBounds.Contains(tap.mousePosition)
                    && !_rulerBounds.Contains(tap.mousePosition))
                {
                    bool wet = _game.SoilIsWet;
                    if (_inspectWiltSoil)
                    {
                        _inspectWiltSoil = false;
                        OpenEmergencyTab();
                        _symptom = EmergencySymptom.Wilt;
                        _selectedOptionId = wet ? "wilt_wet" : "wilt_dry";
                        _currentAdvice = _game.Assistant.GetAdvice(_symptom, _selectedOptionId);
                    }
                    ShowToast(wet ? "摸了摸盆土：仍湿" : "摸了摸盆土：偏干");
                    tap.Use();
                }
                return;
            }
            GUI.Label(new Rect(target.x, target.y - 24f, 180f, 36f), "按住盆土浇水", _styleSmallBrown);
            Event evt = Event.current;
            if (evt.type == EventType.MouseDown && evt.button == 0 && target.Contains(evt.mousePosition))
            {
                _wateringStart = Time.unscaledTime;
                evt.Use();
            }
            if (_wateringStart < 0f) return;
            float progress = Mathf.Clamp01(Time.unscaledTime - _wateringStart);
            Fill(new Rect(patch.x, patch.yMax, patch.width * progress, 3f), TealColor);
            if (evt.type == EventType.MouseDrag && !target.Contains(evt.mousePosition))
            {
                _wateringStart = -1f;
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp)
            {
                _wateringStart = -1f;
                if (progress >= 1f && target.Contains(evt.mousePosition))
                {
                    _wateringSelected = false;
                    _game.Water();
                    TaskInstance rescue = _game.GetTodayAdviceTask("wilt_dry");
                    if (rescue != null && rescue.Status != TaskStatus.Completed)
                        _game.ForceCompleteTask(rescue.Definition.Id);
                    TriggerVisualFx("water");
                    ShowToast("浇水完成");
                }
                evt.Use();
            }
        }

        private void DrawWoodPlaque(Rect rect, string caption)
        {
            if (_texButton != null) GUI.DrawTexture(rect, _texButton, ScaleMode.StretchToFill);
            else Fill(rect, PaperColor);
            GUI.Label(rect, caption, _controlCaption);
        }

        private bool DrawPaperButton(Rect rect, string caption)
        {
            DrawWoodPlaque(rect, caption);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private Rect GetRightControlsRect()
        {
            return new Rect(_layoutSize.x - 272f - 16f, 16f, 272f, 402f);
        }

        private Rect GetToolBarRect()
        {
            float width = ToolCount * toolBtnWidth + (ToolCount - 1) * toolSpacing + 44f;
            float height = toolBtnHeight + 16f;
            float x = (_layoutSize.x - width) * 0.5f + toolBarOffsetX;
            float y = _layoutSize.y - height - toolBarOffsetY;
            return new Rect(Mathf.Clamp(x, 0f, _layoutSize.x - width),
                Mathf.Clamp(y, 0f, _layoutSize.y - height), width, height);
        }

        private bool IsPlantHit(Vector3 mousePos)
        {
            if (_camera == null)
            {
                _camera = Camera.main;
                if (_camera == null) _camera = FindObjectOfType<Camera>();
            }

            Collider2D col = GetPlantCollider();
            if (_camera == null || col == null)
            {
                return false;
            }

            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 10f));
            return col.OverlapPoint(new Vector2(world.x, world.y));
        }
    }
}
