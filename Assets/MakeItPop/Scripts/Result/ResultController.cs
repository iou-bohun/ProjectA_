using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 결과 화면. 게시판에 벽보가 걸리고 → 사람들이 모이고 → 성과 → 상세 채점 순서로 보여 준다.
    /// 보상은 제출할 때 이미 지급되었고, 여기서는 보여 주기만 한다.
    /// </summary>
    public class ResultController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private PosterView poster;

        [Header("사람들이 모이는 장면")]
        [SerializeField] private RectTransform crowdLayer;
        [SerializeField] private RectTransform personPrefab;
        [Tooltip("모든 조건을 만족했을 때 모이는 사람 수")]
        [SerializeField] private int maxCrowd = 24;
        [SerializeField] private float crowdSeconds = 2.5f;

        [Header("성과와 채점")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text performanceText;
        [SerializeField] private Text scoreText;
        [SerializeField] private float stepDelay = 0.8f;

        [Header("버튼")]
        [SerializeField] private TextButton skipButton;
        [SerializeField] private TextButton retryButton;
        [SerializeField] private TextButton lobbyButton;

        private GameSession session;
        private CommissionResult result;
        private bool skip;

        private void Start()
        {
            session = GameSession.Get(config);
            // 이 씬만 따로 실행했을 때는 보여 줄 결과가 없으므로 대기실로 보낸다.
            if (session.LastResult == null) { SceneFlow.GoToLobby(); return; }
            result = session.LastResult;

            titleText.text = result.byDeadline ? "마감! 벽보가 그대로 게시판에 걸렸다" : "벽보가 마을 게시판에 걸렸다";
            performanceText.text = "";
            scoreText.text = "";
            poster.Show(result.design, config, false);

            skipButton.Setup("건너뛰기", () => skip = true);
            retryButton.Setup("다시 도전", Retry);
            lobbyButton.Setup("대기실로", SceneFlow.GoToLobby);
            retryButton.gameObject.SetActive(false);
            lobbyButton.gameObject.SetActive(false);

            StartCoroutine(PlaySequence());
        }

        private void Retry()
        {
            session.Accept(result.commission);
            SceneFlow.GoToInterview();
        }

        private IEnumerator PlaySequence()
        {
            yield return Wait(stepDelay);
            yield return GatherCrowd();

            performanceText.text = BuildPerformanceText();
            yield return Wait(stepDelay);

            var text = new StringBuilder();
            foreach (ConditionResult condition in result.conditions)
            {
                text.AppendLine(condition.satisfied
                    ? $"<color=#7CD67C>성공</color>  {condition.condition.description}  ({condition.measured})"
                    : $"<color=#FF8A75>실패</color>  {condition.condition.description}  ({condition.measured})");
                scoreText.text = text.ToString();
                yield return Wait(stepDelay);
            }

            text.AppendLine();
            text.Append(BuildRewardText());
            scoreText.text = text.ToString();

            skipButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
            lobbyButton.gameObject.SetActive(true);
        }

        /// <summary>만족한 조건 비율만큼 사람(임시 도형)이 벽보 앞으로 걸어온다.</summary>
        private IEnumerator GatherCrowd()
        {
            int count = Mathf.RoundToInt(maxCrowd * result.SatisfiedRate);
            var people = new RectTransform[count];
            var from = new Vector2[count];
            var to = new Vector2[count];
            Rect area = crowdLayer.rect;

            for (int i = 0; i < count; i++)
            {
                people[i] = Instantiate(personPrefab, crowdLayer);
                people[i].GetComponent<Image>().color = Color.HSVToRGB(Random.value, 0.35f, 0.9f);
                to[i] = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                float side = Random.value < 0.5f ? area.xMin - 200f : area.xMax + 200f;
                from[i] = new Vector2(side, to[i].y);
                people[i].localPosition = from[i]; // area와 같은 기준점을 쓰는 좌표
            }

            for (float t = 0f; t < 1f && count > 0; t += Time.deltaTime / crowdSeconds)
            {
                if (skip) break;
                for (int i = 0; i < count; i++)
                    people[i].localPosition = Vector2.Lerp(from[i], to[i], Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            for (int i = 0; i < count; i++) people[i].localPosition = to[i];
        }

        private string BuildPerformanceText()
        {
            float rate = result.SatisfiedRate;
            string comment = rate >= 1f ? "“바로 이거예요! 제가 원하던 거!”"
                : rate >= 0.5f ? "“음… 나쁘진 않은데, 뭔가 아쉽네요.”"
                : "“이건 제가 말한 게 아닌데요…”";
            return $"손님 {Mathf.RoundToInt(rate * 100f)}명이 벽보를 보고 찾아왔다\n{config.GetText(result.commission.clientNameKey)}: {comment}";
        }

        private string BuildRewardText()
        {
            string text = $"조건 {result.conditions.Count}개 중 {result.satisfiedCount}개 충족";
            float multiplier = RewardCalculator.PenaltyMultiplier(result.usedChecks, config);
            if (multiplier < 1f) text += $"\n유료 중간 채점으로 보수 {multiplier * 100f:0}% 적용";
            if (result.moneyEarned < result.moneyScore) text += "\n재도전이라 이전 최고 기록보다 나아진 만큼만 받는다";
            return text + $"\n\n받은 돈 +{result.moneyEarned}   받은 평판 +{result.reputationEarned}";
        }

        /// <summary>건너뛰기를 누르면 바로 끝나는 기다림.</summary>
        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime) yield return null;
        }
    }
}
