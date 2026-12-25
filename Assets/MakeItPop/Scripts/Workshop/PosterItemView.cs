using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>벽보 위의 그림이나 문구 하나. 끌면 움직이고, 오른쪽 아래 손잡이를 끌면 크기가 바뀐다.</summary>
    public class PosterItemView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
    {
        [SerializeField] private Image picture;
        [SerializeField] private Text label;
        [SerializeField] private GameObject selectionFrame;
        [SerializeField] private RectTransform resizeHandle;

        private PosterView poster;
        private Vector2Int dragStartCell;
        private RectInt dragStartRect;
        private bool resizing;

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

            Color color = config.FindColor(Item.colorId).color;
            label.text = Item.label;

            if (Item.kind == ItemKind.Picture)
            {
                picture.sprite = Item.sprite;
                picture.color = color;
                // 실제 그림이 들어오면 임시 이름표는 숨긴다.
                label.enabled = Item.sprite == null;
                label.color = color.grayscale > 0.5f ? Color.black : Color.white;
            }
            else
            {
                picture.color = Color.clear; // 문구는 배경 없이 글자만 보인다
                label.color = color;
                FontOption font = config.FindFont(Item.fontId);
                label.font = font.GetFont();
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
            // 손잡이에서 끌기 시작했는지에 따라 크기 조절과 이동을 나눈다.
            resizing = eventData.pointerPressRaycast.gameObject == resizeHandle.gameObject;
            dragStartRect = Item.rect;
            // 끌기로 인식되기 전에 움직인 거리도 포함하도록 처음 누른 위치를 기준으로 삼는다.
            dragStartCell = poster.ScreenToCell(eventData.pressPosition, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!poster.Editable) return;
            Vector2Int delta = poster.ScreenToCell(eventData.position, eventData.pressEventCamera) - dragStartCell;
            RectInt rect = dragStartRect;
            if (resizing)
            {
                // 크기를 늘리다가 벽보 끝에 닿으면 위치가 밀리지 않고 멈추게 한다.
                rect.width = Mathf.Min(rect.width + delta.x, poster.GridSize.x - rect.x);
                rect.height = Mathf.Min(rect.height + delta.y, poster.GridSize.y - rect.y);
            }
            else
            {
                rect.position += delta;
            }
            poster.SetRect(Item, rect);
        }
    }
}
