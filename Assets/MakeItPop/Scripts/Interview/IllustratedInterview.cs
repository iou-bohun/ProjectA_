using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 그림으로 된 인터뷰 화면. 장소를 누르면 대화를 열고, 단서를 얻으면 메달과 수첩으로 이어 준다.
    /// 내용은 의뢰 데이터의 Interview Screen 칸에 연결된 에셋에서 가져온다.
    /// </summary>
    public class IllustratedInterview : MonoBehaviour
    {
        [Header("장소")]
        [SerializeField] private Camera shopCamera;
        [Tooltip("장소 프리팹이 들어갈 자리")]
        [SerializeField] private RectTransform shopSlot;
        [SerializeField] private InterviewBackdrop backdrop;

        [Header("위쪽")]
        [SerializeField] private Text titleText;
        [Tooltip("대화하는 동안 숨기는 버튼 묶음")]
        [SerializeField] private GameObject topButtons;
        [Tooltip("검토용 '조사할 곳 보기' 버튼을 보여 줄지 여부. 출시할 때는 끈다")]
        [SerializeField] private bool showHintButton = true;
        [SerializeField] private TextButton hintButton;
        [SerializeField] private TextButton soundButton;
        [SerializeField] private Sprite toggleOnSprite;
        [SerializeField] private Sprite toggleOffSprite;
        [SerializeField] private Button notebookButton;
        [SerializeField] private Text clueCountText;

        [Header("대화와 단서")]
        [SerializeField] private InterviewDialogue dialogue;
        [SerializeField] private InterviewCluePopup cluePopup;
        [SerializeField] private InterviewNotebook notebook;
        [SerializeField] private CanvasGroup toast;
        [SerializeField] private Text toastText;
        [SerializeField] private PaperBurst burst;

        [Header("소리")]
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip objectClip;
        [SerializeField] private AudioClip emptyClip;
        [SerializeField] private AudioClip choiceClip;
        [SerializeField] private AudioClip clueClip;

        private GameSession session;
        private InterviewShop shop;
        private bool showingHints;

        public void Begin(GameSession gameSession)
        {
            session = gameSession;
            InterviewScreenData screen = session.CurrentCommission.interviewScreen;
            GameConfig config = session.Config;
            gameObject.SetActive(true);

            shopCamera.backgroundColor = screen.marginColor;
            shop = Instantiate(screen.shopPrefab, shopSlot);
            shop.ShowHints(false);
            shop.Clicked += OnShopClicked;

            titleText.text = config.GetText(screen.titleKey);
            hintButton.gameObject.SetActive(showHintButton);
            hintButton.Setup(config.GetText("ui.show_spots"), ToggleHints);
            soundButton.Setup(config.GetText("ui.sound"), ToggleSound);
            notebookButton.onClick.AddListener(() => notebook.Show(session));

            dialogue.Setup(screen, session);
            dialogue.ClueReached += OnClueReached;
            dialogue.ChoiceMade += () => sound.PlayOneShot(choiceClip);
            dialogue.Closed += OnDialogueClosed;

            notebook.Setup();
            cluePopup.gameObject.SetActive(false);
            backdrop.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            RefreshClueCount();
        }

        // ---------- 조사 ----------

        private void OnShopClicked(InterviewHotspot spot, Vector2 screenPosition)
        {
            if (dialogue.IsOpen) return;
            burst.Play(screenPosition, spot == null ? 5 : 8, spot == null ? 60f : 110f);
            sound.PlayOneShot(spot == null ? emptyClip : objectClip);
            if (spot != null) StartTalk(spot.NextTalkId());
        }

        private void StartTalk(string talkId)
        {
            InterviewTalk talk = session.CurrentCommission.interviewScreen.FindTalk(talkId);
            shop.HideIfTalking(talk?.personId);
            backdrop.Show(shopCamera);
            topButtons.SetActive(false);
            dialogue.Open(talkId);
        }

        private void OnDialogueClosed()
        {
            backdrop.Hide();
            shop.HideIfTalking(null);
            topButtons.SetActive(true);
        }

        // ---------- 단서 ----------

        private void OnClueReached(int entryIndex)
        {
            session.FindClue(entryIndex);
            sound.PlayOneShot(clueClip);
            string clue = session.Config.GetText(session.CurrentCommission.interviewEntries[entryIndex].clueKey);
            cluePopup.Show(clue, OnCluePopupClosed);
            burst.Play(new Vector2(Screen.width * 0.5f, Screen.height * 0.61f), 26, 520f);
        }

        private void OnCluePopupClosed()
        {
            RefreshClueCount();
            if (session.FoundClueCount == session.CurrentCommission.TotalClueCount)
                StartCoroutine(ShowToast(session.Config.GetText("ui.clues_all_found")));
            dialogue.Continue();
        }

        private void RefreshClueCount() =>
            clueCountText.text = session.Config.GetText("ui.clue_count",
                ("found", session.FoundClueCount), ("total", session.CurrentCommission.TotalClueCount));

        private IEnumerator ShowToast(string text)
        {
            toastText.text = text;
            var rect = (RectTransform)toast.transform;
            rect.sizeDelta = new Vector2(toastText.preferredWidth + 90f, rect.sizeDelta.y);
            toast.gameObject.SetActive(true);
            yield return Ease.Play(0.25f, t => toast.alpha = t);
            yield return new WaitForSeconds(2.2f);
            yield return Ease.Play(0.25f, t => toast.alpha = 1f - t);
            toast.gameObject.SetActive(false);
        }

        // ---------- 위쪽 버튼 ----------

        private void ToggleHints()
        {
            showingHints = !showingHints;
            shop.ShowHints(showingHints);
            SetToggle(hintButton, showingHints);
        }

        private void ToggleSound()
        {
            sound.mute = !sound.mute;
            soundButton.Label = session.Config.GetText(sound.mute ? "ui.sound_off" : "ui.sound");
            SetToggle(soundButton, !sound.mute);
        }

        private void SetToggle(TextButton button, bool on) =>
            button.GetComponent<Image>().sprite = on ? toggleOnSprite : toggleOffSprite;

        private void Update()
        {
            if (session == null || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (cluePopup.IsOpen) cluePopup.Close();
            else if (dialogue.IsOpen) dialogue.Close();
            else if (notebook.IsOpen) notebook.Hide();
        }
    }
}
