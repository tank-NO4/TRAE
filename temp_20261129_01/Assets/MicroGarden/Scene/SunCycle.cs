using System;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 2D 阳台的太阳日升日落动态特效：
    /// 1. 晨曦日出（朝霞粉橙、晨光渐明、阳光低照）
    /// 2. 正午烈日（璀璨金黄、天蓝如洗、光芒盛放并缓缓旋转）
    /// 3. 暮色日落（浓郁晚霞橘红、落日斜阳、晚风余晖）
    /// 4. 静谧月夜（银白月光、幽蓝夜空）
    /// 支持系统时间跟随，也支持快捷键（1日出、2正午、3日落、4月夜、0系统时间）或UI一键切换！
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SunCycle : MonoBehaviour
    {
        public SpriteRenderer sunRenderer;
        public Transform[] rayTransforms;
        public SpriteRenderer skyRenderer;
        public SpriteRenderer wallRenderer;
        public Camera targetCamera;
        public bool useSystemTime;
        private const float DayLengthSeconds = 30f;
        public event Action DayElapsed;

        [Header("光芒旋转速度")]
        public float rayRotationSpeed = 12f;

        // 目标状态与平滑过渡
        private Vector3 _targetSunPos = new Vector3(-6.4f, 2.85f, 0f);
        private Color _targetSunColor = new Color(1f, 0.72f, 0.36f);
        private Color _targetSkyColor = new Color(0.84f, 0.9f, 0.96f);
        private Color _targetWallColor = new Color(1f, 0.97f, 0.9f);
        private float _targetSunScale = 1f;

        private Vector3 _currentSunPos;
        private Color _currentSunColor;
        private Color _currentSkyColor;
        private Color _currentWallColor;
        private float _currentSunScale = 1f;

        private float _rayRotationAngle = 0f;
        private int _lastMinute = -1;
        private bool _initialized = false;

        // 当前虚拟时刻（联动时钟 GardenClock）
        private int _currentHour = 12;
        private int _currentMinute = 0;
        private float _virtualSecondTimer = 0f;

        public int CurrentHour => _currentHour;
        public int CurrentMinute => _currentMinute;

        /// <summary>
        /// 获取当前的太阳联动时间（时、分、秒）。
        /// 系统时间模式下跟随真实时钟；快捷时间模式下由太阳时刻与平滑秒数驱动。
        /// </summary>
        public void GetCurrentTime(out int hour, out int minute, out int second)
        {
            if (useSystemTime)
            {
                DateTime now = DateTime.Now;
                hour = now.Hour;
                minute = now.Minute;
                second = now.Second;
            }
            else
            {
                hour = _currentHour;
                minute = _currentMinute;
                second = Mathf.Clamp((int)_virtualSecondTimer, 0, 59);
            }
        }

        private Sprite _dayArt;
        private Sprite _nightArt;

        private static Sprite LoadSkyArt(string name)
        {
            Texture2D texture = Resources.Load<Texture2D>("MicroGarden/Art/Scene/" + name);
            if (texture == null) return null;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width / 1.75f);
        }

        private void OnDestroy()
        {
            if (_dayArt != null) Destroy(_dayArt);
            if (_nightArt != null) Destroy(_nightArt);
        }

        private void Start()
        {
            _dayArt = LoadSkyArt("BalconySun");
            _nightArt = LoadSkyArt("BalconyMoon");
            _currentSunPos = _targetSunPos;
            _currentSunColor = _targetSunColor;
            _currentSkyColor = _targetSkyColor;
            _currentWallColor = _targetWallColor;

            if (useSystemTime)
            {
                DateTime now = DateTime.Now;
                Apply(now.Hour, now.Minute, true);
            }
            else
            {
                Apply(0, 0, true);
            }

            _initialized = true;
        }

        private void Update()
        {
            HandleHotkeys();

            // 时间驱动
            if (useSystemTime)
            {
                DateTime now = DateTime.Now;
                _currentHour = now.Hour;
                _currentMinute = now.Minute;
                int minute = now.Hour * 60 + now.Minute;
                if (minute != _lastMinute)
                {
                    _lastMinute = minute;
                    Apply(now.Hour, now.Minute, false);
                }
            }
            else
            {
                const float secondsPerDay = 86400f;
                float seconds = _currentHour * 3600f + _currentMinute * 60f + _virtualSecondTimer
                    + Time.deltaTime * (secondsPerDay / DayLengthSeconds);
                bool newDay = seconds >= secondsPerDay;
                seconds %= secondsPerDay;
                _virtualSecondTimer = seconds % 60f;
                Apply((int)(seconds / 3600f), (int)(seconds / 60f) % 60, false);
                if (newDay) DayElapsed?.Invoke();
            }

            // 平滑插值动画（使得日出/正午/日落切换如丝般顺滑自然）
            float lerpSpeed = 4f * Time.deltaTime;
            _currentSunPos = Vector3.Lerp(_currentSunPos, _targetSunPos, lerpSpeed);
            _currentSunColor = Color.Lerp(_currentSunColor, _targetSunColor, lerpSpeed);
            _currentSkyColor = Color.Lerp(_currentSkyColor, _targetSkyColor, lerpSpeed);
            _currentWallColor = Color.Lerp(_currentWallColor, _targetWallColor, lerpSpeed);
            _currentSunScale = Mathf.Lerp(_currentSunScale, _targetSunScale, lerpSpeed);

            // 光芒持续缓缓旋转
            _rayRotationAngle = (_rayRotationAngle + rayRotationSpeed * Time.deltaTime) % 360f;

            // 渲染呈现
            RenderSunState();
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                SetMorning();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                SetNoon();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                SetSunset();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                SetNight();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha0))
            {
                useSystemTime = true;
                _lastMinute = -1;
            }
        }

        public void SetMorning()
        {
            useSystemTime = false;
            _virtualSecondTimer = 0f;
            Apply(7, 30, false);
        }

        public void SetNoon()
        {
            useSystemTime = false;
            _virtualSecondTimer = 0f;
            Apply(12, 0, false);
        }

        public void SetSunset()
        {
            useSystemTime = false;
            _virtualSecondTimer = 0f;
            Apply(18, 15, false);
        }

        public void SetNight()
        {
            useSystemTime = false;
            _virtualSecondTimer = 0f;
            Apply(22, 0, false);
        }

        /// <summary>
        /// 自定义设置当前时刻（如 8 点 30 分），同步驱动太阳与时钟
        /// </summary>
        public void SetTime(int hour, int minute)
        {
            useSystemTime = false;
            _virtualSecondTimer = 0f;
            Apply(hour, minute, false);
        }

        /// <summary>
        /// 按指定时刻计算太阳轨迹、天空色彩与光芒特性
        /// </summary>
        public void Apply(int hour, int minute, bool instant = false)
        {
            _currentHour = Mathf.Clamp(hour, 0, 23);
            _currentMinute = Mathf.Clamp(minute, 0, 59);
            float time = _currentHour + (_currentMinute + _virtualSecondTimer / 60f) / 60f;

            if (time < 5.5f || time >= 20.5f)
            {
                ApplyNightInternal(time);
            }
            else
            {
                ApplyDayInternal(time);
            }

            if (instant || !_initialized)
            {
                _currentSunPos = _targetSunPos;
                _currentSunColor = _targetSunColor;
                _currentSkyColor = _targetSkyColor;
                _currentWallColor = _targetWallColor;
                _currentSunScale = _targetSunScale;
            }
        }

        private void ApplyDayInternal(float time)
        {
            // 归一化白天时间进程：0.0 (5:30 清晨) -> 0.5 (12:00 正午) -> 1.0 (20:30 黄昏落日)
            float t = Mathf.Clamp01((time - 5.5f) / 15f);

            // 太阳运行弧度曲线（抛物线天穹轨迹）
            float arc = Mathf.Sin(t * Mathf.PI);

            // 1. 太阳位置：从左上方朝霞位置移动至天顶，再滑落至右侧栏杆地平线
            _targetSunPos = new Vector3(Mathf.Lerp(-6.5f, 4.2f, t), 2.5f + arc * 2.2f, 0f);

            // 2. 太阳颜色：
            // 日出：柔美暖粉橙 (#FFA56E)
            // 中午：耀眼纯净金黄白 (#FFF7C6)
            // 日落：炽烈晚霞绯红 (#FF5226)
            Color dawnSun = new Color(1f, 0.68f, 0.42f, 1f);
            Color noonSun = new Color(1f, 0.96f, 0.72f, 1f);
            Color duskSun = new Color(1f, 0.38f, 0.18f, 1f);
            _targetSunColor = Gradient3(dawnSun, noonSun, duskSun, t);

            // 3. 天空颜色：
            // 日出：晨光粉蓝朝霞 (#E2D2F2 -> #B4DCF8)
            // 中午：通透明澈晴空蓝 (#72BCF6)
            // 日落：漫天晚霞橙红金紫 (#F87C4A -> #A25268)
            Color dawnSky = new Color(0.86f, 0.82f, 0.94f, 1f);
            Color noonSky = new Color(0.56f, 0.80f, 0.96f, 1f);
            Color duskSky = new Color(0.96f, 0.52f, 0.34f, 1f);
            _targetSkyColor = Gradient3(dawnSky, noonSky, duskSky, t);

            // 4. 阳台墙面光照反射：
            Color dawnWall = new Color(1f, 0.94f, 0.88f, 1f);
            Color noonWall = Color.white;
            Color duskWall = new Color(1f, 0.86f, 0.76f, 1f);
            _targetWallColor = Gradient3(dawnWall, noonWall, duskWall, t);

            // 5. 太阳大小脉动：正午太阳更炽盛饱满
            _targetSunScale = 1f + arc * 0.18f;
        }

        private void ApplyNightInternal(float time)
        {
            // 月夜：高悬中天，柔和银蓝冷色
            float t = Mathf.Repeat(time - 20.5f, 24f) / 9f;
            _targetSunPos = new Vector3(Mathf.Lerp(4.2f, -6.5f, t), 2.5f + Mathf.Sin(t * Mathf.PI) * 1.9f, 0f);
            _targetSunColor = new Color(0.88f, 0.93f, 1f, 0.95f);
            _targetSkyColor = new Color(0.12f, 0.16f, 0.28f, 1f);
            _targetWallColor = new Color(0.72f, 0.76f, 0.88f, 1f);
            _targetSunScale = 0.92f;
        }

        private void RenderSunState()
        {
            bool hasPaintedSprite = false;
            // 太阳主体渲染
            if (sunRenderer != null)
            {
                sunRenderer.transform.localPosition = _currentSunPos;
                sunRenderer.transform.localScale = Vector3.one * _currentSunScale;
                int minute = _currentHour * 60 + _currentMinute;
                Sprite art = minute >= 330 && minute < 1230 ? _dayArt : _nightArt;
                if (art != null)
                {
                    sunRenderer.sprite = art;
                    sunRenderer.color = Color.Lerp(Color.white, _currentSunColor, 0.34f);
                    if (rayTransforms != null)
                        foreach (Transform ray in rayTransforms)
                            if (ray != null && ray.gameObject.activeSelf) ray.gameObject.SetActive(false);
                    hasPaintedSprite = true;
                }
                else sunRenderer.color = _currentSunColor;
            }

            // 太阳光芒渲染（8 道光芒围绕太阳缓慢旋转）
            if (!hasPaintedSprite && rayTransforms != null)
            {
                int rayCount = rayTransforms.Length;
                for (int i = 0; i < rayCount; i++)
                {
                    Transform ray = rayTransforms[i];
                    if (ray == null)
                    {
                        continue;
                    }

                    float angle = (i * (360f / rayCount) + _rayRotationAngle) % 360f;
                    double radian = angle * Math.PI / 180.0;
                    float dist = 1.35f * _currentSunScale;

                    ray.localPosition = _currentSunPos + new Vector3((float)Math.Sin(radian) * dist,
                        (float)Math.Cos(radian) * dist, 0f);
                    ray.localEulerAngles = new Vector3(0f, 0f, -angle);

                    SpriteRenderer rayRenderer = ray.GetComponent<SpriteRenderer>();
                    if (rayRenderer != null)
                    {
                        Color rayColor = _currentSunColor;
                        rayColor.a = 0.85f;
                        rayRenderer.color = rayColor;
                    }
                }
            }

            // 天空背景与相机底色
            if (skyRenderer != null)
            {
                skyRenderer.color = _currentSkyColor;
            }

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = _currentSkyColor;
            }

            // 墙面环境光反射
            if (wallRenderer != null)
            {
                wallRenderer.color = _currentWallColor;
            }
        }

        private static Color Gradient3(Color morning, Color noon, Color evening, float t)
        {
            return t < 0.5f
                ? Color.Lerp(morning, noon, t * 2f)
                : Color.Lerp(noon, evening, (t - 0.5f) * 2f);
        }
    }
}
