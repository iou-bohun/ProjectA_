using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MakeItPop
{
    /// <summary>
    /// 겹치는 순서를 바꾸는 팝업. 맨 윗줄이 벽보에서 가장 앞에 보인다.
    /// 순서는 PosterDesign.items의 순서와 같다(뒤에 있는 항목이 앞에 보임).
    /// </summary>
    public class LayerPanel : MonoBehaviour
    {
        [SerializeField] private HoverPopup popup;
        [SerializeField] private ToolCursor cursor;
        [SerializeField] private LayerRow rowPrefab;
        [Tooltip("줄이 들어가는 곳. 줄이 많으면 휠로 넘긴다")]
        [SerializeField] private RectTransform content;
        [Tooltip("끌고 있는 줄이 들어갈 자리를 보여 주는 선")]
        [SerializeField] private RectTransform insertLine;
        [SerializeField] private float rowPitch = 67f;

        private readonly List<LayerRow> rows = new List<LayerRow>();
        private PosterView poster;
        private GameConfig config;
        private LayerRow dragged;
        private int insertGap;

        public void Begin(PosterView newPoster, GameConfig newConfig)
        {
            poster = newPoster;
            config = newConfig;
            insertLine.gameObject.SetActive(false);
            poster.DesignChanged += Refresh;
            poster.SelectionChanged += _ => Refresh();
            Refresh();
        }

        public void Select(PosterItem item) => poster.Select(item);

        private void Refresh()
        {
            if (dragged != null) return; // 끄는 동안 줄이 바뀌면 마우스와 어긋난다
            List<PosterItem> items = poster.Design.items;

            while (rows.Count < items.Count) rows.Add(Instantiate(rowPrefab, content));
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                PosterItem item = items[items.Count - 1 - i];
                rows[i].Show(item, this, config, item == poster.Selected);
                ((RectTransform)rows[i].transform).anchoredPosition = new Vector2(0f, -i * rowPitch);
            }
            content.sizeDelta = new Vector2(content.sizeDelta.x, items.Count * rowPitch);
            insertLine.SetAsLastSibling();
        }

        // ---------- 끌어서 순서 바꾸기 ----------

        public void BeginDrag(LayerRow row)
        {
            dragged = row;
            popup.KeepOpen = true;
            cursor.DraggingLayer = true;
            row.transform.SetAsLastSibling();
            insertLine.gameObject.SetActive(true);
        }

        public void Drag(PointerEventData eventData)
        {
            if (dragged == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                content, eventData.position, eventData.pressEventCamera, out Vector2 local);

            int count = poster.Design.items.Count;
            float y = Mathf.Clamp(-local.y, 0f, count * rowPitch);
            insertGap = Mathf.Clamp(Mathf.RoundToInt(y / rowPitch), 0, count);

            ((RectTransform)dragged.transform).anchoredPosition = new Vector2(6f, rowPitch / 2f - y);
            insertLine.anchoredPosition = new Vector2(0f, -insertGap * rowPitch);
        }

        public void EndDrag()
        {
            if (dragged == null) return;
            PosterItem item = dragged.Item;
            dragged = null;
            popup.KeepOpen = false;
            cursor.DraggingLayer = false;
            insertLine.gameObject.SetActive(false);

            int count = poster.Design.items.Count;
            int from = count - 1 - poster.Design.items.IndexOf(item);
            // 자기 자리보다 아래로 옮기면 자신이 빠진 만큼 한 줄 당겨진다.
            int to = insertGap > from ? insertGap - 1 : insertGap;
            if (to == from) Refresh();
            else poster.MoveToOrder(item, count - 1 - to);
        }

        // 끄는 도중 팝업이 닫히면 끌기를 취소한다.
        private void OnDisable()
        {
            if (dragged == null) return;
            dragged = null;
            popup.KeepOpen = false;
            cursor.DraggingLayer = false;
            insertLine.gameObject.SetActive(false);
            Refresh();
        }
    }
}
