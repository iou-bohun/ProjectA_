using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>쓰고 있는 도구로 바뀌는 커서. 색 팝업에서는 붓, 레이어를 끄는 동안에는 손이 된다.</summary>
    public class ToolCursor : MonoBehaviour
    {
        [SerializeField] private HoverPopup colorPopup;
        [SerializeField] private GameObject brush;
        [Tooltip("고른 색이 묻는 붓끝(_tint)")]
        [SerializeField] private Image brushTip;
        [SerializeField] private GameObject hand;

        public bool DraggingLayer { get; set; }

        public void SetBrushColor(Color color) => brushTip.color = color;

        private void LateUpdate()
        {
            bool showHand = DraggingLayer;
            bool showBrush = !showHand && colorPopup.IsOpen;
            hand.SetActive(showHand);
            brush.SetActive(showBrush);
            Cursor.visible = !showHand && !showBrush;
            if (Cursor.visible || Pointer.current == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform.parent, Pointer.current.position.ReadValue(), null, out Vector2 local);
            transform.localPosition = local;
        }

        private void OnDisable() => Cursor.visible = true;
    }
}
