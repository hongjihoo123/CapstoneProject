using System.IO;
using System.Linq;
using Members.JJH._02_Scripts.UI.Timelines;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace HJH.EditorTools
{
    public static class BossIntroCameraFix
    {
        private const string ScenePath = "Assets/Members/JJH/01_Scene/Map_Boss.unity";

        [MenuItem("HJH/보스/인트로 카메라 Brain 중복 고치기")]
        public static void Fix()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
            {
                Debug.LogError("[BossIntroFix] Map_Boss 가 열려 있고 저장 안 된 변경이 있어 건너뜀");
                return;
            }

            string backup = "_RemovedBackup/" + System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + "_BossIntroFix/";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "Map_Boss.unity", true);

            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            var intro = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BossIntroTimeline>(true)).FirstOrDefault();
            var director = intro != null ? intro.GetComponent<PlayableDirector>() : null;
            if (director == null)
                director = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayableDirector>(true)).FirstOrDefault();

            CinemachineBrain[] brains = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CinemachineBrain>(true)).ToArray();
            CinemachineBrain keep = brains.FirstOrDefault(b => !PrefabUtility.IsAddedComponentOverride(b)) ?? brains.FirstOrDefault();
            int removed = 0;
            foreach (CinemachineBrain brain in brains)
            {
                if (brain == keep || brain.gameObject != keep.gameObject)
                    continue;
                Object.DestroyImmediate(brain, true);
                removed++;
            }

            if (keep != null)
            {
                keep.enabled = true;
                EditorUtility.SetDirty(keep);
            }

            int rebound = 0;
            if (director != null && director.playableAsset is TimelineAsset timeline && keep != null)
            {
                foreach (TrackAsset track in timeline.GetOutputTracks())
                {
                    if (track is CinemachineTrack)
                    {
                        director.SetGenericBinding(track, keep);
                        rebound++;
                    }
                }
                EditorUtility.SetDirty(director);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen)
                EditorSceneManager.CloseScene(scene, true);

            Debug.Log($"[BossIntroFix] Brain {brains.Length}개 중 {removed}개 제거, Cinemachine Track {rebound}개 재연결 (keep={keep?.name}), 백업: {backup}");
        }
    }
}
