using UnityEngine;

namespace MakeItPop
{
    /// <summary>채점 결과를 보수와 평판으로 바꾼다.</summary>
    public static class RewardCalculator
    {
        /// <summary>무료 횟수를 뺀 유료 중간 채점 횟수만큼 보수가 줄어든다. 0보다 작아지지는 않는다.</summary>
        public static float PenaltyMultiplier(int usedChecks, GameConfig config)
        {
            int paidChecks = Mathf.Max(0, usedChecks - config.freeCheckCount);
            return Mathf.Max(0f, 1f - paidChecks * config.checkPenalty);
        }

        public static int Money(CommissionData commission, int satisfied, int usedChecks, GameConfig config)
        {
            if (commission.conditions.Count == 0) return 0;
            float rate = (float)satisfied / commission.conditions.Count;
            return Mathf.RoundToInt(commission.fullMoney * rate * PenaltyMultiplier(usedChecks, config));
        }

        /// <summary>하나라도 맞히면 진행에 필요한 평판을 보장하고, 많이 맞힐수록 더 준다.</summary>
        public static int Reputation(CommissionData commission, int satisfied)
        {
            if (satisfied <= 0 || commission.conditions.Count == 0) return 0;
            float rate = (float)satisfied / commission.conditions.Count;
            int bonus = commission.fullReputation - commission.guaranteedReputation;
            return commission.guaranteedReputation + Mathf.FloorToInt(bonus * rate);
        }
    }
}
