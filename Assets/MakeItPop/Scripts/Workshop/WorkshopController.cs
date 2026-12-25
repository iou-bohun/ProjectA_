using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작업대. 준비된 그림과 문구를 격자에 배치하고, 중간 채점을 받고, 제출한다.</summary>
    public class WorkshopController : MonoBehaviour
    {
        // 문구가 많은 의뢰에서 문구 팝업을 늘릴 때 쓰는 값
        private const float PhrasePanelBase = 62f;
        private const float PhraseRowPitch = 68f;

        [SerializeField] private GameConfig config;
        [SerializeField] private PosterView poster;
        [SerializeField] private DeadlineTimer timer;
        [SerializeField] private ClientReaction reaction;
        [SerializeField] private LayerPanel layerPanel;
        [SerializeField] private NotebookPanel notebookPanel;
        [SerializeField] private ToolCursor cursor;

        [Header("팝업의 목록과 항목 프리팹")]
        [SerializeField] private Transform pictureList;
        [SerializeField] private ToolOption picturePrefab;
        [SerializeField] private HoverPopup phrasePopup;
        [SerializeField] private Transform phraseList;
        [SerializeField] private ToolOption phrasePrefab;
        [SerializeField] private Transform colorList;
        [SerializeField] private ToolOption colorPrefab;
        [SerializeField] private Transform fontList;
        [SerializeField] private ToolOption fontPrefab;
        [Tooltip("글씨체 도구에 찍힌 견본 글자. 고른 글씨체로 바뀐다")]
        [SerializeField] private Text fontToolGlyph;

        [Header("중간 채점과 제출")]
        [SerializeField] private Button checkButton;
        [SerializeField] private PaperLabel checkCostLabel;
        [SerializeField] private PaperLabel checkResultLabel;
        [SerializeField] private PaperLabel checkRewardLabel;
        [SerializeField] private Button submitButton;
        [SerializeField] private Text submitText;
        [Tooltip("제출을 한 번 누른 뒤 확인을 기다리는 시간(초)")]
        [SerializeField] private float confirmSeconds = 3f;

        // 항목의 id로 팝업의 버튼을 찾아 '사용 중'과 선택 표시를 바꾼다.
        private readonly Dictionary<string, ToolOption> pictureOptions = new Dictionary<string, ToolOption>();
        private readonly Dictionary<string, ToolOption> phraseOptions = new Dictionary<string, ToolOption>();
        private readonly Dictionary<string, ToolOption> colorOptions = new Dictionary<string, ToolOption>();
        private readonly Dictionary<string, ToolOption> fontOptions = new Dictionary<string, ToolOption>();

        private GameSession session;
        private PosterDesign design;
        private string currentColorId;
        private string currentFontId;
        private int usedChecks;
        private float confirmUntil = -1f;
        private bool submitted;

        /// <summary>현재 작업 중인 벽보. 테스트와 다른 기능에서 읽을 수 있다.</summary>
        public PosterDesign Design => design;

        // 화면 글자들이 Start에서 문구를 읽기 전에, 고친 문구 표를 다시 불러온다.
        private void Awake() => config.ReloadStrings();

        private void Start()
        {
            session = GameSession.Get(config);
            CommissionData commission = session.CurrentCommission;

            design = new PosterDesign(config.gridWidth, config.gridHeight);
            currentColorId = config.colors[0].id;
            currentFontId = config.fonts[0].id;

            BuildPictureAndPhraseOptions(commission);
            BuildColorAndFontOptions();
            checkButton.onClick.AddListener(RequestCheck);
            submitButton.onClick.AddListener(OnSubmitClicked);
            submitText.text = config.GetText("ui.submit");
            checkResultLabel.gameObject.SetActive(false);
            checkRewardLabel.gameObject.SetActive(false);
            RefreshCheckCost();

            poster.Show(design, config, true);
            poster.SelectionChanged += _ => RefreshOptions();
            poster.DesignChanged += RefreshOptions;
            poster.DesignChanged += reaction.NotifyChanged;
            layerPanel.Begin(poster, config);
            notebookPanel.Show(session);
            reaction.Begin(session, design);
            RefreshOptions();

            timer.Expired += () => Submit(true);
            timer.Begin(commission.deadlineSeconds);
        }

        private void BuildPictureAndPhraseOptions(CommissionData commission)
        {
            foreach (PictureOption option in commission.pictures)
            {
                ToolOption card = Instantiate(picturePrefab, pictureList);
                card.Setup(config.GetText(option.labelKey), () => AddPicture(option));
                ColorOption sample = config.FindColor(option.sampleColorId);
                card.Thumbnail.ShowPicture(option.sprite, option.detailSprite, sample != null ? sample.color : Color.gray);
                pictureOptions.Add(option.id, card);
            }
            foreach (PhraseOption option in commission.phrases)
            {
                ToolOption row = Instantiate(phrasePrefab, phraseList);
                row.Setup(config.GetText(option.textKey), () => AddPhrase(option));
                phraseOptions.Add(option.id, row);
            }
            phrasePopup.SetPanelHeight(PhrasePanelBase + PhraseRowPitch * commission.phrases.Count);
        }

        private void BuildColorAndFontOptions()
        {
            foreach (ColorOption option in config.colors)
            {
                ToolOption pot = Instantiate(colorPrefab, colorList);
                pot.Setup(config.GetText(option.labelKey), () => ChooseColor(option.id));
                pot.SetBackground(option.potSprite);
                colorOptions.Add(option.id, pot);
            }
            foreach (FontOption option in config.fonts)
            {
                ToolOption block = Instantiate(fontPrefab, fontList);
                block.Setup(config.GetText(option.labelKey), () => ChooseFont(option.id));
                block.Thumbnail.ShowGlyph(config.GetText("ui.sample_glyph"), option, fontToolGlyph.color);
                fontOptions.Add(option.id, block);
            }
        }

        private void Update()
        {
            // 확인 시간이 지나면 제출 인장을 원래대로 돌린다.
            if (confirmUntil > 0f && Time.time > confirmUntil)
            {
                confirmUntil = -1f;
                submitText.text = config.GetText("ui.submit");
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
                kind = ItemKind.Picture, optionId = option.id, label = config.GetText(option.labelKey),
                sprite = option.sprite, detailSprite = option.detailSprite,
                rect = CenteredRect(option.defaultSize)
            });
        }

        private void AddPhrase(PhraseOption option)
        {
            AddItem(new PosterItem
            {
                kind = ItemKind.Phrase, optionId = option.id, label = config.GetText(option.textKey),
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
            RefreshOptions();
        }

        private void ChooseFont(string fontId)
        {
            currentFontId = fontId;
            if (poster.Selected != null && !submitted)
            {
                poster.Selected.fontId = fontId;
                poster.RefreshItem(poster.Selected);
            }
            RefreshOptions();
        }

        /// <summary>팝업의 선택 표시와 '사용 중' 표시를 지금 벽보에 맞춘다.</summary>
        private void RefreshOptions()
        {
            PosterItem selected = poster.Selected;
            RefreshPlacedOptions(pictureOptions, ItemKind.Picture);
            RefreshPlacedOptions(phraseOptions, ItemKind.Phrase);

            string colorId = selected != null ? selected.colorId : currentColorId;
            string fontId = selected != null ? selected.fontId : currentFontId;
            foreach (KeyValuePair<string, ToolOption> pair in colorOptions) pair.Value.SetSelected(pair.Key == colorId);
            foreach (KeyValuePair<string, ToolOption> pair in fontOptions) pair.Value.SetSelected(pair.Key == fontId);

            cursor.SetBrushColor(config.FindColor(colorId).color);
            FontOption font = config.FindFont(fontId);
            fontToolGlyph.text = config.GetText("ui.sample_glyph");
            fontToolGlyph.font = font.font;
            fontToolGlyph.fontStyle = font.style;
        }

        private void RefreshPlacedOptions(Dictionary<string, ToolOption> options, ItemKind kind)
        {
            PosterItem selected = poster.Selected;
            foreach (KeyValuePair<string, ToolOption> pair in options)
            {
                pair.Value.SetUsed(design.items.Exists(i => i.kind == kind && i.optionId == pair.Key));
                pair.Value.SetSelected(selected != null && selected.kind == kind && selected.optionId == pair.Key);
            }
        }

        // ---------- 중간 채점 ----------

        private void RequestCheck()
        {
            if (submitted) return;
            usedChecks++;
            var results = DesignEvaluator.Evaluate(design, session.CurrentCommission, config, session.CurrentTolerance());
            // 어떤 조건인지는 알려 주지 않고 개수만 보여 준다.
            checkResultLabel.gameObject.SetActive(true);
            checkResultLabel.SetText(config.GetText("ui.check_result",
                ("total", results.Count), ("count", DesignEvaluator.CountSatisfied(results))));
            RefreshCheckCost();
        }

        private void RefreshCheckCost()
        {
            checkCostLabel.SetText(usedChecks < config.freeCheckCount
                ? config.GetText("ui.check_free")
                : config.GetText("ui.check_cost", ("percent", Mathf.RoundToInt(config.checkPenalty * 100f))));

            float multiplier = RewardCalculator.PenaltyMultiplier(usedChecks, config);
            if (multiplier >= 1f) return;
            checkRewardLabel.gameObject.SetActive(true);
            checkRewardLabel.SetText(config.GetText("ui.check_reward", ("percent", Mathf.RoundToInt(multiplier * 100f))));
        }

        // ---------- 제출 ----------

        private void OnSubmitClicked()
        {
            // 제출하면 되돌릴 수 없으므로 두 번 눌러야 제출된다.
            if (confirmUntil > 0f) { Submit(false); return; }
            confirmUntil = Time.time + confirmSeconds;
            submitText.text = config.GetText("ui.submit_confirm");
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
