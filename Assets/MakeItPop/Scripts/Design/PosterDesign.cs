using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    public enum ItemKind { Picture, Phrase }

    /// <summary>벽보에 놓인 그림 또는 문구 하나.</summary>
    public class PosterItem
    {
        public ItemKind kind;
        public string optionId;  // PictureOption 또는 PhraseOption의 id
        public string label;     // 화면에 보이는 글
        public Sprite sprite;    // 그림일 때만 사용. 색을 넣는 아래 그림 (없으면 임시 사각형)
        public Sprite detailSprite; // 그림일 때만 사용. 색을 넣지 않고 위에 겹치는 그림
        public RectInt rect;     // 격자 칸 단위. 왼쪽 위가 (0, 0)
        public string colorId;
        public string fontId;    // 문구일 때만 사용
    }

    /// <summary>
    /// 완성한 벽보의 데이터. 화면(UI)과 분리되어 있어서
    /// 작업대, 채점, 결과 화면이 같은 데이터를 함께 쓴다.
    /// items의 순서가 겹치는 순서이며, 뒤에 있는 항목이 앞에 보인다.
    /// </summary>
    public class PosterDesign
    {
        public readonly int width;
        public readonly int height;
        public readonly List<PosterItem> items = new List<PosterItem>();

        public PosterDesign(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        public int CellCount => width * height;

        /// <summary>그림이나 문구가 벽보 밖으로 나가지 않도록 위치와 크기를 맞춘다.</summary>
        public RectInt ClampRect(RectInt rect, int minSize)
        {
            int w = Mathf.Clamp(rect.width, Mathf.Min(minSize, width), width);
            int h = Mathf.Clamp(rect.height, Mathf.Min(minSize, height), height);
            int x = Mathf.Clamp(rect.x, 0, width - w);
            int y = Mathf.Clamp(rect.y, 0, height - h);
            return new RectInt(x, y, w, h);
        }

        /// <summary>조건에 맞는 항목들이 덮은 칸 수. 겹친 칸은 한 번만 센다.</summary>
        public int CountCoveredCells(System.Predicate<PosterItem> match)
        {
            var covered = new bool[width, height];
            int count = 0;
            foreach (PosterItem item in items)
            {
                if (!match(item)) continue;
                for (int x = item.rect.xMin; x < item.rect.xMax; x++)
                {
                    for (int y = item.rect.yMin; y < item.rect.yMax; y++)
                    {
                        if (covered[x, y]) continue;
                        covered[x, y] = true;
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
