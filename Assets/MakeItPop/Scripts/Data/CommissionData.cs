using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>단서를 찾을 수 있는 곳. 기획서에서 확정된 네 가지.</summary>
    public enum ClueSource
    {
        Background, // 배경(장소의 물건)
        ClientTalk, // 클라이언트의 요구(대화)
        News,       // 광장 전령의 소식
        Rumor       // 소문
    }

    /// <summary>인터뷰에서 누를 수 있는 항목 하나.</summary>
    [Serializable]
    public class InterviewEntry
    {
        public ClueSource source;
        [Tooltip("버튼에 보이는 이름")]
        public string label;
        [Tooltip("눌렀을 때 나오는 글")]
        [TextArea] public string text;
        [Tooltip("비워 두지 않으면 '더 캐묻기' 버튼이 나오고, 캐물어야 단서를 얻는다")]
        [TextArea] public string pressText;
        [Tooltip("수첩에 적히는 사실의 문구 key. 비워 두면 단서가 아닌 항목이 된다")]
        public string clueKey;

        public bool HasClue => !string.IsNullOrEmpty(clueKey);
        public bool NeedsPress => !string.IsNullOrEmpty(pressText);
    }

    /// <summary>벽보에 놓을 수 있는 그림.</summary>
    [Serializable]
    public class PictureOption
    {
        public string id;
        [Tooltip("이름의 문구 key (Data/strings.csv)")]
        public string labelKey;
        [Tooltip("색을 넣을 아래 그림(_tint). 비워 두면 임시 사각형으로 보인다")]
        public Sprite sprite;
        [Tooltip("색을 넣지 않고 위에 겹치는 그림(_detail)")]
        public Sprite detailSprite;
        [Tooltip("그림 고르기 팝업의 견본에 칠할 색의 id")]
        public string sampleColorId;
        [Tooltip("처음 놓일 때의 크기(칸)")]
        public Vector2Int defaultSize = new Vector2Int(6, 6);
    }

    /// <summary>벽보에 놓을 수 있는 준비된 문구.</summary>
    [Serializable]
    public class PhraseOption
    {
        public string id;
        [Tooltip("문구 key (Data/strings.csv)")]
        public string textKey;
        [Tooltip("처음 놓일 때의 크기(칸)")]
        public Vector2Int defaultSize = new Vector2Int(10, 2);
    }

    /// <summary>숨은 조건의 종류. 새 종류를 추가하면 DesignEvaluator에도 판정 코드를 추가한다.</summary>
    public enum ConditionType
    {
        MinColorCount,   // 색 count개 이상
        MaxColorCount,   // 색 count개 이하
        MinPictureRatio, // targetId 그림이 전체의 ratio 이상
        ForbidColor,     // targetId 색 금지
        HeaviestFont,    // 모든 문구에 가장 굵은 글씨체
        RequirePhrase,   // targetId 문구 필수
        PictureOnRight,  // targetId 그림은 오른쪽 절반에
        MinEmptyRatio,   // 빈칸이 전체의 ratio 이상
        Symmetry,        // 좌우 대칭
        ForbidPhrase,    // targetId 문구 금지
        SmallestPhrase   // targetId 문구가 가장 작아야 함
    }

    /// <summary>의뢰의 숨은 조건 하나.</summary>
    [Serializable]
    public class DesignCondition
    {
        public ConditionType type;
        [Tooltip("색, 그림, 문구의 id. 필요 없는 조건이면 비워 둔다")]
        public string targetId;
        [Tooltip("색 개수 조건에서 쓰는 기준 수")]
        public int count;
        [Tooltip("비율 조건에서 쓰는 기준값 (0.3 = 30%)")]
        [Range(0f, 1f)] public float ratio;
        [Tooltip("결과 화면의 상세 채점에 보이는 설명")]
        public string description;
        [Tooltip("작업 중 이 조건을 새로 만족했을 때의 반응의 문구 key")]
        public string goodReactionKey;
        [Tooltip("작업 중 이 조건이 깨졌을 때의 반응의 문구 key")]
        public string badReactionKey;
    }

    /// <summary>작업 중 클라이언트의 기분.</summary>
    public enum ClientMood { Neutral, Worried, Happy, Delighted, Upset }

    /// <summary>기분 하나의 표정 그림. 표정마다 크기가 달라 위치도 따로 적는다.</summary>
    [Serializable]
    public class ClientFace
    {
        public ClientMood mood;
        public Sprite sprite;
        [Tooltip("화면 가운데 기준 위치 (layout.json의 anchored_from_center)")]
        public Vector2 position;
    }

    /// <summary>의뢰 하나에 필요한 모든 내용. 프로젝트 창에서 선택하면 Inspector로 수정할 수 있다.</summary>
    [CreateAssetMenu(menuName = "Make It Pop/의뢰", fileName = "Commission")]
    public class CommissionData : ScriptableObject
    {
        [Header("클라이언트")]
        public string id;
        [Tooltip("이름의 문구 key")]
        public string clientNameKey;
        public string clientJob;
        [Tooltip("의뢰의 말의 문구 key")]
        public string requestKey;
        [Tooltip("편집했지만 달라진 조건이 없을 때 하는 말의 문구 key")]
        public string idleReactionKey = "ui.react_idle";
        public Color clientColor = Color.gray;
        [Tooltip("비워 두면 작업대에서 임시 사각형과 기호 표정으로 보인다")]
        public Sprite bodySprite;
        public List<ClientFace> faces = new List<ClientFace>();

        [Header("해금과 보상")]
        [Tooltip("이 평판 이상이면 의뢰가 열린다")]
        public int requiredReputation;
        [Tooltip("모든 조건을 만족했을 때의 보수")]
        public int fullMoney = 100;
        [Tooltip("조건을 하나라도 맞히면 보장되는 평판. 다음 의뢰를 열 수 있는 양이어야 한다")]
        public int guaranteedReputation = 10;
        [Tooltip("모든 조건을 만족했을 때의 평판")]
        public int fullReputation = 15;

        [Header("작업")]
        [Tooltip("마감까지의 시간(초). 작업 중에만 흐른다")]
        public float deadlineSeconds = 300f;
        public List<PictureOption> pictures = new List<PictureOption>();
        public List<PhraseOption> phrases = new List<PhraseOption>();

        [Header("인터뷰와 숨은 조건")]
        [Tooltip("그림으로 된 인터뷰 화면. 비워 두면 버튼으로 된 기본 화면으로 진행된다")]
        public InterviewScreenData interviewScreen;
        public List<InterviewEntry> interviewEntries = new List<InterviewEntry>();
        public List<DesignCondition> conditions = new List<DesignCondition>();

        /// <summary>이 의뢰에 들어 있는 단서의 총 개수.</summary>
        public int TotalClueCount
        {
            get
            {
                int total = 0;
                foreach (InterviewEntry entry in interviewEntries)
                    if (entry.HasClue) total++;
                return total;
            }
        }
    }
}
