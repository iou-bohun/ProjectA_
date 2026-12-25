using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>바뀌지 않는 화면 글자를 문구 표에서 불러온다.</summary>
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [Tooltip("문구 key (Data/strings.csv)")]
        [SerializeField] private string key;

        private void Start()
        {
            string text = config.GetText(key);
            if (TryGetComponent(out PaperLabel paper)) paper.SetText(text);
            else GetComponent<Text>().text = text;
        }
    }
}
