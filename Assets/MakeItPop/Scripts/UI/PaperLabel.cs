using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>글 길이에 맞춰 폭이 늘어나는 종이 이름표. 최대 너비를 넘으면 글자를 줄인다.</summary>
    public class PaperLabel : MonoBehaviour
    {
        [SerializeField] private Text label;
        [Tooltip("글자가 차지할 수 있는 최대 너비")]
        [SerializeField] private float maxTextWidth = 190f;
        [Tooltip("글자 양옆 여백의 합")]
        [SerializeField] private float padding = 40f;

        public string Text => label.text;

        public void SetText(string text)
        {
            label.text = text;
            label.resizeTextForBestFit = false;
            float width = label.preferredWidth;
            bool tooLong = width > maxTextWidth;

            // 다 들어가면 줄을 바꾸지 않고, 넘치면 종이 안에 들어갈 때까지 글자를 줄인다.
            label.resizeTextForBestFit = tooLong;
            label.horizontalOverflow = tooLong ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.verticalOverflow = tooLong ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;

            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Mathf.Min(width, maxTextWidth) + padding, rect.sizeDelta.y);
        }
    }
}
