using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 작업 중 클라이언트의 표정과 짧은 반응. 편집을 잠시 멈추면 직전과 비교해
    /// 새로 만족한 조건이나 깨진 조건에 대해 한마디 한다.
    /// </summary>
    public class ClientReaction : MonoBehaviour
    {
        [SerializeField] private Image portrait;
        [SerializeField] private Text faceText;
        [SerializeField] private Text speechText;

        private GameSession session;
        private PosterDesign design;
        private List<ConditionResult> previous;
        private float waitTime = -1f;

        public void Begin(GameSession newSession, PosterDesign newDesign)
        {
            session = newSession;
            design = newDesign;
            portrait.color = session.CurrentCommission.clientColor;
            previous = Evaluate();
            Show("・_・", "작업을 지켜보고 있다.");
        }

        /// <summary>벽보가 바뀔 때마다 부른다. 연속으로 편집하는 동안에는 반응을 미룬다.</summary>
        public void NotifyChanged() => waitTime = session.Config.reactionDelay;

        private void Update()
        {
            if (waitTime < 0f) return;
            waitTime -= Time.deltaTime;
            if (waitTime < 0f) React();
        }

        private void React()
        {
            List<ConditionResult> now = Evaluate();
            ConditionResult broken = null;
            ConditionResult solved = null;
            for (int i = 0; i < now.Count; i++)
            {
                if (now[i].satisfied == previous[i].satisfied) continue;
                if (now[i].satisfied) solved ??= now[i];
                else broken ??= now[i];
            }
            previous = now;

            // 나빠진 점을 먼저 말한다.
            if (broken != null) Show(">_<", broken.condition.badReaction);
            else if (solved != null) Show("^_^", solved.condition.goodReaction);
            else Show("・_・", "흠…");
        }

        private List<ConditionResult> Evaluate() =>
            DesignEvaluator.Evaluate(design, session.CurrentCommission, session.Config, session.CurrentTolerance());

        private void Show(string face, string speech)
        {
            faceText.text = face;
            speechText.text = speech;
        }
    }
}
