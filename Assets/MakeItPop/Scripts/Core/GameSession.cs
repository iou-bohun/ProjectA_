using System.Collections.Generic;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>제출한 의뢰의 최종 결과. 결과 화면은 이 내용을 보여 주기만 한다.</summary>
    public class CommissionResult
    {
        public CommissionData commission;
        public PosterDesign design;
        public List<ConditionResult> conditions;
        public int satisfiedCount;
        public int usedChecks;
        public bool byDeadline;       // 마감으로 자동 제출되었는지
        public int moneyScore;        // 이번 작업의 보수 (재도전 차감 전)
        public int moneyEarned;       // 실제로 받은 돈
        public int reputationEarned;  // 실제로 받은 평판

        public float SatisfiedRate =>
            conditions.Count == 0 ? 0f : (float)satisfiedCount / conditions.Count;
    }

    /// <summary>
    /// 씬이 바뀌어도 유지되는 진행 상황(돈, 평판, 강화, 단서, 현재 의뢰).
    /// 저장 기능은 없으므로 Play를 멈추면 처음부터 시작한다.
    /// </summary>
    public class GameSession
    {
        private static GameSession current;

        private readonly Dictionary<string, int> upgradeLevels = new Dictionary<string, int>();
        private readonly Dictionary<string, HashSet<int>> foundClues = new Dictionary<string, HashSet<int>>();
        private readonly Dictionary<string, int> bestMoney = new Dictionary<string, int>();
        private readonly Dictionary<string, int> bestReputation = new Dictionary<string, int>();
        private readonly Dictionary<string, int> bestSatisfied = new Dictionary<string, int>();

        public GameConfig Config { get; }
        public int Money { get; private set; }
        public int Reputation { get; private set; }
        public CommissionData CurrentCommission { get; private set; }
        public CommissionResult LastResult { get; private set; }

        private GameSession(GameConfig config)
        {
            Config = config;
            Money = config.startMoney;
            Reputation = config.startReputation;
            // 씬 하나만 따로 실행해도 확인할 수 있도록 첫 의뢰를 기본값으로 둔다.
            if (config.commissions.Count > 0) CurrentCommission = config.commissions[0];
        }

        public static GameSession Get(GameConfig config)
        {
            if (current == null) current = new GameSession(config);
            return current;
        }

        // 이 프로젝트는 Play를 눌러도 static 값이 초기화되지 않는 설정이라 직접 비워 준다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSession() => current = null;

        // ---------- 의뢰 ----------

        public bool IsUnlocked(CommissionData commission) => Reputation >= commission.requiredReputation;

        public bool Accept(CommissionData commission)
        {
            if (!IsUnlocked(commission)) return false;
            CurrentCommission = commission;
            LastResult = null;
            return true;
        }

        /// <summary>지금까지의 최고 기록(만족한 조건 수). 제출한 적이 없으면 -1.</summary>
        public int BestSatisfied(CommissionData commission) =>
            bestSatisfied.TryGetValue(commission.id, out int best) ? best : -1;

        // ---------- 단서 ----------

        /// <summary>단서를 수첩에 적는다. 이미 찾은 단서면 false.</summary>
        public bool FindClue(int entryIndex)
        {
            if (!CurrentCommission.interviewEntries[entryIndex].HasClue) return false;
            return CluesOf(CurrentCommission).Add(entryIndex);
        }

        public bool IsClueFound(int entryIndex) => CluesOf(CurrentCommission).Contains(entryIndex);

        public int FoundClueCount => CluesOf(CurrentCommission).Count;

        /// <summary>수첩에 보여 줄 글. 해석 없이 사실만 적는다.</summary>
        public string BuildNotebookText()
        {
            var lines = new List<string>();
            for (int i = 0; i < CurrentCommission.interviewEntries.Count; i++)
                if (IsClueFound(i)) lines.Add("· " + Config.GetText(CurrentCommission.interviewEntries[i].clueKey));
            return lines.Count == 0 ? "아직 적은 단서가 없다." : string.Join("\n", lines);
        }

        private HashSet<int> CluesOf(CommissionData commission)
        {
            if (!foundClues.TryGetValue(commission.id, out HashSet<int> clues))
                foundClues[commission.id] = clues = new HashSet<int>();
            return clues;
        }

        // ---------- 제출과 보상 ----------

        /// <summary>벽보를 채점하고 보상을 준다. 재도전이면 이전 최고 기록보다 나아진 만큼만 준다.</summary>
        public CommissionResult Submit(PosterDesign design, int usedChecks, bool byDeadline)
        {
            CommissionData commission = CurrentCommission;
            var result = new CommissionResult
            {
                commission = commission,
                design = design,
                usedChecks = usedChecks,
                byDeadline = byDeadline,
                conditions = DesignEvaluator.Evaluate(design, commission, Config, CurrentTolerance())
            };
            result.satisfiedCount = DesignEvaluator.CountSatisfied(result.conditions);
            result.moneyScore = RewardCalculator.Money(commission, result.satisfiedCount, usedChecks, Config);

            result.moneyEarned = TakeImprovement(bestMoney, commission.id, result.moneyScore);
            result.reputationEarned = TakeImprovement(
                bestReputation, commission.id, RewardCalculator.Reputation(commission, result.satisfiedCount));
            bestSatisfied[commission.id] = Mathf.Max(BestSatisfied(commission), result.satisfiedCount);

            Money += result.moneyEarned;
            Reputation += result.reputationEarned;
            LastResult = result;
            return result;
        }

        private static int TakeImprovement(Dictionary<string, int> best, string id, int value)
        {
            best.TryGetValue(id, out int previous);
            if (value <= previous) return 0;
            best[id] = value;
            return value - previous;
        }

        // ---------- 강화 ----------

        public int UpgradeLevel(UpgradeData upgrade) =>
            upgradeLevels.TryGetValue(upgrade.id, out int level) ? level : 0;

        public bool CanBuy(UpgradeData upgrade) =>
            UpgradeLevel(upgrade) < upgrade.maxLevel && Money >= upgrade.cost;

        public bool Buy(UpgradeData upgrade)
        {
            if (!CanBuy(upgrade)) return false;
            Money -= upgrade.cost;
            upgradeLevels[upgrade.id] = UpgradeLevel(upgrade) + 1;
            return true;
        }

        /// <summary>지금까지의 강화를 모두 합친 채점 오차.</summary>
        public ScoringTolerance CurrentTolerance()
        {
            var tolerance = new ScoringTolerance();
            foreach (UpgradeData upgrade in Config.upgrades)
            {
                float amount = UpgradeLevel(upgrade) * upgrade.amountPerLevel;
                switch (upgrade.effect)
                {
                    case UpgradeEffect.ColorCount: tolerance.colorCount += Mathf.RoundToInt(amount); break;
                    case UpgradeEffect.SizeRatio: tolerance.ratio += amount; break;
                    case UpgradeEffect.Position: tolerance.position += Mathf.RoundToInt(amount); break;
                }
            }
            return tolerance;
        }
    }
}
