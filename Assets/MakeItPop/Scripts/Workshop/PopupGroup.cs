using UnityEngine;

namespace MakeItPop
{
    /// <summary>도구 팝업들의 부모. 한 번에 하나만 열리게 하고, 열린 팝업을 다른 도구보다 앞에 그린다.</summary>
    public class PopupGroup : MonoBehaviour
    {
        public HoverPopup Current { get; private set; }

        public void Open(HoverPopup popup)
        {
            if (Current == popup) return;
            if (Current != null) Current.Close();
            Current = popup;
            popup.transform.SetAsLastSibling();
        }

        public void NotifyClosed(HoverPopup popup)
        {
            if (Current == popup) Current = null;
        }
    }
}
