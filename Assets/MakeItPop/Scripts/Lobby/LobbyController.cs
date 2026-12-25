using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>대기실. 의뢰를 골라 수락하고, 번 돈으로 오브젝트를 강화한다.</summary>
    public class LobbyController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private TextButton buttonPrefab;

        [Header("상단")]
        [SerializeField] private Text statusText;

        [Header("의뢰")]
        [SerializeField] private Transform commissionList;
        [SerializeField] private Text commissionDetail;
        [SerializeField] private TextButton acceptButton;

        [Header("강화")]
        [SerializeField] private Transform upgradeList;
        [SerializeField] private Text upgradeMessage;

        private readonly List<TextButton> commissionButtons = new List<TextButton>();
        private readonly List<TextButton> upgradeButtons = new List<TextButton>();
        private GameSession session;
        private CommissionData selected;

        private void Start()
        {
            session = GameSession.Get(config);

            foreach (CommissionData commission in config.commissions)
            {
                TextButton button = Instantiate(buttonPrefab, commissionList);
                button.Setup("", () => Select(commission));
                commissionButtons.Add(button);
            }
            foreach (UpgradeData upgrade in config.upgrades)
            {
                TextButton button = Instantiate(buttonPrefab, upgradeList);
                button.Setup("", () => Buy(upgrade));
                upgradeButtons.Add(button);
            }

            acceptButton.Setup("의뢰 수락", Accept);
            upgradeMessage.text = "강화하면 채점 오차범위가 넓어집니다.";
            Select(FindNextCommission());
        }

        /// <summary>아직 제출하지 않은 의뢰 중 첫 번째. 모두 했다면 마지막 의뢰.</summary>
        private CommissionData FindNextCommission()
        {
            foreach (CommissionData commission in config.commissions)
                if (session.IsUnlocked(commission) && session.BestSatisfied(commission) < 0) return commission;
            return config.commissions[config.commissions.Count - 1];
        }

        private void Select(CommissionData commission)
        {
            selected = commission;
            Refresh();
        }

        private void Accept()
        {
            if (session.Accept(selected)) SceneFlow.GoToInterview();
        }

        private void Buy(UpgradeData upgrade)
        {
            upgradeMessage.text = session.Buy(upgrade)
                ? $"{upgrade.displayName} 강화 완료!"
                : "돈이 부족합니다.";
            Refresh();
        }

        private void Refresh()
        {
            statusText.text = $"돈 {session.Money}     평판 {session.Reputation}";
            RefreshCommissions();
            RefreshUpgrades();
        }

        private void RefreshCommissions()
        {
            for (int i = 0; i < commissionButtons.Count; i++)
            {
                CommissionData c = config.commissions[i];
                bool unlocked = session.IsUnlocked(c);
                int best = session.BestSatisfied(c);
                string state = !unlocked ? $"잠김 (평판 {c.requiredReputation} 필요)"
                    : best < 0 ? "새 의뢰"
                    : $"최고 기록 {best}/{c.conditions.Count}";
                commissionButtons[i].Label = $"{i + 1}. {config.GetText(c.clientNameKey)}\n{state}";
                commissionButtons[i].Interactable = unlocked;
            }

            bool canAccept = session.IsUnlocked(selected);
            bool retry = session.BestSatisfied(selected) >= 0;
            commissionDetail.text = canAccept
                ? $"{selected.clientJob} {config.GetText(selected.clientNameKey)}\n\n“{config.GetText(selected.requestKey)}”\n\n" +
                  $"보수 최대 {selected.fullMoney}   평판 최대 {selected.fullReputation}\n" +
                  $"작업 마감 {selected.deadlineSeconds / 60f:0.#}분" +
                  (retry ? "\n\n재도전 보수는 이전 최고 기록보다 나아진 만큼만 받습니다." : "")
                : $"평판 {selected.requiredReputation}이 되면 열리는 의뢰입니다.\n\n앞선 의뢰에 다시 도전해 평판을 올려 보세요.";
            acceptButton.Label = retry ? "다시 도전" : "의뢰 수락";
            acceptButton.Interactable = canAccept;
        }

        private void RefreshUpgrades()
        {
            for (int i = 0; i < upgradeButtons.Count; i++)
            {
                UpgradeData u = config.upgrades[i];
                bool max = session.UpgradeLevel(u) >= u.maxLevel;
                upgradeButtons[i].Label = $"{u.displayName}  {(max ? "강화 완료" : $"비용 {u.cost}")}\n{u.description}";
                upgradeButtons[i].Interactable = session.CanBuy(u);
            }
        }
    }
}
