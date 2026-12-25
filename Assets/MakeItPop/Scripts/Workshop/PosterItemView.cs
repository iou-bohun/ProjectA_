using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>벽보 위의 그림이나 문구 하나. 끌면 움직이고, 네 모서리의 손잡이를 끌면 크기가 바뀐다.</summary>
    public class PosterItemView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        [Tooltip("색을 넣는 아래 그림(_tint)")]
        [SerializeField] private Image picture;
        [Tooltip("색을 넣지 않고 겹치는 그림(_detail)")]
        [SerializeField] private Image detail;
        [SerializeField] private Text label;
        [Tooltip("문구 둘레의 종이 테두리")]
        [SerializeField] private Outline labelOutline;
        [SerializeField] private GameObject selectionFrame;
        [Tooltip("90도 돌려 쓰는 세로 점선. 항목의 높이에 맞춰 길이를 바꾼다")]
        [SerializeField] private RectTransform[] verticalLines;
        [Tooltip("왼쪽 위, 오른쪽 위, 왼쪽 아래, 오른쪽 아래 순서")]
        [SerializeField] private RectTransform[] resizeHandles;

        private PosterView poster;
        private Vector2Int dragStartCell;
        private RectInt dragStartRect;
        private int draggedHandle;

        public PosterItem Item { get; private set; }

        public void Bind(PosterItem item, PosterView owner)
        {
            Item = item;
            poster = owner;
            SetSelected(false);
        }

        public void SetSelected(bool selected) => selectionFrame.SetActive(selected);

        public void Refresh(GameConfig config, Vector2 cellSize)
        {
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(Item.rect.x * cellSize.x, -Item.rect.y * cellSize.y);
            rect.sizeDelta = new Vector2(Item.rect.width * cellSize.x, Item.rect.height * cellSize.y);
            foreach (RectTransform line in verticalLines)
                line.sizeDelta = new Vector2(rect.sizeDelta.y, line.sizeDelta.y);

            Color color = config.FindColor(Item.colorId).color;
            bool isPicture = Item.kind == ItemKind.Picture;
            label.text = Item.label;
            labelOutline.enabled = !isPicture;
            detail.enabled = isPicture && Item.detailSprite != null;

            if (isPicture)
            {
                picture.sprite = Item.sprite;
                picture.color = color;
                detail.sprite = Item.detailSprite;
                // 실제 그림이 있으면 임시 이름표는 숨긴다.
                label.enabled = Item.sprite == null;
                label.color = color.grayscale > 0.5f ? Color.black : Color.white;
            }
            else
            {
                picture.color = Color.clear; // 문구는 배경 없이 글자만 보인다
                label.color = color;
                FontOption font = config.FindFont(Item.fontId);
                label.font = font.font;
                label.fontStyle = font.style;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (poster.Editable) poster.Select(Item);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!poster.Editable) return;
            // 손잡이에서 끌기 시작했는지에 따라 크기 조절과 이동을 나눈다. 손잡이가 아니면 -1.
            GameObject pressed = eventData.pointerPressRaycast.gameObject;
            draggedHandle = System.Array.FindIndex(resizeHandles, h => h.gameObject == pressed);
            dragStartRect = Item.rect;
            // 끌기로 인식되기 전에 움직인 거리도 포함하도록 처음 누른 위치를 기준으로 삼는다.
            dragStartCell = poster.ScreenToCell(eventData.pressPosition, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!poster.Editable) return;
            Vector2Int delta = poster.ScreenToCell(eventData.position, eventData.pressEventCamera) - dragStartCell;
            RectInt rect = dragStartRect;
            if (draggedHandle < 0) rect.position += delta;
            else rect = Resize(rect, delta, draggedHandle % 2 == 0, draggedHandle < 2);
            poster.SetRect(Item, rect);
        }

        /// <summary>잡은 모서리만 움직이고 반대쪽 모서리는 제자리에 둔다.</summary>
        private RectInt Resize(RectInt rect, Vector2Int delta, bool left, bool top)
        {
            int min = poster.MinItemSize;
            int xMin = rect.xMin, xMax = rect.xMax, yMin = rect.yMin, yMax = rect.yMax;
            if (left) xMin = Mathf.Clamp(xMin + delta.x, 0, xMax - min);
            else xMax = Mathf.Clamp(xMax + delta.x, xMin + min, poster.GridSize.x);
            if (top) yMin = Mathf.Clamp(yMin + delta.y, 0, yMax - min);
            else yMax = Mathf.Clamp(yMax + delta.y, yMin + min, poster.GridSize.y);
            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }
    }
}
