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
        [Tooltip("이름의 문구 key")]
        public string labelKey;
        public Color color = Color.white;
        [Tooltip("색 고르기 팝업의 물감통 그림")]
        public Sprite potSprite;
        [Tooltip("색 개수를 셀 때 포함할지 여부 (흰색·검은색 기준이 바뀌면 여기서 조정)")]
        public bool countsAsColor = true;
    }

    /// <summary>벽보 문구에 쓰는 글씨체 하나.</summary>
    [Serializable]
    public class FontOption
    {
        public string id;
        [Tooltip("이름의 문구 key")]
        public string labelKey;
        public Font font;
        public FontStyle style = FontStyle.Normal;
        [Tooltip("숫자가 클수록 굵다. '가장 굵은 글씨체' 조건에 쓴다")]
        public int weight = 1;
    }

    /// <summary>게임 전체의 밸런스와 공용 설정. GameConfig 에셋을 선택해 Inspector에서 수정한다.</summary>
    [CreateAssetMenu(menuName = "Make It Pop/게임 설정", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("글자")]
        [Tooltip("다국어 문구 표")]
        public TextAsset stringTable;
        [Tooltip("보여 줄 언어. 표의 첫 줄에서 이 이름으로 시작하는 열을 쓴다 (ko, en)")]
        public string language = "ko";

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

        [NonSerialized] private StringTable strings;

        /// <summary>문구 표에서 key에 해당하는 글을 지금 언어로 가져온다.</summary>
        public string GetText(string key)
        {
            if (strings == null || strings.Language != language) strings = new StringTable(stringTable.text, language);
            return strings.Get(key);
        }

        /// <summary>글 속의 {이름}을 값으로 바꾼다. 언어마다 어순이 달라도 되도록 이어 붙이지 않는다.</summary>
        public string GetText(string key, params (string name, object value)[] values)
        {
            string text = GetText(key);
            foreach ((string name, object value) in values) text = text.Replace("{" + name + "}", value.ToString());
            return text;
        }

        /// <summary>문구 표나 언어를 바꾼 뒤 부르면 다시 읽는다.</summary>
        public void ReloadStrings() => strings = null;

        private void OnValidate() => ReloadStrings();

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
