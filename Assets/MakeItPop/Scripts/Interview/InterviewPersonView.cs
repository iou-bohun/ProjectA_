using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MakeItPop
{
    /// <summary>대화창 옆의 인물. 표정을 바꾸고, 말할 때 들썩이고, 듣는 동안 어두워진다.</summary>
    public class InterviewPersonView : MonoBehaviour
    {
        [Serializable]
        public class FaceView
        {
            public InterviewFace face;
            public GameObject image;
            [Tooltip("이 표정에서는 팔을 숨긴다")]
            public bool hideArm;
        }

        private const float SlideDistance = 700f;
        private static readonly Color QuietColor = new Color(0.72f, 0.72f, 0.72f);

        [Tooltip("표정 그림들. 없는 표정을 부르면 맨 위의 표정이 나온다")]
        public List<FaceView> faces = new List<FaceView>();
        [Tooltip("표정에 따라 숨길 수 있는 팔. 비워 둘 수 있다")]
        public GameObject arm;

        private Image[] images;
        private float slide;     // 1이면 화면 밖, 0이면 제자리
        private float side;      // 왼쪽 인물은 -1, 오른쪽 인물은 1
        private float quietness; // 0이면 밝음, 1이면 어두움
        private bool quiet;
        private bool talking;

        /// <summary>화면 밖에서 미끄러져 들어온다.</summary>
        public void Enter(bool fromLeft)
        {
            side = fromLeft ? -1f : 1f;
            slide = 1f;
            quietness = 0f;
            Refresh();
        }

        public void SetFace(InterviewFace face)
        {
            FaceView shown = faces.Find(f => f.face == face) ?? faces[0];
            foreach (FaceView view in faces) view.image.SetActive(view == shown);
            if (arm != null) arm.SetActive(!shown.hideArm);
        }

        public void SetState(bool isQuiet, bool isTalking)
        {
            quiet = isQuiet;
            talking = isTalking;
        }

        private void Update()
        {
            slide = Mathf.MoveTowards(slide, 0f, Time.deltaTime / 0.4f);
            quietness = Mathf.MoveTowards(quietness, quiet ? 1f : 0f, Time.deltaTime / 0.25f);
            Refresh();
        }

        private void Refresh()
        {
            float bob = talking ? Mathf.Abs(Mathf.Sin(Time.time * 9.8f)) * 6f : 0f;
            ((RectTransform)transform).anchoredPosition =
                new Vector2(side * SlideDistance * slide * slide * slide, bob - 16f * quietness);

            images ??= GetComponentsInChildren<Image>(true);
            Color color = Color.Lerp(Color.white, QuietColor, quietness);
            foreach (Image image in images) image.color = color;
        }
    }
}
