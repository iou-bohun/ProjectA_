using System;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작업 중에만 흐르는 마감 시계. 0이 되면 Expired를 한 번 알린다.</summary>
    public class DeadlineTimer : MonoBehaviour
    {
        [SerializeField] private Text timerText;
        [Tooltip("남은 시간만큼 채워지는 원판")]
        [SerializeField] private Image pie;
        [Tooltip("남은 시간의 끝을 가리키는 바늘")]
        [SerializeField] private RectTransform hand;
        [Tooltip("남은 시간이 이 값(초)보다 적으면 글자색이 바뀐다")]
        [SerializeField] private float warningSeconds = 30f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.4f, 0.3f);

        public event Action Expired;

        public float Remaining { get; private set; }
        private float total;
        private bool running;

        public void Begin(float seconds)
        {
            total = Remaining = seconds;
            running = true;
            Refresh();
        }

        public void Stop() => running = false;

        private void Update()
        {
            if (!running) return;
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            Refresh();
            if (Remaining > 0f) return;
            running = false;
            Expired?.Invoke();
        }

        private void Refresh()
        {
            int seconds = Mathf.CeilToInt(Remaining);
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            timerText.color = Remaining <= warningSeconds ? warningColor : normalColor;

            float rate = Remaining / total;
            pie.fillAmount = rate;
            hand.localRotation = Quaternion.Euler(0f, 0f, -360f * rate);
        }
    }
}
