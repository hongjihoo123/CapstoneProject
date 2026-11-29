using System.IO;
using UnityEditor;
using UnityEngine;

namespace Members.KYR._01.Scripts.Save.Editor
{
    // 저장 파일 확인/초기화용 메뉴 (에디터 전용)
    public static class SaveSystemMenu
    {
        [MenuItem("KYR/저장/저장 폴더 열기")]
        private static void OpenFolder()
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            EditorUtility.RevealInFinder(File.Exists(SaveSystem.FilePath) ? SaveSystem.FilePath : Application.persistentDataPath);
        }

        [MenuItem("KYR/저장/저장 내용 콘솔에 출력")]
        private static void Print()
        {
            if (!File.Exists(SaveSystem.FilePath))
            {
                Debug.Log($"[Save] 저장 파일이 없습니다: {SaveSystem.FilePath}");
                return;
            }

            Debug.Log($"[Save] {SaveSystem.FilePath}\n{File.ReadAllText(SaveSystem.FilePath)}");
        }

        [MenuItem("KYR/저장/지금 저장 (플레이 중)")]
        private static void SaveNow()
        {
            SaveSystem.Save(true);
            Debug.Log($"[Save] 저장했습니다: {SaveSystem.FilePath}");
        }

        [MenuItem("KYR/저장/지금 저장 (플레이 중)", true)]
        private static bool SaveNowValidate() => Application.isPlaying;

        [MenuItem("KYR/저장/저장 파일 삭제")]
        private static void Delete()
        {
            if (!EditorUtility.DisplayDialog("저장 파일 삭제", "save.json 을 지웁니다. 영구 재화 등 저장된 진행이 모두 사라집니다.", "삭제", "취소"))
                return;

            SaveSystem.DeleteAll();
            Debug.Log("[Save] 저장 파일을 지웠습니다.");
        }
    }
}
