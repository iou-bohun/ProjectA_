using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>인터뷰 중에 옆에서 펼치는 단서 수첩. 여기서 작업을 시작한다.</summary>
    public class InterviewNotebook : MonoBehaviour
    {
        [SerializeField] private RectTransform page;
        [SerializeField] private Text countText;
        [SerializeField] private Transform list;
        [Tooltip("찾은 단서 한 줄의 견본(꺼 둔 상태로 복제해서 쓴다)")]
        [SerializeField] private GameObject foundTemplate;
        [Tooltip("모르는 단서 한 줄의 견본")]
        [SerializeField] private GameObject unknownTemplate;
        [Tooltip("위에서부터 차례로 쓰는 쪽지 그림")]
        [SerializeField] private Sprite[] slipSprites;
        [SerializeField] private Button startButton;
        [SerializeField] private Button closeButton;
        [Tooltip("수첩 바깥을 눌러도 닫히게 하는 어두운 막")]
        [SerializeField] private Button closeArea;

        private readonly List<GameObject> rows = new List<GameObject>();
        private Vector2 home;

        public bool IsOpen => gameObject.activeSelf;

        public void Setup()
        {
            home = page.anchoredPosition;
            startButton.onClick.AddListener(SceneFlow.GoToWorkshop);
            closeButton.onClick.AddListener(Hide);
            closeArea.onClick.AddListener(Hide);
            gameObject.SetActive(false);
        }

        public void Show(GameSession session)
        {
            Refresh(session);
            gameObject.SetActive(true);
            StartCoroutine(Ease.Play(0.3f, t =>
            {
                float rest = 1f - Ease.OutCubic(t);
                page.anchoredPosition = home + new Vector2(680f * rest, 0f);
                page.localRotation = Quaternion.Euler(0, 0, -4f * rest);
            }));
        }

        public void Hide() => gameObject.SetActive(false);

        private void Refresh(GameSession session)
        {
            foreach (GameObject row in rows) Destroy(row);
            rows.Clear();

            int found = session.FoundClueCount, total = session.CurrentCommission.TotalClueCount;
            countText.text = $"{found}/{total}";
            List<InterviewEntry> entries = session.CurrentCommission.interviewEntries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!session.IsClueFound(i)) continue;
                GameObject row = AddRow(foundTemplate);
                row.GetComponentInChildren<Text>(true).text = session.Config.GetText(entries[i].clueKey);
                row.GetComponentInChildren<Image>(true).sprite = slipSprites[(rows.Count - 1) % slipSprites.Length];
            }
            for (int i = found; i < total; i++) AddRow(unknownTemplate);
        }

        private GameObject AddRow(GameObject template)
        {
            GameObject row = Instantiate(template, list);
            row.SetActive(true);
            rows.Add(row);
            return row;
        }
    }
}
