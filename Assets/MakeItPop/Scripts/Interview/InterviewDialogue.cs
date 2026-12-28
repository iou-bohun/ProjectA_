using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 양쪽의 인물, 대화창, 선택지, 가운데의 물건. 대사를 한 줄씩 보여 주기만 하고,
    /// 단서를 적거나 화면을 어둡게 하는 일은 IllustratedInterview가 한다.
    /// </summary>
    public class InterviewDialogue : MonoBehaviour
    {
        [Header("인물")]
        [SerializeField] private RectTransform leftSlot;
        [SerializeField] private RectTransform rightSlot;
        [SerializeField] private Text leftName;
        [SerializeField] private Text rightName;

        [Header("대화창")]
        [Tooltip("화면 어디를 눌러도 다음으로 넘어가는 투명한 버튼")]
        [SerializeField] private Button advanceArea;
        [SerializeField] private Text speech;
        [SerializeField] private GameObject nextMark;
        [Tooltip("위에서 아래 순서. 개수가 모자라면 아래쪽부터 쓴다")]
        [SerializeField] private TextButton[] choiceButtons;
        [SerializeField] private float secondsPerLetter = 0.034f;

        [Header("물건")]
        [SerializeField] private RectTransform item;
        [SerializeField] private Image itemCard;
        [SerializeField] private Image itemImage;
        [SerializeField] private Vector2 itemMaxSize = new Vector2(600f, 560f);
        [SerializeField] private Vector2 itemOnCardMaxSize = new Vector2(480f, 440f);
        [SerializeField] private float itemCardMargin = 50f;

        private readonly Dictionary<string, InterviewPersonView> people = new Dictionary<string, InterviewPersonView>();
        private InterviewScreenData screen;
        private GameSession session;
        private InterviewPersonView me, other;
        private InterviewTalk talk;
        private int step;
        private string fullText = "";
        private float shownLetters;
        private bool typing;
        private bool choosing;
        private bool waiting; // 단서 메달이 닫히기를 기다리는 중
        private float itemAge;

        public bool IsOpen => talk != null;
        public bool IsChoosing => choosing;
        public bool IsTyping => typing;

        /// <summary>처음 듣는 단서가 있는 줄을 다 읽었다. Continue를 부를 때까지 멈춰 있는다.</summary>
        public event Action<int> ClueReached;
        public event Action ChoiceMade;
        public event Action Closed;

        public void Setup(InterviewScreenData screenData, GameSession gameSession)
        {
            screen = screenData;
            session = gameSession;
            me = Instantiate(screen.me.prefab, leftSlot);
            leftName.text = session.Config.GetText(screen.me.nameKey);
            advanceArea.onClick.AddListener(Advance);
            gameObject.SetActive(false);
        }

        public void Open(string talkId)
        {
            InterviewTalk next = screen.FindTalk(talkId);
            if (next == null) { Debug.LogError($"{screen.name}에 '{talkId}' 대화가 없습니다."); return; }

            bool wasOpen = IsOpen;
            talk = next;
            step = 0;
            gameObject.SetActive(true);
            ShowOther(wasOpen);
            if (!wasOpen) me.Enter(true);
            me.SetFace(InterviewFace.Neutral);
            ShowItem();
            ShowStep();
        }

        /// <summary>글이 나오는 중이면 한 번에 다 보여 주고, 다 나왔으면 다음 줄로 간다.</summary>
        public void Advance()
        {
            if (!IsOpen || choosing || waiting) return;
            if (typing) { FinishTyping(); return; }

            int clue = talk.lines[step].clueEntry;
            waiting = clue >= 0 && !session.IsClueFound(clue);
            if (waiting) ClueReached?.Invoke(clue);
            else Continue();
        }

        public void Continue()
        {
            if (!IsOpen) return;
            waiting = false;
            step++;
            ShowStep();
        }

        public void Close()
        {
            if (!IsOpen) return;
            talk = null;
            typing = choosing = waiting = false;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        // ---------- 진행 ----------

        private void ShowStep()
        {
            ShowChoices(false);
            if (step < talk.lines.Count) ShowLine(talk.lines[step]);
            else if (talk.choices.Count > 0) ShowChoices(true);
            else MoveTo(talk.nextTalkId);
        }

        private void MoveTo(string talkId)
        {
            if (string.IsNullOrEmpty(talkId)) Close();
            else Open(talkId);
        }

        private void ShowLine(InterviewLine line)
        {
            InterviewPersonView speaker = line.byMe ? me : other;
            if (speaker != null) speaker.SetFace(line.face);
            me.SetState(!line.byMe, line.byMe);
            if (other != null) other.SetState(line.byMe, !line.byMe);
            leftName.transform.parent.gameObject.SetActive(line.byMe);
            rightName.transform.parent.gameObject.SetActive(!line.byMe);

            fullText = TextOf(line);
            shownLetters = 0f;
            typing = true;
            nextMark.SetActive(false);
            ShowLetters();
        }

        private string TextOf(InterviewLine line)
        {
            if (line.entry < 0) return session.Config.GetText(line.textKey);
            InterviewEntry entry = session.CurrentCommission.interviewEntries[line.entry];
            return line.usePressText ? entry.pressText : entry.text;
        }

        private void FinishTyping()
        {
            typing = false;
            speech.text = fullText;
            nextMark.SetActive(true);
            me.SetState(!talk.lines[step].byMe, false);
            if (other != null) other.SetState(talk.lines[step].byMe, false);
        }

        /// <summary>아직 나오지 않은 글자도 투명하게 넣어 두어 도중에 줄이 바뀌지 않게 한다.</summary>
        private void ShowLetters()
        {
            int count = Mathf.Min((int)shownLetters, fullText.Length);
            speech.text = $"{fullText.Substring(0, count)}<color=#00000000>{fullText.Substring(count)}</color>";
        }

        private void ShowChoices(bool show)
        {
            choosing = show;
            if (show) nextMark.SetActive(false);
            int first = choiceButtons.Length - talk.choices.Count;
            if (show && first < 0) Debug.LogError($"{talk.id}의 선택지는 {choiceButtons.Length}개까지 보일 수 있습니다.");

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool used = show && i >= first;
                choiceButtons[i].gameObject.SetActive(used);
                if (!used) continue;
                InterviewChoice choice = talk.choices[i - first];
                string label = choice.entry >= 0
                    ? session.CurrentCommission.interviewEntries[choice.entry].label
                    : session.Config.GetText(choice.labelKey);
                choiceButtons[i].Setup(label, () =>
                {
                    ChoiceMade?.Invoke();
                    MoveTo(choice.nextTalkId);
                });
            }
        }

        // ---------- 인물과 물건 ----------

        private void ShowOther(bool wasOpen)
        {
            InterviewPersonView previous = other;
            InterviewPerson person = screen.FindPerson(talk.personId);
            other = null;
            if (person != null)
            {
                if (!people.TryGetValue(person.id, out other))
                    people[person.id] = other = Instantiate(person.prefab, rightSlot);
                rightName.text = session.Config.GetText(person.nameKey);
                if (!wasOpen || other != previous) other.SetFace(InterviewFace.Neutral);
            }
            foreach (InterviewPersonView view in people.Values) view.gameObject.SetActive(view == other);
            if (other != null && (!wasOpen || other != previous)) other.Enter(false);
        }

        private void ShowItem()
        {
            item.gameObject.SetActive(talk.item != null);
            if (talk.item == null) return;

            // 그림은 기준 화면의 2배 크기로 만들어져 있다. 목업처럼 1.6배로 키우되 자리를 넘지 않게 한다.
            Vector2 size = talk.item.rect.size * 0.5f * 1.6f;
            Vector2 max = talk.itemOnCard ? itemOnCardMaxSize : itemMaxSize;
            size *= Mathf.Min(1f, max.x / size.x, max.y / size.y);

            itemImage.sprite = talk.item;
            itemImage.rectTransform.sizeDelta = size;
            itemCard.enabled = talk.itemOnCard;
            itemCard.rectTransform.sizeDelta = size + Vector2.one * itemCardMargin * 2f;
            itemAge = 0f;
            item.localScale = Vector3.zero;
        }

        private void Update()
        {
            if (typing)
            {
                shownLetters += Time.deltaTime / secondsPerLetter;
                if (shownLetters >= fullText.Length) FinishTyping();
                else ShowLetters();
            }
            if (item.gameObject.activeSelf && itemAge < 1f)
            {
                itemAge = Mathf.Min(1f, itemAge + Time.deltaTime / 0.35f);
                item.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(itemAge));
            }
            if (nextMark.activeSelf)
            {
                Vector3 position = nextMark.transform.localPosition;
                position.y = MarkHeight() + Mathf.PingPong(Time.time * 16f, 8f);
                nextMark.transform.localPosition = position;
            }
        }

        private float? markY;
        private float MarkHeight() => markY ??= nextMark.transform.localPosition.y;
    }
}
