using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>색상표의 색 하나.</summary>
    [Serializable]
    public class ColorOption
    {
        public string id;
        public string label;
        public Color color = Color.white;
        [Tooltip("색 개수를 셀 때 포함할지 여부 (흰색·검은색 기준이 바뀌면 여기서 조정)")]
        public bool countsAsColor = true;
    }

    /// <summary>글씨체 하나. 프로토타입에서는 PC에 설치된 글꼴을 불러와 쓴다.</summary>
    [Serializable]
    public class FontOption
    {
        public string id;
        public string label;
        [Tooltip("앞에서부터 설치된 글꼴을 찾는다")]
        public string[] osFontNames;
        public FontStyle style = FontStyle.Normal;
        [Tooltip("숫자가 클수록 굵다. '가장 굵은 글씨체' 조건에 쓴다")]
        public int weight = 1;

        [NonSerialized] private Font cachedFont;

        public Font GetFont()
        {
            if (cachedFont == null)
                cachedFont = Font.CreateDynamicFontFromOSFont(osFontNames, 32);
            return cachedFont;
        }
    }

    /// <summary>게임 전체의 밸런스와 공용 설정. GameConfig 에셋을 선택해 Inspector에서 수정한다.</summary>
    [CreateAssetMenu(menuName = "Make It Pop/게임 설정", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("작업대 격자")]
        public int gridWidth = 20;
        public int gridHeight = 28;
        [Tooltip("그림과 문구를 줄일 수 있는 최소 크기(칸)")]
        public int minItemSize = 2;

        [Header("중간 채점")]
        public int freeCheckCount = 1;
        [Tooltip("유료 중간 채점 1회마다 줄어드는 보수 비율 (0.1 = 10%)")]
        [Range(0f, 1f)] public float checkPenalty = 0.1f;

        [Header("클라이언트 반응")]
        [Tooltip("마지막 편집 후 이 시간(초)이 지나면 반응한다")]
        public float reactionDelay = 1.2f;

        [Header("시작 자원")]
        public int startMoney = 0;
        public int startReputation = 0;

        [Header("편집 도구")]
        public List<ColorOption> colors = new List<ColorOption>();
        public List<FontOption> fonts = new List<FontOption>();

        [Header("콘텐츠 (의뢰는 진행 순서대로)")]
        public List<CommissionData> commissions = new List<CommissionData>();
        public List<UpgradeData> upgrades = new List<UpgradeData>();

        public ColorOption FindColor(string id) => colors.Find(c => c.id == id);
        public FontOption FindFont(string id) => fonts.Find(f => f.id == id);

        /// <summary>글씨체 중 가장 큰 굵기.</summary>
        public int HeaviestWeight
        {
            get
            {
                int max = int.MinValue;
                foreach (FontOption font in fonts) max = Mathf.Max(max, font.weight);
                return max;
            }
        }
    }
}
