using Assets.Members.JJH._02_Scripts.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class BalancePassMenu
    {
        private const string ElitePath = "Assets/Members/HJH/01.Scene/Map_Bridge_Normal.unity";
        private const int EliteSpawnCount = 9;

        [MenuItem("HJH/밸런스/강한 적 방 스포너 마릿수 적용")]
        public static void ApplyElite()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Balance] 플레이를 끄고 실행하세요.");
                return;
            }

            Scene loaded = SceneManager.GetSceneByPath(ElitePath);
            if (loaded.IsValid() && loaded.isDirty)
            {
                Debug.LogWarning("[Balance] 폭포 다리 씬에 저장 안 된 변경이 있어 건드리지 않았습니다.");
                return;
            }

            bool opened = !loaded.IsValid() || !loaded.isLoaded;
            Scene scene = opened ? EditorSceneManager.OpenScene(ElitePath, OpenSceneMode.Additive) : loaded;
            int changed = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TestEnemySpawner spawner in root.GetComponentsInChildren<TestEnemySpawner>(true))
                {
                    var data = new SerializedObject(spawner);
                    SerializedProperty count = data.FindProperty("spawnCount");
                    if (count.intValue == EliteSpawnCount)
                        continue;
                    count.intValue = EliteSpawnCount;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    changed++;
                }
            }

            if (changed > 0)
                EditorSceneManager.SaveScene(scene);
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
            Debug.Log($"[Balance] 폭포 다리 스포너 {changed}개를 {EliteSpawnCount}마리로 바꿨습니다.");
        }
    }
}
