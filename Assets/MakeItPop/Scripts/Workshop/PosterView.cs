using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// PosterDesign 데이터를 화면에 그린다. 작업대에서는 편집할 수 있고, 결과 화면에서는 보기만 한다.
    /// </summary>
    public class PosterView : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private PosterItemView itemPrefab;
        [Tooltip("벽보 종이. 이 크기를 격자 수로 나누어 한 칸의 크기를 정한다")]
        [SerializeField] private RectTransform paper;
        [SerializeField] private RectTransform gridLayer;
        [SerializeField] private RectTransform itemLayer;
        [SerializeField] private Color gridColor = new Color(0f, 0f, 0f, 0.1f);

        /// <summary>선택한 항목이 바뀌었을 때. 선택을 풀면 null.</summary>
        public event Action<PosterItem> SelectionChanged;
        /// <summary>항목의 위치, 크기, 색 등이 바뀌었을 때.</summary>
        public event Action DesignChanged;

        private readonly List<PosterItemView> views = new List<PosterItemView>();
        private PosterDesign design;
        private GameConfig config;

        public bool Editable { get; private set; }
        public PosterItem Selected { get; private set; }
        public PosterDesign Design => design;
        public int MinItemSize => config.minItemSize;
        public Vector2Int GridSize => new Vector2Int(design.width, design.height);

        private Vector2 CellSize => new Vector2(paper.rect.width / design.width, paper.rect.height / design.height);

        public void Show(PosterDesign newDesign, GameConfig newConfig, bool editable)
        {
            design = newDesign;
            config = newConfig;
            Editable = editable;

            foreach (PosterItemView view in views) Destroy(view.gameObject);
            views.Clear();
            foreach (PosterItem item in design.items) CreateView(item);
            if (editable) DrawGrid();
        }

        // ---------- 편집 ----------

        public void Add(PosterItem item)
        {
            item.rect = design.ClampRect(item.rect, config.minItemSize);
            design.items.Add(item);
            CreateView(item);
            Select(item);
            DesignChanged?.Invoke();
        }

        public void RemoveSelected()
        {
            if (!Editable || Selected == null) return;
            PosterItemView view = views.Find(v => v.Item == Selected);
            views.Remove(view);
            Destroy(view.gameObject);
            design.items.Remove(Selected);
            Select(null);
            DesignChanged?.Invoke();
        }

        public void Select(PosterItem item)
        {
            Selected = item;
            foreach (PosterItemView view in views) view.SetSelected(Editable && view.Item == item);
            SelectionChanged?.Invoke(item);
        }

        /// <summary>항목의 겹치는 순서를 바꾼다. 번호가 클수록 앞에 보인다.</summary>
        public void MoveToOrder(PosterItem item, int order)
        {
            design.items.Remove(item);
            design.items.Insert(Mathf.Clamp(order, 0, design.items.Count), item);
            for (int i = 0; i < design.items.Count; i++)
                views.Find(v => v.Item == design.items[i]).transform.SetSiblingIndex(i);
            DesignChanged?.Invoke();
        }

        /// <summary>항목의 위치와 크기를 바꾼다. 벽보 밖으로는 나가지 않는다.</summary>
        public void SetRect(PosterItem item, RectInt rect)
        {
            rect = design.ClampRect(rect, config.minItemSize);
            if (rect.Equals(item.rect)) return;
            item.rect = rect;
            RefreshItem(item);
        }

        /// <summary>항목 데이터를 바꾼 뒤 부르면 화면을 다시 그린다.</summary>
        public void RefreshItem(PosterItem item)
        {
            views.Find(v => v.Item == item).Refresh(config, CellSize);
            DesignChanged?.Invoke();
        }

        /// <summary>마우스 위치를 격자 칸 번호로 바꾼다. 왼쪽 위가 (0, 0).</summary>
        public Vector2Int ScreenToCell(Vector2 screenPosition, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                paper, screenPosition, eventCamera, out Vector2 local);
            Vector2 cell = CellSize;
            return new Vector2Int(
                Mathf.FloorToInt((local.x - paper.rect.xMin) / cell.x),
                Mathf.FloorToInt((paper.rect.yMax - local.y) / cell.y));
        }

        /// <summary>빈 곳을 누르면 선택을 푼다.</summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (Editable) Select(null);
        }

        // ---------- 그리기 ----------

        private void CreateView(PosterItem item)
        {
            PosterItemView view = Instantiate(itemPrefab, itemLayer);
            view.Bind(item, this);
            view.Refresh(config, CellSize);
            views.Add(view);
        }

        private void DrawGrid()
        {
            if (gridLayer.childCount > 0) return;
            Vector2 cell = CellSize;
            for (int x = 1; x < design.width; x++)
                CreateLine(new Vector2(x * cell.x, 0), new Vector2(LineWidth(x, design.width), paper.rect.height));
            for (int y = 1; y < design.height; y++)
                CreateLine(new Vector2(0, -y * cell.y), new Vector2(paper.rect.width, LineWidth(y, design.height)));
        }

        // 가운데 선은 조금 굵게 그려 좌우와 대칭을 가늠하기 쉽게 한다.
        private static float LineWidth(int index, int total) => index * 2 == total ? 3f : 1f;

        private void CreateLine(Vector2 position, Vector2 size)
        {
            var line = new GameObject("Line", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)line.transform;
            rect.SetParent(gridLayer, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = line.GetComponent<Image>();
            image.color = gridColor;
            image.raycastTarget = false;
        }
    }
}
