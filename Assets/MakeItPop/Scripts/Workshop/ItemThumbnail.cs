using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>작은 견본 그림. 그림은 두 장을 겹쳐 색을 넣고, 문구는 글씨체 견본 글자로 보여 준다.</summary>
    public class ItemThumbnail : MonoBehaviour
    {
        [SerializeField] private Image tintImage;
        [SerializeField] private Image detailImage;
        [SerializeField] private Text glyph;

        public void ShowPicture(Sprite tint, Sprite detail, Color color)
        {
            tintImage.enabled = true;
            tintImage.sprite = tint; // 비어 있으면 임시 사각형
            tintImage.color = color;
            detailImage.enabled = detail != null;
            detailImage.sprite = detail;
            if (glyph != null) glyph.enabled = false;
        }

        public void ShowGlyph(string sample, FontOption font, Color color)
        {
            tintImage.enabled = false;
            detailImage.enabled = false;
            glyph.enabled = true;
            glyph.text = sample;
            glyph.font = font.font;
            glyph.fontStyle = font.style;
            glyph.color = color;
        }
    }
}
