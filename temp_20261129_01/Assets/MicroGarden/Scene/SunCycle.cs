using System;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 2D 阳台的太阳“早 / 中 / 晚”变化：
    /// 太阳沿弧线移动，颜色由暖橙 → 明亮黄 → 落日橙，同时改变天空与墙面色调。
    /// 夜间（20:00 - 6:00）切换为冷色月光。
    /// </summary>
    public sealed class SunCycle : MonoBehaviour
    {
        public SpriteRenderer sunRenderer;
        public Transform[] rayTransforms;
        public SpriteRenderer skyRenderer;
        public SpriteRenderer wallRenderer;
        public Camera targetCamera;
        public bool useSystemTime = true;

        private int _lastMinute = -1;

        private void Update()
        {
            HandleHotkeys();

            if (!useSystemTime)
            {
                return;
            }

            DateTime now = DateTime.Now;
            int minute = now.Hour * 60 + now.Minute;
            if (minute == _lastMinute)
            {
                return;
            }

            _lastMinute = minute;
            Apply(now.Hour, now.Minute);
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                useSystemTime = false;
                Apply(8, 0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                useSystemTime = false;
                Apply(12, 0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                useSystemTime = false;
                Apply(18, 0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha0))
            {
                useSystemTime = true;
                _lastMinute = -1;
            }
        }

        /// <summary>按指定时刻刷新太阳、光芒、天空与墙面颜色。</summary>
        public void Apply(int hour, int minute)
        {
            float time = hour + minute / 60f;
            if (time < 6f || time >= 20f)
            {
                ApplyNight();
                return;
            }

            float t = Mathf.Clamp01((time - 6f) / 14f);
            float arc = Mathf.Sin(t * Mathf.PI);

            Vector3 sunPosition = new Vector3(Mathf.Lerp(-6.4f, 3.8f, t), 2.85f + arc * 1.5f, 0f);
            Color sunColor = Gradient(new Color(1f, 0.72f, 0.36f), new Color(1f, 0.93f, 0.52f),
                new Color(1f, 0.5f, 0.26f), t);
            Color skyColor = Gradient(new Color(0.84f, 0.9f, 0.96f), new Color(0.72f, 0.86f, 0.96f),
                new Color(0.94f, 0.66f, 0.5f), t);
            Color wallColor = Gradient(new Color(1f, 0.97f, 0.9f), Color.white, new Color(1f, 0.9f, 0.78f), t);

            ApplyState(sunPosition, sunColor, skyColor, wallColor);
        }

        private void ApplyNight()
        {
            ApplyState(new Vector3(0f, 4.2f, 0f), new Color(0.88f, 0.92f, 1f),
                new Color(0.14f, 0.19f, 0.32f), new Color(0.78f, 0.8f, 0.9f));
        }

        private void ApplyState(Vector3 sunPosition, Color sunColor, Color skyColor, Color wallColor)
        {
            if (sunRenderer != null)
            {
                sunRenderer.transform.localPosition = sunPosition;
                sunRenderer.color = sunColor;
            }

            if (rayTransforms != null)
            {
                for (int i = 0; i < rayTransforms.Length; i++)
                {
                    Transform ray = rayTransforms[i];
                    if (ray == null)
                    {
                        continue;
                    }

                    float angle = i * 45f;
                    double radian = angle * Math.PI / 180.0;
                    ray.localPosition = sunPosition + new Vector3((float)Math.Sin(radian) * 1.3f,
                        (float)Math.Cos(radian) * 1.3f, 0f);
                    ray.localEulerAngles = new Vector3(0f, 0f, -angle);
                    SpriteRenderer rayRenderer = ray.GetComponent<SpriteRenderer>();
                    if (rayRenderer != null)
                    {
                        rayRenderer.color = sunColor;
                    }
                }
            }

            if (skyRenderer != null)
            {
                skyRenderer.color = skyColor;
            }

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = skyColor;
            }

            if (wallRenderer != null)
            {
                wallRenderer.color = wallColor;
            }
        }

        private static Color Gradient(Color morning, Color noon, Color evening, float t)
        {
            return t < 0.5f
                ? Color.Lerp(morning, noon, t * 2f)
                : Color.Lerp(noon, evening, (t - 0.5f) * 2f);
        }
    }
}
