using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MakeItPop
{
    /// <summary>장소 위에서 돋보기로 바뀌는 커서. 조사할 수 있는 곳에서는 주황색으로 커진다.</summary>
    public class LensCursor : MonoBehaviour
    {
        [SerializeField] private GameObject normal;
        [SerializeField] private GameObject hit;
        [Tooltip("돋보기 크기. 1이면 원래 그림 크기")]
        [SerializeField, Range(0.3f, 1.5f)] private float size = 0.7f;

        private readonly List<RaycastResult> results = new List<RaycastResult>();
        private PointerEventData pointerData;

        private void LateUpdate()
        {
            // 터치에는 커서가 없다. 버튼이나 대화창 위에서는 원래 커서를 쓴다.
            Pointer pointer = Pointer.current;
            bool canShow = pointer != null && !(pointer is Touchscreen) && EventSystem.current != null;
            if (canShow) canShow = new Rect(1, 1, Screen.width - 2, Screen.height - 2).Contains(pointer.position.ReadValue());
            GameObject target = canShow ? TopObjectAt(pointer.position.ReadValue()) : null;
            bool overShop = target != null && target.GetComponentInParent<InterviewShop>() != null;
            bool overSpot = overShop && target.GetComponentInParent<InterviewHotspot>() != null;

            normal.SetActive(overShop && !overSpot);
            hit.SetActive(overSpot);
            Cursor.visible = !overShop;
            if (!overShop) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform.parent, pointer.position.ReadValue(), null, out Vector2 local);
            transform.localPosition = local;
            transform.localScale = Vector3.one * size * (overSpot ? 1.2f : 1f);
        }

        private GameObject TopObjectAt(Vector2 screenPosition)
        {
            pointerData ??= new PointerEventData(EventSystem.current);
            pointerData.position = screenPosition;
            EventSystem.current.RaycastAll(pointerData, results);
            return results.Count > 0 ? results[0].gameObject : null;
        }

        private void OnDisable() => Cursor.visible = true;
    }
}
