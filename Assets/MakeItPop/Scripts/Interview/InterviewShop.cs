using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MakeItPop
{
    /// <summary>조사하는 장소. 어디를 눌렀는지 알려 주고, 불꽃과 아기 용을 조금씩 움직인다.</summary>
    public class InterviewShop : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("장소 안에 작게 서 있는 인물. 이 인물과 대화하는 동안에는 숨긴다")]
        [SerializeField] private GameObject owner;
        [SerializeField] private string ownerPersonId;
        [Tooltip("일렁이는 그림. 비워 둘 수 있다")]
        [SerializeField] private RectTransform flame;
        [Tooltip("숨 쉬는 그림. 비워 둘 수 있다")]
        [SerializeField] private RectTransform sleeper;

        /// <summary>누른 곳과 화면 위치. 빈 곳이면 조사할 곳은 null이다.</summary>
        public event Action<InterviewHotspot, Vector2> Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            GameObject target = eventData.pointerCurrentRaycast.gameObject;
            Clicked?.Invoke(target == null ? null : target.GetComponentInParent<InterviewHotspot>(), eventData.position);
        }

        /// <summary>대화 상대가 장소의 인물이면 숨긴다. 대화가 끝나면 null을 넣어 다시 보이게 한다.</summary>
        public void HideIfTalking(string personId)
        {
            if (owner != null) owner.SetActive(personId != ownerPersonId);
        }

        public void ShowHints(bool show)
        {
            foreach (InterviewHotspot spot in GetComponentsInChildren<InterviewHotspot>(true)) spot.ShowHint(show);
        }

        private void Update()
        {
            if (flame != null)
            {
                float wave = Mathf.Sin(Time.time * 5.5f);
                flame.localScale = new Vector3(1f + wave * 0.015f, 1f - wave * 0.05f, 1f);
                flame.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3.7f) * 1.5f);
            }
            if (sleeper != null)
            {
                float breath = 0.5f - 0.5f * Mathf.Cos(Time.time * 1.1f);
                sleeper.localScale = new Vector3(1f + breath * 0.015f, 1f + breath * 0.05f, 1f);
            }
        }
    }
}
