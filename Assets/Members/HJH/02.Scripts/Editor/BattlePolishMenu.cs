using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.UI;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class BattlePolishMenu
    {
        private const string PlayerRigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string BossUiPath = "Assets/Members/JJH/03_Datas/02_Prefabs/UI/Boss_Health_UI_Canvas.prefab";
        private const string BackupFolder = "Assets/Members/HJH/Backups";

        [MenuItem("HJH/UI/전투 연출·HUD 위치 적용 (보스 배너·스탯·퀘스트·보스 체력바)")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BattlePolish] 플레이 중에는 적용하지 않습니다.");
                return;
            }

            Directory.CreateDirectory(BackupFolder);
            File.Copy(PlayerRigPath, $"{BackupFolder}/PlayerRig_before_polish_{System.DateTime.Now:MMdd_HHmm}.prefab.bak", true);

            Edit(PlayerRigPath, root =>
            {
                RectTransform quest = Find(root, "KillQuestHud");
                quest.anchorMin = quest.anchorMax = quest.pivot = Vector2.one;
                quest.anchoredPosition = new Vector2(-32f, -258f);

                root.GetComponentInChildren<StatsMiniHud>(true).EnsureBackdrop();

                BossFightFx fight = root.GetComponentInChildren<BossFightFx>(true);
                if (fight == null)
                {
                    var go = new GameObject("BossFightFx");
                    go.transform.SetParent(root.transform, false);
                    fight = go.AddComponent<BossFightFx>();
                    fight.BakeLayout();
                }
            });

            Edit(BossUiPath, root =>
            {
                RectTransform panel = Find(root, "BossHealthUI");
                panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, -165f);
            });

            Debug.Log("[BattlePolish] DONE");
        }

        private static void Edit(string path, System.Action<GameObject> change)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static RectTransform Find(GameObject root, string name) =>
            root.GetComponentsInChildren<RectTransform>(true).First(t => t.name == name);
    }
}
