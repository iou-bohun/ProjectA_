using System;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작업 중에만 흐르는 마감 시계. 0이 되면 Expired를 한 번 알린다.</summary>
    public class DeadlineTimer : MonoBehaviour
    {
        [SerializeField] private Text timerText;
        [Tooltip("남은 시간이 이 값(초)보다 적으면 글자색이 바뀐다")]
        [SerializeField] private float warningSeconds = 30f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.4f, 0.3f);

        public event Action Expired;

        public float Remaining { get; private set; }
        private bool running;

        public void Begin(float seconds)
        {
            Remaining = seconds;
            running = true;
            RefreshText();
        }

        public void Stop() => running = false;

        private void Update()
        {
            if (!running) return;
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            RefreshText();
            if (Remaining > 0f) return;
            running = false;
            Expired?.Invoke();
        }

        private void RefreshText()
        {
            int seconds = Mathf.CeilToInt(Remaining);
            timerText.text = $"마감까지 {seconds / 60}:{seconds % 60:00}";
            timerText.color = Remaining <= warningSeconds ? warningColor : normalColor;
        }
    }
}
