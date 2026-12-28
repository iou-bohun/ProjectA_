using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MakeItPop.Tests
{
    /// <summary>실제 씬에서 버튼을 눌러 가며 게임 루프를 처음부터 끝까지 진행한다.</summary>
    public class GameLoopTests
    {
        [SetUp]
        public void SetUp() => GameSession.ResetSession();

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameSession.ResetSession();
        }

        [UnityTest]
        public IEnumerator FullLoop_ThreeCommissions_WithUpgrade()
        {
            SceneFlow.GoToLobby();
            yield return WaitForScene(SceneFlow.Lobby);
            Assert.IsFalse(FindButton("2. 강근육").interactable, "2번 의뢰는 처음에 잠겨 있어야 한다");

            // ---------- 1번 의뢰 ----------
            yield return InvestigateBakery();
            Pick("빵"); Pick("주황"); Resize(12, 14); Move(0, 3);
            Pick("용 화덕 빵집"); Pick("빨강"); Move(0, 18);
            Pick("갓 구운 빵!"); Pick("초록"); Move(0, 22);
            Pick("축제 깃발"); Pick("보라"); Move(0, 0);
            Check();
            Assert.IsTrue(HasText("3개 중 3개 충족"));
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("받은 돈 +100   받은 평판 +15"));
            Click("대기실로");
            yield return WaitForScene(SceneFlow.Lobby);

            // ---------- 대기: 강화 구매 ----------
            Assert.IsTrue(HasText("돈 100     평판 15"));
            Click("마법 제도판");
            Assert.IsTrue(HasText("돈 20     평판 15"));
            Assert.IsFalse(FindButton("마법 제도판").interactable, "강화가 끝나면 다시 살 수 없어야 한다");

            // ---------- 2번 의뢰: 강화 덕분에 한 칸 어긋나도 통과 ----------
            yield return AcceptAndInvestigate("6/6", "고급스러운데 세게요?");
            Pick("용기사"); Move(9, 4);
            Pick("첫 수련 무료"); Pick("금색"); Pick("굵은"); Move(0, 20);
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("조건 4개 중 4개 충족"));
            Click("대기실로");
            yield return WaitForScene(SceneFlow.Lobby);

            // ---------- 3번 의뢰: 일부만 맞힌 뒤 다시 도전 ----------
            yield return AcceptAndInvestigate("5/5", null);
            Pick("고요한 유물점"); Move(0, 0);
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("조건 5개 중 3개 충족"));
            Click("다시 도전");
            yield return WaitForScene(SceneFlow.Interview);
            Assert.IsTrue(HasText("단서 5/5"), "다시 도전해도 찾은 단서는 남아 있어야 한다");
            Click("작업 시작");
            yield return WaitForScene(SceneFlow.Workshop);
            Pick("유물 항아리"); Move(7, 8);
            Pick("고요한 유물점"); Move(7, 24);
            Pick("오래된 것은 말이 없다"); Move(3, 20);
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("조건 5개 중 5개 충족"));
            Assert.IsTrue(HasText("나아진 만큼만"));
            Click("대기실로");
            yield return WaitForScene(SceneFlow.Lobby);
            // 100 - 80 + 130 + 160 (3번은 두 번에 나누어 합계 160)
            Assert.IsTrue(HasText("돈 310     평판 45"));
        }

        [UnityTest]
        public IEnumerator Deadline_SubmitsAutomatically()
        {
            SceneFlow.GoToWorkshop();
            yield return WaitForScene(SceneFlow.Workshop);
            Pick("빵");
            Time.timeScale = 100f;
            yield return WaitForScene(SceneFlow.Result, 20f);
            Time.timeScale = 1f;
            Assert.IsTrue(HasText("마감!"));
        }

        [UnityTest]
        public IEnumerator Interview_DoesNotRequireAllClues_AndPaidCheckReducesReward()
        {
            SceneFlow.GoToLobby();
            yield return WaitForScene(SceneFlow.Lobby);
            Click("의뢰 수락");
            yield return WaitForScene(SceneFlow.Interview);
            Assert.IsTrue(HasText("단서 0/5"));
            yield return StartWorkFromNotebook();

            Pick("빵"); Resize(12, 14); // 파란색 금지 + 빵 30% = 2개 만족
            Check(); Check(); Check();
            Assert.IsTrue(HasText("현재 보수 80%"));
            yield return SubmitAndFinish();
            // 100 × 2/3 × 80% = 53
            Assert.IsTrue(HasText("받은 돈 +53"));
        }

        [UnityTest]
        public IEnumerator LayerPanel_DragChangesOrderOnPoster()
        {
            SceneFlow.GoToWorkshop();
            yield return WaitForScene(SceneFlow.Workshop);
            Pick("빵"); Pick("화덕 용"); Pick("용 화덕 빵집");
            var poster = Object.FindAnyObjectByType<PosterView>();
            Assert.AreEqual("bread,dragon,shop", Order(poster));

            // 맨 윗줄(가장 앞의 문구)을 맨 아래로 끌면 가장 뒤로 간다.
            HoverPopup popup = OpenPopupOf<LayerPanel>();
            yield return DragRow("shop", 3);
            Assert.AreEqual("shop,bread,dragon", Order(poster));
            yield return DragRow("bread", 0);
            Assert.AreEqual("shop,dragon,bread", Order(poster));

            // 바뀐 순서가 실제로 그려지는 순서에도 반영되어야 한다.
            PosterItemView[] views = poster.GetComponentsInChildren<PosterItemView>();
            Assert.AreEqual("shop", views[0].Item.optionId);
            Assert.AreEqual("bread", views[2].Item.optionId);
            popup.Close();
        }

        [UnityTest]
        public IEnumerator Popups_OpenOnlyOneAtATime()
        {
            SceneFlow.GoToWorkshop();
            yield return WaitForScene(SceneFlow.Workshop);
            HoverPopup[] popups = Object.FindObjectsByType<HoverPopup>(FindObjectsInactive.Exclude);
            Assert.AreEqual(6, popups.Length);
            foreach (HoverPopup popup in popups)
            {
                popup.Open();
                Assert.AreEqual(1, System.Array.FindAll(popups, p => p.IsOpen).Length);
            }
            // 마우스가 도구 위에 없으면 잠시 뒤 저절로 닫힌다.
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsFalse(System.Array.Exists(popups, p => p.IsOpen));
        }

        // ---------- 그림으로 된 인터뷰 ----------

        [UnityTest]
        public IEnumerator IllustratedInterview_ClicksReachSpots_AndCluesAreRecordedOnce()
        {
            yield return OpenFirstInterview();
            var dialogue = Object.FindAnyObjectByType<InterviewDialogue>(FindObjectsInactive.Include);

            // 빈 곳은 대화를 열지 않는다. 겹치는 곳에서는 앞에 선 오븐자가 눌린다.
            ClickScreen(960, 1040);
            Assert.IsFalse(dialogue.IsOpen);
            ClickScreen(940, 400);
            Assert.IsTrue(dialogue.IsOpen);
            Assert.IsTrue(HasText("오븐자"));
            Assert.IsNull(GameObject.Find("clue_count"), "대화하는 동안 위쪽 버튼은 숨는다");
            dialogue.Close();
            Assert.IsNotNull(GameObject.Find("clue_count"));

            ClickScreen(720, 150);
            yield return FinishTalk(dialogue);
            Assert.IsTrue(HasText("단서 1/5"));

            // 같은 물건을 다시 조사하면 메달 없이 지나간다.
            ClickScreen(720, 150);
            for (int i = 0; i < 4; i++)
            {
                dialogue.Advance();
                Assert.IsNull(Object.FindAnyObjectByType<InterviewCluePopup>(), "이미 찾은 단서는 다시 나오지 않아야 한다");
            }
            Assert.IsFalse(dialogue.IsOpen);
            Assert.IsTrue(HasText("단서 1/5"));
        }

        [UnityTest]
        public IEnumerator IllustratedInterview_ClueMedalWaitsForClick()
        {
            yield return OpenFirstInterview();
            var dialogue = Object.FindAnyObjectByType<InterviewDialogue>(FindObjectsInactive.Include);
            ClickScreen(720, 150);
            for (int i = 0; i < 8; i++) dialogue.Advance();
            Assert.IsTrue(dialogue.IsOpen, "메달이 떠 있는 동안에는 대화가 넘어가지 않아야 한다");
            ClickObject("CloseArea");
            Assert.IsFalse(dialogue.IsOpen);
        }

        [UnityTest]
        public IEnumerator InterviewWithoutArt_UsesButtonView()
        {
            yield return OpenFirstInterview();
            Assert.IsNull(Object.FindAnyObjectByType<GridLayoutGroup>(), "그림이 있는 의뢰에서는 버튼 화면이 꺼져 있어야 한다");

            var config = GameSession.Get(null).Config;
            Assert.IsNull(config.commissions[1].interviewScreen);
            var session = GameSession.Get(null);
            typeof(GameSession).GetProperty("CurrentCommission").SetValue(session, config.commissions[1]);
            SceneFlow.GoToInterview();
            yield return null;
            yield return WaitForScene(SceneFlow.Interview);
            Assert.IsNull(Object.FindAnyObjectByType<IllustratedInterview>());
            Assert.IsTrue(HasText("단서 0/6"));
        }

        private static IEnumerator OpenFirstInterview()
        {
            SceneFlow.GoToLobby();
            yield return WaitForScene(SceneFlow.Lobby);
            Click("의뢰 수락");
            yield return WaitForScene(SceneFlow.Interview);
        }

        /// <summary>빵집의 모든 곳을 조사해 단서 5개를 모은 뒤 수첩에서 작업을 시작한다.</summary>
        private static IEnumerator InvestigateBakery()
        {
            Click("의뢰 수락");
            yield return WaitForScene(SceneFlow.Interview);
            var dialogue = Object.FindAnyObjectByType<InterviewDialogue>(FindObjectsInactive.Include);

            var spots = new[]
            {
                new Vector2(360, 340), new Vector2(720, 150), new Vector2(1350, 300), new Vector2(1690, 250),
                new Vector2(1690, 550), new Vector2(300, 800), new Vector2(1690, 800)
            };
            foreach (Vector2 spot in spots)
            {
                ClickScreen(spot.x, spot.y);
                Assert.IsTrue(dialogue.IsOpen, $"{spot}에서 대화가 열려야 한다");
                yield return FinishTalk(dialogue);
            }

            ClickScreen(940, 600);
            SkipLines(dialogue);
            Click("“팝하게”가 무슨 뜻인가요?");
            SkipLines(dialogue);
            Click("더 캐묻기");
            SkipLines(dialogue);
            Click("대화 마치기");
            Assert.IsFalse(dialogue.IsOpen);

            Assert.IsTrue(HasText("단서 5/5"));
            yield return StartWorkFromNotebook();
        }

        private static IEnumerator StartWorkFromNotebook()
        {
            ClickObject("clue_count");
            yield return null;
            Click("작업 시작");
            yield return WaitForScene(SceneFlow.Workshop);
        }

        private static IEnumerator FinishTalk(InterviewDialogue dialogue)
        {
            SkipLines(dialogue);
            Assert.IsFalse(dialogue.IsOpen);
            yield return null;
        }

        /// <summary>선택지가 나오거나 대화가 끝날 때까지 넘긴다. 단서 메달이 나오면 닫는다.</summary>
        private static void SkipLines(InterviewDialogue dialogue)
        {
            for (int i = 0; i < 30 && dialogue.IsOpen && !dialogue.IsChoosing; i++)
            {
                dialogue.Advance();
                var medal = Object.FindAnyObjectByType<InterviewCluePopup>();
                if (medal != null) medal.Close();
            }
        }

        /// <summary>1920x1080 기준 위치를 실제 마우스처럼 눌러, 맨 앞에 있는 것이 반응하게 한다.</summary>
        private static void ClickScreen(float x, float y)
        {
            float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(Screen.width / 2f + (x - 960) * scale, Screen.height / 2f + (540 - y) * scale)
            };
            var results = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);
            Assert.Greater(results.Count, 0, $"({x}, {y})에 누를 것이 없습니다");
            pointer.pointerCurrentRaycast = pointer.pointerPressRaycast = results[0];
            ExecuteEvents.ExecuteHierarchy(results[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        // ---------- 진행 도우미 ----------

        private static IEnumerator AcceptAndInvestigate(string clueCount, string pressTopic)
        {
            Click("의뢰 수락");
            yield return WaitForScene(SceneFlow.Interview);
            int buttonCount = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).Length;
            Assert.Greater(buttonCount, 5);
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
                if (button.GetComponentInParent<GridLayoutGroup>() != null) button.onClick.Invoke();
            if (pressTopic != null)
            {
                Click(pressTopic);
                Click("더 캐묻기");
            }
            Assert.IsTrue(HasText("단서 " + clueCount));
            Click("작업 시작");
            yield return WaitForScene(SceneFlow.Workshop);
        }

        private static IEnumerator SubmitAndFinish()
        {
            ClickObject("tools_submit_seal");
            yield return null;
            Assert.AreEqual(SceneFlow.Workshop, SceneManager.GetActiveScene().name, "한 번만 눌러서는 제출되지 않아야 한다");
            Assert.IsTrue(HasText("한 번 더!"));
            ClickObject("tools_submit_seal");
            yield return WaitForScene(SceneFlow.Result);
            Click("건너뛰기");
            float limit = Time.realtimeSinceStartup + 10f;
            while (!HasText("받은 돈") && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsTrue(HasText("받은 돈"), "결과가 끝까지 나와야 한다");
        }

        private static IEnumerator WaitForScene(string name, float seconds = 10f)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null; // Start가 실행될 때까지 한 프레임 기다린다
            yield return null;
        }

        private static Button FindButton(string label)
        {
            Button partial = null;
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            {
                Text child = button.GetComponentInChildren<Text>();
                if (child == null) continue; // 그림만 있는 버튼
                string text = child.text;
                if (text == label) return button;
                if (text.StartsWith(label)) partial = button;
            }
            Assert.IsNotNull(partial, $"'{label}' 버튼이 없습니다");
            return partial;
        }

        private static void Click(string label)
        {
            Button button = FindButton(label);
            Assert.IsTrue(button.interactable, $"'{label}' 버튼이 꺼져 있습니다");
            button.onClick.Invoke();
        }

        /// <summary>작업대의 팝업을 열고 그 안의 항목을 고른다.</summary>
        private static void Pick(string label)
        {
            foreach (ToolOption option in Object.FindObjectsByType<ToolOption>(FindObjectsInactive.Include))
            {
                if (!System.Array.Exists(option.GetComponentsInChildren<Text>(true), t => t.name == "Label" && t.text == label)) continue;
                option.GetComponentInParent<HoverPopup>(true).Open();
                Assert.IsTrue(option.gameObject.activeInHierarchy, $"'{label}' 항목이 팝업에 보여야 한다");
                option.GetComponent<Button>().onClick.Invoke();
                return;
            }
            Assert.Fail($"'{label}' 항목이 팝업에 없습니다");
        }

        private static void Check() => ClickObject("tools_check_magnifier");

        private static void ClickObject(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();

        private static HoverPopup OpenPopupOf<T>() where T : Component
        {
            HoverPopup popup = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include).GetComponentInParent<HoverPopup>(true);
            popup.Open();
            popup.KeepOpen = true;
            return popup;
        }

        private static string Order(PosterView poster) =>
            string.Join(",", poster.Design.items.ConvertAll(i => i.optionId));

        /// <summary>레이어 한 줄을 잡아 gap번째 줄 위의 틈으로 끈다.</summary>
        private static IEnumerator DragRow(string optionId, int gap)
        {
            yield return null;
            LayerRow row = System.Array.Find(Object.FindObjectsByType<LayerRow>(FindObjectsInactive.Exclude), r => r.Item.optionId == optionId);
            var content = (RectTransform)row.transform.parent;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = content.TransformPoint(new Vector3(100f, -67f * gap))
            };
            row.OnPointerDown(pointer);
            row.OnBeginDrag(pointer);
            row.OnDrag(pointer);
            yield return null;
            row.OnEndDrag(pointer);
            row.GetComponentInParent<HoverPopup>().KeepOpen = true;
        }

        private static bool HasText(string content)
        {
            foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
                if (System.Text.RegularExpressions.Regex.Replace(text.text, "<.*?>", "").Contains(content)) return true;
            return false;
        }

        private static void Move(int x, int y)
        {
            var poster = Object.FindAnyObjectByType<PosterView>();
            RectInt rect = poster.Selected.rect;
            poster.SetRect(poster.Selected, new RectInt(x, y, rect.width, rect.height));
        }

        private static void Resize(int width, int height)
        {
            var poster = Object.FindAnyObjectByType<PosterView>();
            RectInt rect = poster.Selected.rect;
            poster.SetRect(poster.Selected, new RectInt(rect.x, rect.y, width, height));
        }
    }
}
