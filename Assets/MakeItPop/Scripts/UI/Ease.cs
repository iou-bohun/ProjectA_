using System;
using System.Collections;
using UnityEngine;

namespace MakeItPop
{
    /// <summary>화면 연출에 쓰는 간단한 움직임.</summary>
    public static class Ease
    {
        /// <summary>목표를 살짝 지나쳤다가 돌아온다.</summary>
        public static float OutBack(float t)
        {
            const float overshoot = 1.7f;
            t -= 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        /// <summary>정해진 시간 동안 0에서 1까지의 값을 매 프레임 넘겨준다. StartCoroutine으로 실행한다.</summary>
        public static IEnumerator Play(float seconds, Action<float> step)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                step(time / seconds);
                yield return null;
            }
            step(1f);
        }
    }
}
