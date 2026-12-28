using System;
using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>인터뷰에 나오는 인물의 표정. 작업대의 기분(ClientMood)과는 따로 쓴다.</summary>
    public enum InterviewFace { Neutral, Worried, Happy, Delighted, Upset, Think }

    /// <summary>대화창 옆에 나오는 인물 하나.</summary>
    [Serializable]
    public class InterviewPerson
    {
        public string id;
        [Tooltip("이름표의 문구 key")]
        public string nameKey;
        [Tooltip("몸과 표정이 들어 있는 프리팹")]
        public InterviewPersonView prefab;
    }

    /// <summary>대사 한 줄.</summary>
    [Serializable]
    public class InterviewLine
    {
        [Tooltip("켜면 주인공(왼쪽), 끄면 상대(오른쪽)가 말한다")]
        public bool byMe;
        public InterviewFace face;
        [Tooltip("대사의 문구 key. 아래 항목 번호가 0 이상이면 쓰지 않는다")]
        public string textKey;
        [Tooltip("의뢰 데이터 Interview Entries의 글을 그대로 쓸 때의 번호. 쓰지 않으면 -1")]
        public int entry = -1;
        [Tooltip("위 항목의 글 대신 '더 캐묻기' 글(Press Text)을 쓴다")]
        public bool usePressText;
        [Tooltip("이 줄을 다 읽으면 얻는 단서의 항목 번호. 없으면 -1")]
        public int clueEntry = -1;
    }

    /// <summary>대사가 끝난 뒤에 고르는 선택지.</summary>
    [Serializable]
    public class InterviewChoice
    {
        [Tooltip("선택지의 문구 key. 아래 항목 번호가 0 이상이면 쓰지 않는다")]
        public string labelKey;
        [Tooltip("의뢰 데이터 Interview Entries의 이름(Label)을 쓸 때의 번호. 쓰지 않으면 -1")]
        public int entry = -1;
        [Tooltip("이어질 대화의 id. 비워 두면 대화를 마친다")]
        public string nextTalkId;
    }

    /// <summary>한 번에 이어지는 대화.</summary>
    [Serializable]
    public class InterviewTalk
    {
        public string id;
        [Tooltip("오른쪽에 나오는 인물의 id. 비워 두면 주인공만 나온다")]
        public string personId;
        [Tooltip("가운데에 크게 보여 줄 물건. 비워 둘 수 있다")]
        public Sprite item;
        [Tooltip("물건 뒤에 카드를 깐다")]
        public bool itemOnCard = true;
        public List<InterviewLine> lines = new List<InterviewLine>();
        public List<InterviewChoice> choices = new List<InterviewChoice>();
        [Tooltip("선택지가 없을 때 바로 이어질 대화의 id. 비워 두면 대화를 마친다")]
        public string nextTalkId;
    }

    /// <summary>
    /// 그림으로 된 인터뷰 화면 하나에 필요한 모든 내용. 의뢰 데이터의 Interview Screen 칸에 넣는다.
    /// 이 칸이 비어 있는 의뢰는 버튼으로 된 기본 인터뷰 화면으로 진행된다.
    /// </summary>
    [CreateAssetMenu(menuName = "Make It Pop/인터뷰 화면", fileName = "Interview")]
    public class InterviewScreenData : ScriptableObject
    {
        [Tooltip("화면 왼쪽 위 이름표의 문구 key")]
        public string titleKey;
        [Tooltip("장소 그림과 조사할 곳이 들어 있는 프리팹")]
        public InterviewShop shopPrefab;
        [Tooltip("배경 그림보다 넓은 화면의 여백 색")]
        public Color marginColor = Color.black;

        [Header("인물")]
        public InterviewPerson me;
        public List<InterviewPerson> people = new List<InterviewPerson>();

        [Header("대화")]
        public List<InterviewTalk> talks = new List<InterviewTalk>();

        public InterviewPerson FindPerson(string id) => people.Find(p => p.id == id);
        public InterviewTalk FindTalk(string id) => talks.Find(t => t.id == id);
    }
}
