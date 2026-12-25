using System.Collections;
using NUnit.Framework;
using UnityEngine;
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
            yield return AcceptAndInvestigate("5/5", "“팝하게”가 무슨 뜻인가요?");
            Click("빵"); Click("주황"); Resize(12, 14); Move(0, 0);
            Click("용 화덕 빵집"); Click("빨강"); Move(0, 15);
            Click("갓 구운 빵!"); Click("초록"); Move(0, 19);
            Click("축제 깃발"); Click("보라"); Move(14, 0);
            Click("중간 채점");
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
            Click("용기사"); Move(9, 4);
            Click("첫 수련 무료"); Click("금색"); Click("굵은 글씨체"); Move(0, 20);
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("조건 4개 중 4개 충족"));
            Click("대기실로");
            yield return WaitForScene(SceneFlow.Lobby);

            // ---------- 3번 의뢰: 일부만 맞힌 뒤 다시 도전 ----------
            yield return AcceptAndInvestigate("5/5", null);
            Click("고요한 유물점"); Move(0, 0);
            yield return SubmitAndFinish();
            Assert.IsTrue(HasText("조건 5개 중 3개 충족"));
            Click("다시 도전");
            yield return WaitForScene(SceneFlow.Interview);
            Assert.IsTrue(HasText("단서 5/5"), "다시 도전해도 찾은 단서는 남아 있어야 한다");
            Click("작업 시작");
            yield return WaitForScene(SceneFlow.Workshop);
            Click("유물 항아리"); Move(7, 8);
            Click("고요한 유물점"); Move(7, 24);
            Click("오래된 것은 말이 없다"); Move(3, 20);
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
            Click("빵");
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
            Click("작업 시작");
            yield return WaitForScene(SceneFlow.Workshop);

            Click("빵"); Resize(12, 14); // 파란색 금지 + 빵 30% = 2개 만족
            Click("중간 채점"); Click("중간 채점"); Click("중간 채점");
            Assert.IsTrue(HasText("현재 보수 80%"));
            yield return SubmitAndFinish();
            // 100 × 2/3 × 80% = 53
            Assert.IsTrue(HasText("받은 돈 +53"));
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
            Click("제출하기");
            yield return null;
            Assert.AreEqual(SceneFlow.Workshop, SceneManager.GetActiveScene().name, "한 번만 눌러서는 제출되지 않아야 한다");
            Click("한 번 더 누르면 제출");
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
                string text = button.GetComponentInChildren<Text>().text;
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

        private static bool HasText(string content)
        {
            foreach (Text text in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude))
                if (text.text.Contains(content)) return true;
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
