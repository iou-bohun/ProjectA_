using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작업 중에 펼쳐 보는 단서 수첩. 찾은 단서를 적고, 못 찾은 단서는 빈칸으로 남긴다.</summary>
    public class NotebookPanel : MonoBehaviour
    {
        [SerializeField] private PaperLabel countLabel;
        [SerializeField] private Transform list;
        [Tooltip("찾은 단서 한 줄의 견본(꺼 둔 상태로 복제해서 쓴다)")]
        [SerializeField] private GameObject foundTemplate;
        [Tooltip("모르는 단서 한 줄의 견본")]
        [SerializeField] private GameObject unknownTemplate;
        [SerializeField] private Color[] dotColors;

        public void Show(GameSession session)
        {
            GameConfig config = session.Config;
            List<InterviewEntry> entries = session.CurrentCommission.interviewEntries;
            int found = session.FoundClueCount;
            int total = session.CurrentCommission.TotalClueCount;
            countLabel.SetText(config.GetText("ui.notebook_count", ("found", found), ("total", total)));

            int number = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!session.IsClueFound(i)) continue;
                GameObject row = Instantiate(foundTemplate, list);
                row.GetComponentInChildren<Text>(true).text = config.GetText(entries[i].clueKey);
                row.GetComponentInChildren<Image>(true).color = dotColors[number++ % dotColors.Length];
                row.SetActive(true);
            }
            for (int i = found; i < total; i++) Instantiate(unknownTemplate, list).SetActive(true);
        }
    }
}
