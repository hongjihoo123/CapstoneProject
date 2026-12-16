using System.Linq;
using System.Reflection;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH.TEST.KnightTree
{
    public static class KnightTreeRoute
    {
        public const string Key = "HJH.KnightTest.FromPick";
        public const string ScenePath = "Assets/Members/HJH/Test/Scenes/KnightTree_Test.unity";
        public const string DataDir = "Assets/Members/HJH/Test/KnightTree/Data";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static bool CameFromPick { get; private set; }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            CameFromPick = false;
            SceneManager.sceneLoaded -= OnLoaded;
            if (UnityEditor.SessionState.GetBool(Key, false))
            {
                SceneManager.sceneLoaded += OnLoaded;
                if (SceneManager.GetActiveScene().name == "CharacterPick")
                    SetUpPick();
            }
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || scene.name == "MainMenu")
                return;
            if (scene.name == "CharacterPick")
            {
                SetUpPick();
                return;
            }

            SceneManager.sceneLoaded -= OnLoaded;
            CameFromPick = true;
            if (scene.name != System.IO.Path.GetFileNameWithoutExtension(ScenePath))
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        }

        private static void SetUpPick()
        {
            var pick = Object.FindFirstObjectByType<CharacterPickScreen>();
            var knightTree = UnityEditor.AssetDatabase.LoadAssetAtPath<EnchantTree>(DataDir + "/EnchantTree_KnightTest.asset");
            var elementTree = UnityEditor.AssetDatabase.LoadAssetAtPath<EnchantTree>(DataDir + "/EnchantTree_ElementTest.asset");
            if (pick == null || knightTree == null || elementTree == null)
            {
                Debug.LogError("[KnightTree] 픽창 또는 테스트 트리를 찾지 못했습니다. 'HJH/TEST/기사 트리 테스트 씬 만들기'를 먼저 실행하세요.");
                return;
            }

            FieldInfo trees = typeof(CharacterPickScreen).GetField("skillTrees", Any);
            var current = (EnchantTree[])trees.GetValue(pick);
            trees.SetValue(pick, new[] { knightTree }.Concat(current.Where(t => t != null && t.Character != knightTree.Character)).ToArray());

            FieldInfo prefab = typeof(CharacterPickScreen).GetField("skillTreeScreenPrefab", Any);
            prefab.SetValue(pick, KnightTreeScreens.Prepare((SkillTreeScreen)prefab.GetValue(pick), elementTree));

            var roster = (CharacterData[])typeof(CharacterPickScreen).GetField("roster", Any).GetValue(pick);
            for (int i = 0; i < roster.Length; i++)
                if (roster[i] == knightTree.Character)
                    CharacterSelection.Pick(i);
            Debug.Log("[KnightTree] 픽창에 기사·원소 테스트 트리를 연결했습니다.");
        }
#endif
    }
}
