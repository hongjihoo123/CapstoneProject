using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH.TEST.FireElement
{
    public static class FireTestRoute
    {
        public const string Key = "HJH.FireTest.FromPick";
        private const string FireTestPath = "Assets/Members/HJH/Test/Scenes/Fire_Test.unity";

        public static bool CameFromPick { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            CameFromPick = false;
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool(Key, false))
                return;
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
#endif
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
#if UNITY_EDITOR
            if (scene.name is "MainMenu" or "CharacterPick" || mode != LoadSceneMode.Single)
                return;
            SceneManager.sceneLoaded -= OnLoaded;
            CameFromPick = true;
            if (scene.name == FireTestBoot.SceneName)
                return;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(FireTestPath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }
    }
}
