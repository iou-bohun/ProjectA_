using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작업대. 준비된 그림과 문구를 격자에 배치하고, 중간 채점을 받고, 제출한다.</summary>
    public class WorkshopController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private TextButton buttonPrefab;
        [SerializeField] private PosterView poster;
        [SerializeField] private DeadlineTimer timer;
        [SerializeField] private ClientReaction reaction;

        [Header("도구 목록")]
        [SerializeField] private Transform pictureList;
        [SerializeField] private Transform phraseList;
        [SerializeField] private Transform colorList;
        [SerializeField] private Transform fontList;
        [SerializeField] private Text selectionText;
        [SerializeField] private TextButton deleteButton;

        [Header("의뢰 정보")]
        [SerializeField] private Text requestText;
        [SerializeField] private Text notebookText;

        [Header("중간 채점과 제출")]
        [SerializeField] private TextButton checkButton;
        [SerializeField] private Text checkText;
        [SerializeField] private TextButton submitButton;
        [Tooltip("제출 버튼을 한 번 누른 뒤 확인을 기다리는 시간(초)")]
        [SerializeField] private float confirmSeconds = 3f;

        private GameSession session;
        private PosterDesign design;
        private string currentColorId;
        private string currentFontId;
        private int usedChecks;
        private float confirmUntil = -1f;
        private bool submitted;

        /// <summary>현재 작업 중인 벽보. 테스트와 다른 기능에서 읽을 수 있다.</summary>
        public PosterDesign Design => design;

        private void Start()
        {
            session = GameSession.Get(config);
            CommissionData commission = session.CurrentCommission;

            design = new PosterDesign(config.gridWidth, config.gridHeight);
            currentColorId = config.colors[0].id;
            currentFontId = config.fonts[0].id;

            BuildToolButtons(commission);
            requestText.text = $"{commission.clientName}: “{commission.requestLine}”";
            notebookText.text = session.BuildNotebookText();
            deleteButton.Setup("선택한 항목 지우기", poster.RemoveSelected);
            checkButton.Setup("", RequestCheck);
            submitButton.Setup("제출하기", OnSubmitClicked);
            checkText.text = "";
            RefreshCheckButton();

            poster.Show(design, config, true);
            poster.SelectionChanged += OnSelectionChanged;
            poster.DesignChanged += reaction.NotifyChanged;
            reaction.Begin(session, design);
            OnSelectionChanged(null);

            timer.Expired += () => Submit(true);
            timer.Begin(commission.deadlineSeconds);
        }

        private void BuildToolButtons(CommissionData commission)
        {
            foreach (PictureOption option in commission.pictures)
                Instantiate(buttonPrefab, pictureList).Setup(option.label, () => AddPicture(option));
            foreach (PhraseOption option in commission.phrases)
                Instantiate(buttonPrefab, phraseList).Setup(option.text, () => AddPhrase(option));

            foreach (ColorOption option in config.colors)
            {
                TextButton button = Instantiate(buttonPrefab, colorList);
                button.Setup(option.label, () => ChooseColor(option.id));
                button.SetColors(option.color, option.color.grayscale > 0.5f ? Color.black : Color.white);
            }
            foreach (FontOption option in config.fonts)
            {
                TextButton button = Instantiate(buttonPrefab, fontList);
                button.Setup(option.label, () => ChooseFont(option.id));
                button.SetFont(option.GetFont(), option.style);
            }
        }

        private void Update()
        {
            // 확인 시간이 지나면 제출 버튼을 원래대로 돌린다.
            if (confirmUntil > 0f && Time.time > confirmUntil)
            {
                confirmUntil = -1f;
                submitButton.Label = "제출하기";
            }
            HandleKeyboard();
        }

        // 방향키로 한 칸씩 이동, Shift+방향키로 크기 조절, Delete로 삭제
        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (submitted || keyboard == null || poster.Selected == null) return;

            if (keyboard.deleteKey.wasPressedThisFrame) { poster.RemoveSelected(); return; }

            Vector2Int step = Vector2Int.zero;
            if (keyboard.leftArrowKey.wasPressedThisFrame) step.x--;
            if (keyboard.rightArrowKey.wasPressedThisFrame) step.x++;
            if (keyboard.upArrowKey.wasPressedThisFrame) step.y--;
            if (keyboard.downArrowKey.wasPressedThisFrame) step.y++;
            if (step == Vector2Int.zero) return;

            RectInt rect = poster.Selected.rect;
            if (keyboard.shiftKey.isPressed)
            {
                rect.width = Mathf.Min(rect.width + step.x, design.width - rect.x);
                rect.height = Mathf.Min(rect.height + step.y, design.height - rect.y);
            }
            else
            {
                rect.position += step;
            }
            poster.SetRect(poster.Selected, rect);
        }

        // ---------- 배치와 꾸미기 ----------

        private void AddPicture(PictureOption option)
        {
            AddItem(new PosterItem
            {
                kind = ItemKind.Picture, optionId = option.id, label = option.label, sprite = option.sprite,
                rect = CenteredRect(option.defaultSize)
            });
        }

        private void AddPhrase(PhraseOption option)
        {
            AddItem(new PosterItem
            {
                kind = ItemKind.Phrase, optionId = option.id, label = option.text,
                rect = CenteredRect(option.defaultSize)
            });
        }

        private void AddItem(PosterItem item)
        {
            if (submitted) return;
            item.colorId = currentColorId;
            item.fontId = currentFontId;
            poster.Add(item);
        }

        private RectInt CenteredRect(Vector2Int size) =>
            new RectInt((design.width - size.x) / 2, (design.height - size.y) / 2, size.x, size.y);

        /// <summary>선택한 항목의 색을 바꾸고, 다음에 놓을 항목에도 같은 색을 쓴다.</summary>
        private void ChooseColor(string colorId)
        {
            currentColorId = colorId;
            if (poster.Selected != null && !submitted)
            {
                poster.Selected.colorId = colorId;
                poster.RefreshItem(poster.Selected);
            }
            RefreshSelectionText();
        }

        private void ChooseFont(string fontId)
        {
            currentFontId = fontId;
            if (poster.Selected != null && !submitted)
            {
                poster.Selected.fontId = fontId;
                poster.RefreshItem(poster.Selected);
            }
            RefreshSelectionText();
        }

        private void OnSelectionChanged(PosterItem item)
        {
            deleteButton.Interactable = item != null;
            RefreshSelectionText();
        }

        private void RefreshSelectionText()
        {
            PosterItem item = poster.Selected;
            string color = config.FindColor(item != null ? item.colorId : currentColorId).label;
            string font = config.FindFont(item != null ? item.fontId : currentFontId).label;
            selectionText.text = item != null
                ? $"선택: {item.label}\n{color}, {font}"
                : $"선택 없음\n다음 항목: {color}, {font}";
        }

        // ---------- 중간 채점 ----------

        private void RequestCheck()
        {
            if (submitted) return;
            usedChecks++;
            var results = DesignEvaluator.Evaluate(design, session.CurrentCommission, config, session.CurrentTolerance());
            // 어떤 조건인지는 알려 주지 않고 개수만 보여 준다.
            checkText.text = $"{results.Count}개 중 {DesignEvaluator.CountSatisfied(results)}개 충족";
            RefreshCheckButton();
        }

        private void RefreshCheckButton()
        {
            int free = config.freeCheckCount - usedChecks;
            float multiplier = RewardCalculator.PenaltyMultiplier(usedChecks, config);
            checkButton.Label = free > 0
                ? $"중간 채점 (무료 {free}회)"
                : $"중간 채점 (보수 -{config.checkPenalty * 100f:0}%)\n현재 보수 {multiplier * 100f:0}%";
        }

        // ---------- 제출 ----------

        private void OnSubmitClicked()
        {
            // 제출하면 되돌릴 수 없으므로 두 번 눌러야 제출된다.
            if (confirmUntil > 0f) { Submit(false); return; }
            confirmUntil = Time.time + confirmSeconds;
            submitButton.Label = "한 번 더 누르면 제출";
        }

        private void Submit(bool byDeadline)
        {
            if (submitted) return;
            submitted = true;
            timer.Stop();
            session.Submit(design, usedChecks, byDeadline);
            SceneFlow.GoToResult();
        }
    }
}
