using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>강화로 넓어진 채점 오차. 강화가 없으면 모두 0이다.</summary>
    public struct ScoringTolerance
    {
        public int colorCount; // 색 개수
        public float ratio;    // 비율 (0.05 = 5%)
        public int position;   // 칸
    }

    /// <summary>조건 하나의 채점 결과.</summary>
    public class ConditionResult
    {
        public DesignCondition condition;
        public bool satisfied;
        public string measured; // 예: "색 3개", "28%"
    }

    /// <summary>벽보가 숨은 조건을 만족하는지 판정한다. 화면과 무관한 순수 계산이다.</summary>
    public static class DesignEvaluator
    {
        // 0.3 같은 소수를 비교할 때 생기는 계산 오차를 무시하기 위한 값
        private const float Epsilon = 0.0001f;

        public static List<ConditionResult> Evaluate(
            PosterDesign design, CommissionData commission, GameConfig config, ScoringTolerance tolerance)
        {
            var results = new List<ConditionResult>();
            foreach (DesignCondition condition in commission.conditions)
            {
                var result = new ConditionResult { condition = condition };
                // 빈 벽보는 "파란색 금지" 같은 조건도 만족한 것으로 보지 않는다.
                if (design.items.Count == 0)
                    result.measured = "빈 벽보";
                else
                    Judge(result, design, config, tolerance);
                results.Add(result);
            }
            return results;
        }

        public static int CountSatisfied(List<ConditionResult> results)
        {
            int count = 0;
            foreach (ConditionResult result in results)
                if (result.satisfied) count++;
            return count;
        }

        private static void Judge(ConditionResult result, PosterDesign design, GameConfig config, ScoringTolerance tolerance)
        {
            DesignCondition c = result.condition;
            List<PosterItem> items = design.items;
            List<PosterItem> phrases = items.FindAll(i => i.kind == ItemKind.Phrase);

            switch (c.type)
            {
                case ConditionType.MinColorCount:
                {
                    int colors = CountColors(items, config);
                    result.satisfied = colors >= c.count - tolerance.colorCount;
                    result.measured = $"색 {colors}개";
                    break;
                }
                case ConditionType.MaxColorCount:
                {
                    // 임시 결정: 상한 조건은 강화로 완화하지 않는다.
                    int colors = CountColors(items, config);
                    result.satisfied = colors <= c.count;
                    result.measured = $"색 {colors}개";
                    break;
                }
                case ConditionType.MinPictureRatio:
                {
                    int cells = design.CountCoveredCells(i => IsPicture(i, c.targetId));
                    JudgeRatio(result, cells, design.CellCount, c.ratio - tolerance.ratio);
                    break;
                }
                case ConditionType.MinEmptyRatio:
                {
                    int empty = design.CellCount - design.CountCoveredCells(i => true);
                    JudgeRatio(result, empty, design.CellCount, c.ratio - tolerance.ratio);
                    break;
                }
                case ConditionType.ForbidColor:
                {
                    bool used = items.Exists(i => i.colorId == c.targetId);
                    result.satisfied = !used;
                    result.measured = used ? "사용함" : "사용 안 함";
                    break;
                }
                case ConditionType.HeaviestFont:
                {
                    int heaviest = config.HeaviestWeight;
                    int heavy = phrases.FindAll(p => WeightOf(p, config) == heaviest).Count;
                    result.satisfied = phrases.Count > 0 && heavy == phrases.Count;
                    result.measured = $"문구 {phrases.Count}개 중 {heavy}개";
                    break;
                }
                case ConditionType.RequirePhrase:
                {
                    result.satisfied = phrases.Exists(p => p.optionId == c.targetId);
                    result.measured = result.satisfied ? "있음" : "없음";
                    break;
                }
                case ConditionType.ForbidPhrase:
                {
                    bool used = phrases.Exists(p => p.optionId == c.targetId);
                    result.satisfied = !used;
                    result.measured = used ? "사용함" : "사용 안 함";
                    break;
                }
                case ConditionType.PictureOnRight:
                {
                    List<PosterItem> targets = items.FindAll(i => IsPicture(i, c.targetId));
                    int limit = design.width / 2 - tolerance.position;
                    result.satisfied = targets.Count > 0 && targets.TrueForAll(i => i.rect.xMin >= limit);
                    result.measured = targets.Count == 0 ? "그림 없음" : result.satisfied ? "오른쪽" : "오른쪽을 벗어남";
                    break;
                }
                case ConditionType.Symmetry:
                {
                    result.satisfied = items.TrueForAll(i => HasMirror(i, design, tolerance.position));
                    result.measured = result.satisfied ? "대칭" : "짝이 안 맞음";
                    break;
                }
                case ConditionType.SmallestPhrase:
                    JudgeSmallestPhrase(result, phrases, c.targetId);
                    break;
                default:
                    Debug.LogError($"판정 코드가 없는 조건입니다: {c.type}");
                    break;
            }
        }

        private static void JudgeRatio(ConditionResult result, int cells, int total, float required)
        {
            float ratio = (float)cells / total;
            result.satisfied = ratio + Epsilon >= required;
            result.measured = $"{ratio * 100f:0.#}%";
        }

        private static void JudgeSmallestPhrase(ConditionResult result, List<PosterItem> phrases, string targetId)
        {
            List<PosterItem> targets = phrases.FindAll(p => p.optionId == targetId);
            List<PosterItem> others = phrases.FindAll(p => p.optionId != targetId);
            if (targets.Count == 0) { result.measured = "문구 없음"; return; }
            if (others.Count == 0) { result.measured = "비교할 문구 없음"; return; }

            int largestTarget = 0;
            foreach (PosterItem t in targets) largestTarget = Mathf.Max(largestTarget, Area(t));
            result.satisfied = others.TrueForAll(o => Area(o) > largestTarget);
            result.measured = result.satisfied ? "가장 작음" : "더 작거나 같은 문구가 있음";
        }

        /// <summary>좌우로 뒤집은 자리에 같은 종류, 같은 크기의 항목이 있는지 본다. 가운데에 있으면 자기 자신이 짝이다.</summary>
        private static bool HasMirror(PosterItem item, PosterDesign design, int tolerance)
        {
            int mirroredX = design.width - item.rect.xMax;
            return design.items.Exists(other =>
                other.kind == item.kind &&
                Mathf.Abs(other.rect.x - mirroredX) <= tolerance &&
                Mathf.Abs(other.rect.y - item.rect.y) <= tolerance &&
                Mathf.Abs(other.rect.width - item.rect.width) <= tolerance &&
                Mathf.Abs(other.rect.height - item.rect.height) <= tolerance);
        }

        private static int CountColors(List<PosterItem> items, GameConfig config)
        {
            var used = new HashSet<string>();
            foreach (PosterItem item in items)
            {
                ColorOption color = config.FindColor(item.colorId);
                if (color != null && color.countsAsColor) used.Add(color.id);
            }
            return used.Count;
        }

        private static bool IsPicture(PosterItem item, string id) =>
            item.kind == ItemKind.Picture && item.optionId == id;

        private static int WeightOf(PosterItem item, GameConfig config)
        {
            FontOption font = config.FindFont(item.fontId);
            return font != null ? font.weight : int.MinValue;
        }

        private static int Area(PosterItem item) => item.rect.width * item.rect.height;
    }
}
