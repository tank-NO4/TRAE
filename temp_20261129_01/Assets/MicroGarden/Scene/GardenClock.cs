using System;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 墙上的时钟：指针与下方数字时间（HH:mm:ss）联动太阳（SunCycle）。
    /// 在系统时间模式下跟随真实时间走动，在太阳时间（日出/正午/日落/月夜）模式下与光影时刻完全同步！
    /// </summary>
    public sealed class GardenClock : MonoBehaviour
    {
        [SerializeField] private Transform _hourHand;
        [SerializeField] private Transform _minuteHand;
        [SerializeField] private Transform _secondHand;
        [SerializeField] private TextMesh _digitalText;
        [SerializeField] private SunCycle _sunCycle;

        private int _lastSecond = -1;
        private bool _isFirstTick = true;

        private void Awake()
        {
            if (_sunCycle == null)
            {
                _sunCycle = FindObjectOfType<SunCycle>();
            }
        }

        private void Start()
        {
            if (_sunCycle == null)
            {
                _sunCycle = FindObjectOfType<SunCycle>();
            }
            Tick(true);
        }

        public void Setup(Transform hourHand, Transform minuteHand, Transform secondHand, TextMesh digitalText)
        {
            _hourHand = hourHand;
            _minuteHand = minuteHand;
            _secondHand = secondHand;
            _digitalText = digitalText;
            if (_sunCycle == null)
            {
                _sunCycle = FindObjectOfType<SunCycle>();
            }
            Tick(true);
        }

        private void Update()
        {
            Tick(false);
        }

        private void Tick(bool instant = false)
        {
            int hour;
            int minute;
            int second;

            if (_sunCycle != null)
            {
                _sunCycle.GetCurrentTime(out hour, out minute, out second);
            }
            else
            {
                DateTime now = DateTime.Now;
                hour = now.Hour;
                minute = now.Minute;
                second = now.Second;
            }

            // 计算指针角度（顺时针为负 Z 轴旋转）
            float targetHourAngle = -((hour % 12) * 30f + minute * 0.5f + second * (0.5f / 60f));
            float targetMinuteAngle = -(minute * 6f + second * 0.1f);
            float targetSecondAngle = -second * 6f;

            Quaternion targetHourRot = Quaternion.Euler(0f, 0f, targetHourAngle);
            Quaternion targetMinuteRot = Quaternion.Euler(0f, 0f, targetMinuteAngle);
            Quaternion targetSecondRot = Quaternion.Euler(0f, 0f, targetSecondAngle);

            if (instant || _isFirstTick)
            {
                _isFirstTick = false;
                if (_hourHand != null) _hourHand.localRotation = targetHourRot;
                if (_minuteHand != null) _minuteHand.localRotation = targetMinuteRot;
                if (_secondHand != null) _secondHand.localRotation = targetSecondRot;
            }
            else
            {
                // 时针分针在快捷键切换时刻时平滑顺畅旋转到位
                float handSpeed = 720f * Time.deltaTime;
                if (_hourHand != null)
                {
                    _hourHand.localRotation = Quaternion.RotateTowards(_hourHand.localRotation, targetHourRot, handSpeed);
                }

                if (_minuteHand != null)
                {
                    _minuteHand.localRotation = Quaternion.RotateTowards(_minuteHand.localRotation, targetMinuteRot, handSpeed);
                }

                if (_secondHand != null)
                {
                    _secondHand.localRotation = Quaternion.RotateTowards(_secondHand.localRotation, targetSecondRot, 1440f * Time.deltaTime);
                }
            }

            // 数字时间更新（HH:mm:ss）
            if (_digitalText != null && second != _lastSecond)
            {
                _lastSecond = second;
                _digitalText.text = string.Format("{0:D2}:{1:D2}:{2:D2}", hour, minute, second);
            }
        }
    }
}
