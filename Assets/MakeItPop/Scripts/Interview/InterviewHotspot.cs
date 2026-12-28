using UnityEngine;

namespace MakeItPop
{
    /// <summary>조사할 수 있는 곳 하나. 투명한 Image가 클릭 영역이 된다.</summary>
    public class InterviewHotspot : MonoBehaviour
    {
        [Tooltip("눌렀을 때 시작할 대화의 id")]
        [SerializeField] private string talkId;
        [Tooltip("두 번째부터 시작할 대화의 id. 비워 두면 늘 같은 대화를 한다")]
        [SerializeField] private string repeatTalkId;
        [Tooltip("'조사할 곳 보기'를 켰을 때 보이는 테두리")]
        [SerializeField] private GameObject hint;

        private bool visited;

        public string NextTalkId()
        {
            string id = visited && !string.IsNullOrEmpty(repeatTalkId) ? repeatTalkId : talkId;
            visited = true;
            return id;
        }

        public void ShowHint(bool show) => hint.SetActive(show);
    }
}
