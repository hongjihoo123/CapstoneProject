using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Members.JJH._02_Scripts.Systems.UtilSystems.SceneToolbar.Editor
{
    public class SceneSelectorWindow : EditorWindow
    {
        private static string PrefKey =>
            "SceneFavorites_" + Application.dataPath;

        private List<string> favorites;
        private string[] allScenes;
        private Vector2 scroll;
        private int tab;
        private SceneAsset selectedScene;

        [MenuItem("Tools/Scene/씬 선택")]
        private static void ShowWindow()
        {
            GetWindow<SceneSelectorWindow>("Scene");
        }

        private void OnEnable()
        {
            allScenes = AssetDatabase.FindAssets("t:Scene");

            favorites = new List<string>(
                EditorPrefs.GetString(PrefKey, "")
                    .Split(new[] { ',' },
                        System.StringSplitOptions.RemoveEmptyEntries));
        }

        private void OnGUI()
        {
            if (favorites == null || allScenes == null)
                OnEnable();

            tab = GUILayout.Toolbar(tab,
                new[] { "전체 씬", "즐겨찾기" });

            EditorGUILayout.Space();

            selectedScene = (SceneAsset)EditorGUILayout.ObjectField(
                "씬 선택", selectedScene, typeof(SceneAsset), false);

            using (new EditorGUI.DisabledScope(selectedScene == null))
            {
                if (GUILayout.Button("즐겨찾기에 추가"))
                {
                    string path = AssetDatabase.GetAssetPath(selectedScene);
                    string guid = AssetDatabase.AssetPathToGUID(path);

                    if (!favorites.Contains(guid))
                    {
                        favorites.Add(guid);
                        SaveFavorites();
                    }

                    selectedScene = null;
                }
            }

            EditorGUILayout.Space();
            scroll = EditorGUILayout.BeginScrollView(scroll);

            IEnumerable<string> scenes = tab == 0
                ? (IEnumerable<string>)allScenes
                : favorites;

            string removeGuid = null;

            foreach (string guid in scenes)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path))
                {
                    if (tab == 1)
                        removeGuid = guid;
                    continue;
                }

                string name = Path.GetFileNameWithoutExtension(path);
                bool isFavorite = favorites.Contains(guid);

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button(new GUIContent(name, path)))
                    OpenScene(path);

                if (isFavorite)
                {
                    if (GUILayout.Button("삭제", GUILayout.Width(45)))
                        removeGuid = guid;
                }
                else
                {
                    if (GUILayout.Button("+", GUILayout.Width(45)))
                    {
                        favorites.Add(guid);
                        SaveFavorites();
                    }
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            if (removeGuid != null)
            {
                favorites.Remove(removeGuid);
                SaveFavorites();
                Repaint();
            }
        }

        private void SaveFavorites()
        {
            EditorPrefs.SetString(PrefKey, string.Join(",", favorites));
        }

        private void OpenScene(string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("플레이 모드를 종료한 후 씬을 변경하세요.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
    }
}