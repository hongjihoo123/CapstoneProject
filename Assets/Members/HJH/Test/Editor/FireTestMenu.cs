using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement.Editor
{
    public static class FireTestMenu
    {
        private const string ScenePath = "Assets/Members/HJH/Test/Scenes/Fire_Test.unity";

        [MenuItem("HJH/TEST/불 원소 테스트 씬 열기")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[FireTest] Fire_Test 씬을 열었습니다. 플레이하면 불 원소 테스트가 시작됩니다.");
        }

        [MenuItem("HJH/TEST/불 원소 테스트 바로 플레이")]
        public static void OpenAndPlay()
        {
            Open();
            if (SceneNameIsFireTest())
                EditorApplication.EnterPlaymode();
        }

        private static bool SceneNameIsFireTest() =>
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ScenePath;
    }
}
