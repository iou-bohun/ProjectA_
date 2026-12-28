using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>누른 곳에서 종잇조각이 튄다.</summary>
    public class PaperBurst : MonoBehaviour
    {
        [Tooltip("흰색 종잇조각. 아래 색을 차례로 넣는다")]
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color[] colors;

        /// <summary>화면 위치에서 count개의 조각이 distance만큼 퍼진다.</summary>
        public void Play(Vector2 screenPosition, int count, float distance)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform, screenPosition, null, out Vector2 center);
            for (int i = 0; i < count; i++) StartCoroutine(Fly(center, colors[i % colors.Length], distance));
        }

        private IEnumerator Fly(Vector2 center, Color color, float distance)
        {
            var bit = new GameObject("Bit", typeof(RectTransform)).AddComponent<Image>();
            bit.rectTransform.SetParent(transform, false);
            bit.rectTransform.sizeDelta = new Vector2(32f, 26f);
            bit.sprite = sprite;
            bit.raycastTarget = false;

            float reach = distance * Random.Range(0.4f, 1f);
            Vector2 direction = Quaternion.Euler(0, 0, Random.Range(0f, 360f)) * Vector2.right * reach;
            Vector2 top = direction + Vector2.up * distance * 0.3f;
            Vector2 end = direction * 1.1f + Vector2.down * distance * 0.5f;

            yield return Ease.Play(distance > 150f ? 1.3f : 0.55f, t =>
            {
                float rise = Mathf.Clamp01(t / 0.6f), fall = Mathf.Clamp01((t - 0.6f) / 0.4f);
                Vector2 offset = t < 0.6f ? Vector2.Lerp(Vector2.zero, top, Ease.OutCubic(rise)) : Vector2.Lerp(top, end, fall * fall);
                bit.rectTransform.anchoredPosition = center + offset;
                bit.rectTransform.localRotation = Quaternion.Euler(0, 0, reach * 4f * t);
                bit.rectTransform.localScale = Vector3.one * (t < 0.6f ? Mathf.Lerp(0.3f, 1f, rise) : Mathf.Lerp(1f, 0.6f, fall));
                color.a = 1f - fall;
                bit.color = color;
            });
            Destroy(bit.gameObject);
        }
    }
}
