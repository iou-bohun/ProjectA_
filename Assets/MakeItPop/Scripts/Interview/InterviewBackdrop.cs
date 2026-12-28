using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 대화하는 동안 장소를 어둡고 흐리게 보여 준다. 대화를 시작할 때의 화면 한 장을
    /// 작게 줄였다가 늘려서 흐리게 만들기 때문에 그동안 장소의 움직임은 멈춰 보인다.
    /// </summary>
    public class InterviewBackdrop : MonoBehaviour
    {
        [SerializeField] private RawImage image;
        [SerializeField] private float brightness = 0.62f;

        private RenderTexture blurred;
        private float age;

        public void Show(Camera source)
        {
            Release();
            int width = source.pixelWidth, height = source.pixelHeight;
            RenderTexture full = RenderTexture.GetTemporary(width, height, 24);
            RenderTexture previous = source.targetTexture;
            source.targetTexture = full;
            Canvas.ForceUpdateCanvases();
            source.Render();
            source.targetTexture = previous;

            RenderTexture half = Shrink(full, width / 2, height / 2);
            RenderTexture quarter = Shrink(half, width / 4, height / 4);
            RenderTexture eighth = Shrink(quarter, width / 8, height / 8);
            blurred = new RenderTexture(width / 4, height / 4, 0) { filterMode = FilterMode.Bilinear };
            Graphics.Blit(eighth, blurred);
            RenderTexture.active = null; // 방금 그린 그림을 나중에 지울 수 있게 놓아준다
            foreach (RenderTexture temporary in new[] { full, half, quarter, eighth }) RenderTexture.ReleaseTemporary(temporary);

            image.texture = blurred;
            age = 0f;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            Release();
        }

        private static RenderTexture Shrink(RenderTexture source, int width, int height)
        {
            RenderTexture result = RenderTexture.GetTemporary(Mathf.Max(1, width), Mathf.Max(1, height), 0);
            result.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, result);
            return result;
        }

        private void Update()
        {
            age = Mathf.Min(1f, age + Time.deltaTime / 0.35f);
            Refresh();
        }

        private void Refresh()
        {
            float shade = Mathf.Lerp(1f, brightness, age);
            image.color = new Color(shade, shade, shade, 1f);
            image.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.03f, Ease.OutCubic(age));
        }

        private void Release()
        {
            if (blurred == null) return;
            image.texture = null;
            blurred.Release();
            Destroy(blurred);
            blurred = null;
        }

        private void OnDestroy() => Release();
    }
}
