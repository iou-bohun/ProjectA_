using System;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>글자가 있는 공용 버튼. 목록을 채울 때 프리팹으로 복제해서 쓴다.</summary>
    public class TextButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Text label;

        public string Label
        {
            get => label.text;
            set => label.text = value;
        }

        public bool Interactable
        {
            get => button.interactable;
            set => button.interactable = value;
        }

        public void Setup(string text, Action onClick)
        {
            label.text = text;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }

        public void SetColors(Color background, Color textColor)
        {
            button.image.color = background;
            label.color = textColor;
        }

        public void SetFont(Font font, FontStyle style)
        {
            label.font = font;
            label.fontStyle = style;
        }
    }
}
