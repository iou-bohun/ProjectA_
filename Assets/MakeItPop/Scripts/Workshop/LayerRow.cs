using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>레이어 팝업의 한 줄. 누르면 항목을 선택하고, 끌면 순서를 바꾼다.</summary>
    public class LayerRow : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Text label;
        [SerializeField] private ItemThumbnail thumbnail;

        private LayerPanel panel;
        private Sprite normalSprite;

        public PosterItem Item { get; private set; }

        public void Show(PosterItem item, LayerPanel owner, GameConfig config, bool selected)
        {
            if (normalSprite == null) normalSprite = background.sprite;
            Item = item;
            panel = owner;
            label.text = item.label;
            background.sprite = selected ? selectedSprite : normalSprite;

            Color color = config.FindColor(item.colorId).color;
            if (item.kind == ItemKind.Picture) thumbnail.ShowPicture(item.sprite, item.detailSprite, color);
            else thumbnail.ShowGlyph(config.GetText("ui.sample_glyph"), config.FindFont(item.fontId), color);
        }

        public void OnPointerDown(PointerEventData eventData) => panel.Select(Item);
        public void OnBeginDrag(PointerEventData eventData) => panel.BeginDrag(this);
        public void OnDrag(PointerEventData eventData) => panel.Drag(eventData);
        public void OnEndDrag(PointerEventData eventData) => panel.EndDrag();
    }
}
