using System;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 墙上的时钟：指针按系统时间实时转动，下方数字显示 HH:mm:ss。
    /// </summary>
    public sealed class GardenClock : MonoBehaviour
    {
        [SerializeField] private Transform _hourHand;
        [SerializeField] private Transform _minuteHand;
        [SerializeField] private Transform _secondHand;
        [SerializeField] private TextMesh _digitalText;
        private int _lastSecond = -1;

        public void Setup(Transform hourHand, Transform minuteHand, Transform secondHand, TextMesh digitalText)
        {
            _hourHand = hourHand;
            _minuteHand = minuteHand;
            _secondHand = secondHand;
            _digitalText = digitalText;
            Tick();
        }

        private void Update()
        {
            Tick();
        }

        private void Tick()
        {
            DateTime now = DateTime.Now;

            if (_hourHand != null)
            {
                _hourHand.localRotation = Quaternion.Euler(0f, 0f, -((now.Hour % 12) * 30f + now.Minute * 0.5f));
            }

            if (_minuteHand != null)
            {
                _minuteHand.localRotation = Quaternion.Euler(0f, 0f, -(now.Minute * 6f + now.Second * 0.1f));
            }

            if (_secondHand != null)
            {
                _secondHand.localRotation = Quaternion.Euler(0f, 0f, -now.Second * 6f);
            }

            if (_digitalText != null && now.Second != _lastSecond)
            {
                _lastSecond = now.Second;
                _digitalText.text = now.ToString("HH:mm:ss");
            }
        }
    }
}
