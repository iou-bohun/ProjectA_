using UnityEngine.SceneManagement;

namespace MakeItPop
{
    /// <summary>
    /// 씬 이동을 한곳에 모은다. 단계가 추가되면 여기에 씬 이름과 이동 함수를 더하면 된다.
    /// 씬은 Build Profiles의 씬 목록에 들어 있어야 한다.
    /// </summary>
    public static class SceneFlow
    {
        public const string Lobby = "MIP_Lobby";         // 의뢰 선택, 대기와 강화
        public const string Interview = "MIP_Interview"; // 단서 수집
        public const string Workshop = "MIP_Workshop";   // 격자 작업대
        public const string Result = "MIP_Result";       // 게시판과 채점

        public static void GoToLobby() => SceneManager.LoadScene(Lobby);
        public static void GoToInterview() => SceneManager.LoadScene(Interview);
        public static void GoToWorkshop() => SceneManager.LoadScene(Workshop);
        public static void GoToResult() => SceneManager.LoadScene(Result);
    }
}
