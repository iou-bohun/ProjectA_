using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 팝업에서 고르는 항목 하나(그림 카드, 문구 줄, 물감통, 글씨체 판).
    /// 종류마다 필요한 칸만 프리팹에 연결한다.
    /// </summary>
    public class ToolOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Text label;
        [SerializeField] private Image background;

        [Header("강조 (필요한 것만 연결)")]
        [SerializeField] private Sprite highlightSprite;
        [SerializeField] private GameObject highlightRing;
        [Tooltip("이미 놓은 항목에 붙는 '사용 중' 표시")]
        [SerializeField] private GameObject usedBadge;

        [Header("견본 (필요한 것만 연결)")]
        [SerializeField] private ItemThumbnail thumbnail;

        private Sprite normalSprite;
        private bool selected;
        private bool hovered;

        public ItemThumbnail Thumbnail => thumbnail;

        public void Setup(string text, Action onClick)
        {
            normalSprite = background.sprite;
            label.text = text;
            button.onClick.AddListener(() => onClick());
            SetUsed(false);
            Refresh();
        }

        /// <summary>물감통처럼 항목마다 바탕 그림이 다를 때 쓴다.</summary>
        public void SetBackground(Sprite sprite)
        {
            normalSprite = sprite;
            Refresh();
        }

        public void SetSelected(bool value) { selected = value; Refresh(); }

        public void SetUsed(bool used)
        {
            if (usedBadge != null) usedBadge.SetActive(used);
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; Refresh(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; Refresh(); }

        private void OnDisable() => hovered = false;
        private void OnEnable() { if (normalSprite != null) Refresh(); }

        private void Refresh()
        {
            background.sprite = highlightSprite != null && (selected || hovered) ? highlightSprite : normalSprite;
            if (highlightRing == null) return;
            highlightRing.SetActive(selected);
            background.transform.localScale = Vector3.one * (selected || hovered ? 1.12f : 1f);
        }
    }
}
