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
        [SerializeField] private PaperLabel nameLabel;
        [SerializeField] private Text speechText;

        [Header("그림이 있는 클라이언트")]
        [SerializeField] private Image body;
        [SerializeField] private Image face;

        [Header("그림이 없을 때의 임시 표시")]
        [SerializeField] private Image placeholder;
        [SerializeField] private Text placeholderFace;

        private GameSession session;
        private PosterDesign design;
        private List<ConditionResult> previous;
        private float waitTime = -1f;

        public void Begin(GameSession newSession, PosterDesign newDesign)
        {
            session = newSession;
            design = newDesign;
            CommissionData commission = session.CurrentCommission;

            bool hasArt = commission.bodySprite != null;
            body.gameObject.SetActive(hasArt);
            face.gameObject.SetActive(hasArt);
            placeholder.gameObject.SetActive(!hasArt);
            body.sprite = commission.bodySprite;
            placeholder.color = commission.clientColor;

            nameLabel.SetText(session.Config.GetText(commission.clientNameKey));
            previous = Evaluate();
            Show(ClientMood.Neutral, commission.requestKey);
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
            if (broken != null) Show(ClientMood.Upset, broken.condition.badReactionKey);
            else if (solved != null)
            {
                bool all = DesignEvaluator.CountSatisfied(now) == now.Count;
                Show(all ? ClientMood.Delighted : ClientMood.Happy, solved.condition.goodReactionKey);
            }
            else Show(ClientMood.Worried, session.CurrentCommission.idleReactionKey);
        }

        private List<ConditionResult> Evaluate() =>
            DesignEvaluator.Evaluate(design, session.CurrentCommission, session.Config, session.CurrentTolerance());

        private void Show(ClientMood mood, string speechKey)
        {
            speechText.text = session.Config.GetText(speechKey);
            placeholderFace.text = PlaceholderFace(mood);

            ClientFace art = session.CurrentCommission.faces.Find(f => f.mood == mood);
            if (art == null) return;
            face.sprite = art.sprite;
            face.SetNativeSize();
            face.rectTransform.anchoredPosition = art.position;
        }

        private static string PlaceholderFace(ClientMood mood)
        {
            switch (mood)
            {
                case ClientMood.Happy: return "^_^";
                case ClientMood.Delighted: return "^o^";
                case ClientMood.Upset: return ">_<";
                case ClientMood.Worried: return "-_-";
                default: return "・_・";
            }
        }
    }
}
