using System;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>단서를 찾았을 때 튀어나오는 메달. 아무 곳이나 누르면 닫힌다.</summary>
    public class InterviewCluePopup : MonoBehaviour
    {
        [SerializeField] private Button closeArea;
        [SerializeField] private RectTransform medal;
        [SerializeField] private Text clueText;

        private Vector2? home;
        private Action onClosed;

        public bool IsOpen => gameObject.activeSelf;

        public void Show(string clue, Action closed)
        {
            clueText.text = clue;
            onClosed = closed;
            gameObject.SetActive(true);
            closeArea.onClick.RemoveAllListeners();
            closeArea.onClick.AddListener(Close);
            home ??= medal.anchoredPosition;
            StartCoroutine(Ease.Play(0.7f, Toss));
        }

        public void Close()
        {
            if (!IsOpen) return;
            StopAllCoroutines();
            Toss(1f);
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        /// <summary>아래에서 동전처럼 한 바퀴 돌며 올라와 제자리로 내려앉는다.</summary>
        private void Toss(float t)
        {
            const float top = 0.55f;
            float up = Mathf.Clamp01(t / top), down = Mathf.Clamp01((t - top) / (1f - top));
            float y = t < top ? Mathf.Lerp(-260f, 70f, Ease.OutCubic(up)) : Mathf.Lerp(70f, 0f, down * down);
            float scale = t < top ? Mathf.Lerp(0.2f, 1.15f, Ease.OutCubic(up)) : Mathf.Lerp(1.15f, 1f, down);
            float spin = Mathf.Cos(up * Mathf.PI * 2f);
            medal.anchoredPosition = home.Value + new Vector2(0f, y);
            medal.localScale = new Vector3(scale * spin, scale, 1f);
        }
    }
}
