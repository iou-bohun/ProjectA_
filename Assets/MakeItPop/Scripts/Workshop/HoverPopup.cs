using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>
    /// 화면 가장자리의 도구 하나. 마우스를 올리거나 누르면 팝업이 열린다.
    /// 팝업이 이 오브젝트의 자식이라 팝업 위에 있는 동안에도 열려 있다.
    /// </summary>
    public class HoverPopup : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private PopupGroup group;
        [SerializeField] private RectTransform pile;
        [SerializeField] private RectTransform panel;

        [Header("열렸을 때의 이름표")]
        [SerializeField] private Image labelImage;
        [SerializeField] private Text labelText;
        [SerializeField] private Sprite openLabelSprite;
        [SerializeField] private Color openLabelColor = Color.black;

        [Header("움직임")]
        [Tooltip("마우스가 벗어난 뒤 닫힐 때까지의 시간(초). 도구에서 팝업으로 건너갈 여유")]
        [SerializeField] private float closeDelay = 0.25f;
        [SerializeField] private float openSeconds = 0.12f;
        [Tooltip("열렸을 때 도구가 화면 안쪽으로 밀려 나오는 거리")]
        [SerializeField] private Vector2 pileOffset = new Vector2(14f, 0f);

        private Sprite closedLabelSprite;
        private Color closedLabelColor;
        private Vector2 pileHome;
        private bool pointerInside;
        private float outsideTime;
        private float openAmount;

        public bool IsOpen { get; private set; }

        /// <summary>끌기처럼 마우스가 벗어나도 닫히면 안 되는 동안 켜 둔다.</summary>
        public bool KeepOpen { get; set; }

        private void Awake()
        {
            closedLabelSprite = labelImage.sprite;
            closedLabelColor = labelText.color;
            pileHome = pile.anchoredPosition;
            panel.gameObject.SetActive(false);
        }

        public void SetPanelHeight(float height) => panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            // 벽보의 항목을 끌고 지나갈 때는 열지 않는다.
            if (eventData.pointerDrag == null) Open();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            outsideTime = 0f;
        }

        public void OnPointerClick(PointerEventData eventData) => Open();

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            outsideTime = 0f;
            group.Open(this);
            panel.gameObject.SetActive(true);
            labelImage.sprite = openLabelSprite;
            labelText.color = openLabelColor;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            KeepOpen = false;
            labelImage.sprite = closedLabelSprite;
            labelText.color = closedLabelColor;
            panel.gameObject.SetActive(false);
            group.NotifyClosed(this);
        }

        private void Update()
        {
            if (IsOpen && !pointerInside && !KeepOpen)
            {
                outsideTime += Time.unscaledDeltaTime;
                if (outsideTime > closeDelay) Close();
            }

            float target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(openAmount, target)) return;
            openAmount = Mathf.MoveTowards(openAmount, target, Time.unscaledDeltaTime / openSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, openAmount);
            panel.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, eased);
            pile.anchoredPosition = pileHome + pileOffset * eased;
        }
    }
}
