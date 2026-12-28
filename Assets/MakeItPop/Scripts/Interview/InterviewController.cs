using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 인터뷰. 네 곳(배경, 클라이언트, 전령, 소문)을 조사해 단서를 모은다. 마감 시계는 흐르지 않는다.
    /// 의뢰에 그림 화면이 있으면 그쪽에 맡기고, 없으면 여기의 버튼 화면으로 진행한다.
    /// </summary>
    public class InterviewController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private TextButton buttonPrefab;

        [Header("화면 고르기")]
        [Tooltip("그림이 없는 의뢰에 쓰는 버튼 화면")]
        [SerializeField] private GameObject buttonView;
        [Tooltip("그림이 있는 의뢰에 쓰는 화면")]
        [SerializeField] private IllustratedInterview illustratedView;

        [Header("클라이언트")]
        [SerializeField] private Text clientText;
        [SerializeField] private Image clientPortrait;

        [Header("조사할 곳 (ClueSource 순서: 배경, 클라이언트, 전령, 소문)")]
        [SerializeField] private Transform[] sourceLists;

        [Header("대화창")]
        [SerializeField] private Text dialogueText;
        [SerializeField] private TextButton pressButton;

        [Header("단서 수첩")]
        [SerializeField] private Text clueCountText;
        [SerializeField] private Text notebookText;
        [SerializeField] private TextButton startWorkButton;

        private GameSession session;

        private void Start()
        {
            session = GameSession.Get(config);
            CommissionData commission = session.CurrentCommission;

            bool illustrated = commission.interviewScreen != null;
            buttonView.SetActive(!illustrated);
            illustratedView.gameObject.SetActive(illustrated);
            if (illustrated) illustratedView.Begin(session);
            else ShowButtonView(commission);
        }

        private void ShowButtonView(CommissionData commission)
        {
            clientText.text = $"{commission.clientJob} {config.GetText(commission.clientNameKey)}\n“{config.GetText(commission.requestKey)}”";
            clientPortrait.color = commission.clientColor;
            dialogueText.text = "궁금한 것을 눌러 조사해 보세요.";

            for (int i = 0; i < commission.interviewEntries.Count; i++)
            {
                int index = i; // 버튼마다 자기 번호를 기억하게 한다
                InterviewEntry entry = commission.interviewEntries[i];
                TextButton button = Instantiate(buttonPrefab, sourceLists[(int)entry.source]);
                button.Setup(entry.label, () => Investigate(index));
            }

            pressButton.gameObject.SetActive(false);
            startWorkButton.Setup("작업 시작", SceneFlow.GoToWorkshop);
            RefreshNotebook();
        }

        private void Investigate(int index)
        {
            InterviewEntry entry = session.CurrentCommission.interviewEntries[index];
            dialogueText.text = entry.text;
            pressButton.gameObject.SetActive(entry.NeedsPress);

            if (entry.NeedsPress) pressButton.Setup("더 캐묻기", () => Press(index));
            else RecordClue(index);
        }

        private void Press(int index)
        {
            dialogueText.text = session.CurrentCommission.interviewEntries[index].pressText;
            pressButton.gameObject.SetActive(false);
            RecordClue(index);
        }

        private void RecordClue(int index)
        {
            if (!session.FindClue(index)) return;
            dialogueText.text += "\n\n[수첩에 단서를 적었다]";
            RefreshNotebook();
        }

        private void RefreshNotebook()
        {
            clueCountText.text = $"단서 {session.FoundClueCount}/{session.CurrentCommission.TotalClueCount}";
            notebookText.text = session.BuildNotebookText();
        }
    }
}
