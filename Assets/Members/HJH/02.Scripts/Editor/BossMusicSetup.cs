using System.IO;
using Assets.Members.HJH._02.Scripts.Char.Audio;
using UnityEditor;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class BossMusicSetup
    {
        private const string ClipPath = "Assets/Members/HJH/05.Data/Audio/Music/Boss_PuppeteersWaltz.mp3";
        private const string RigPath = "Assets/Members/HJH/05.Data/Prefab/PlayerRig.prefab";
        private const string BackupPath = "Assets/Members/HJH/Backups/PlayerRig_before_bossmusic_1129.prefab.bak";
        private const string ChildName = "BossMusic";

        [MenuItem("HJH/사운드/보스전 음악 연결")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BossMusic] 플레이를 끄고 실행하세요.");
                return;
            }

            if (AssetImporter.GetAtPath(ClipPath) is AudioImporter importer)
            {
                AudioImporterSampleSettings sample = importer.defaultSampleSettings;
                sample.loadType = AudioClipLoadType.Streaming;
                sample.compressionFormat = AudioCompressionFormat.Vorbis;
                sample.quality = 0.7f;
                importer.defaultSampleSettings = sample;
                importer.forceToMono = false;
                importer.loadInBackground = true;
                importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);
            if (clip == null)
            {
                Debug.LogError("[BossMusic] 음악 파일을 못 찾았습니다: " + ClipPath);
                return;
            }

            if (!File.Exists(BackupPath))
                File.Copy(RigPath, BackupPath);

            GameObject root = PrefabUtility.LoadPrefabContents(RigPath);
            try
            {
                Transform child = root.transform.Find(ChildName);
                if (child == null)
                {
                    child = new GameObject(ChildName).transform;
                    child.SetParent(root.transform, false);
                }
                if (!child.TryGetComponent(out BossMusic music))
                    music = child.gameObject.AddComponent<BossMusic>();
                var data = new SerializedObject(music);
                data.FindProperty("clip").objectReferenceValue = clip;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RigPath);
                Debug.Log("[BossMusic] PlayerRig 에 보스전 음악 연결 완료");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
