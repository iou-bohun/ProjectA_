using UnityEngine;

namespace MakeItPop
{
    /// <summary>강화가 넓혀 주는 채점 오차의 종류.</summary>
    public enum UpgradeEffect
    {
        ColorCount, // 색 개수 "이상" 조건
        SizeRatio,  // 크기와 빈칸 비율 조건
        Position    // 위치와 대칭 조건 (칸)
    }

    /// <summary>대기 시간에 돈으로 강화하는 오브젝트.</summary>
    [CreateAssetMenu(menuName = "Make It Pop/강화", fileName = "Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public UpgradeEffect effect;
        public int cost = 80;
        public int maxLevel = 1;
        [Tooltip("한 단계마다 넓어지는 오차. 색 1 = 1개, 비율 0.05 = 5%, 위치 1 = 1칸")]
        public float amountPerLevel = 1f;
    }
}
