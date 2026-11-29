using System.IO;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Player;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class ResultScreenBakeMenu
    {
        private const string PlayerRigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string BackupFolder = "Assets/Members/HJH/Backups";

        [MenuItem("HJH/UI/결과 화면 굽기 (사망·보스 처치, PlayerRig)")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[ResultBake] 플레이 중에는 굽지 않습니다.");
                return;
            }

            Directory.CreateDirectory(BackupFolder);
            File.Copy(PlayerRigPath, $"{BackupFolder}/PlayerRig_before_resultbake_{System.DateTime.Now:MMdd_HHmm}.prefab.bak", true);

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerRigPath);
            try
            {
                DeathOverlay death = root.GetComponentInChildren<DeathOverlay>(true);
                PlayerAgent player = root.GetComponentInChildren<PlayerAgent>(true);
                if (death == null || player == null)
                {
                    Debug.LogError("[ResultBake] PlayerRig 에 DeathOverlay 또는 PlayerAgent 가 없습니다.");
                    return;
                }

                death.BakeLayout();
                if (player.GetComponent<RunDamageRecorder>() == null)
                    player.gameObject.AddComponent<RunDamageRecorder>();

                BossClearOverlay clear = root.GetComponentInChildren<BossClearOverlay>(true);
                if (clear == null)
                {
                    var go = new GameObject("BossClearOverlay");
                    go.transform.SetParent(root.transform, false);
                    clear = go.AddComponent<BossClearOverlay>();
                }
                clear.BakeLayout();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerRigPath);
                Debug.Log("[ResultBake] DONE");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
