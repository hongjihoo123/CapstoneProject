using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Assets.Members.HJH._02.Scripts.Tutorial;
using Assets.Members.HJH._02.Scripts.UI;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class OutUpgradeTutorialMenu
    {
        private const string PrefabPath = "Assets/Members/HJH/05.Data/Prefab/UI/SkillTreeScreen.prefab";
        private const string TreePath = "Assets/Members/HJH/05.Data/Enchant/EnchantTree_Gunner.asset";
        private const string RoutePath = "Assets/Members/HJH/05.Data/Enchant/SkillRoute_Gunner.asset";

        [MenuItem("HJH/스킬 트리/추천 경로 붙이기")]
        public static void AttachRoute()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            SkillRoute route = LoadOrCreateRoute();
            if (route == null)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var screen = root.GetComponent<SkillTreeScreen>();
                bool changed = screen.BakeRouteParts();
                changed |= screen.SetRoutes(new List<SkillRoute> { route });
                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log("[SkillRoute] 추천 경로 연결 " + (changed ? "완료" : "- 이미 되어 있음"));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("HJH/튜토리얼/튜토리얼 에셋 기본값으로 갱신")]
        public static void SyncTutorial()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var stage = Resources.Load<TutorialSequence>(TutorialDefaults.ResourceFolder + TutorialDefaults.StageName);
            GameObject dummy = null;
            if (stage != null)
            {
                foreach (TutorialStep step in stage.Steps)
                {
                    if (step is not TargetPracticeStep && step is not TargetWaveStep)
                        continue;
                    var prefab = new SerializedObject(step).FindProperty("targetPrefab");
                    dummy = prefab != null ? prefab.objectReferenceValue as GameObject : null;
                    if (dummy != null)
                        break;
                }
            }

            TutorialAssetSync.Sync(dummy);
            Debug.Log("[Tutorial] 에셋 갱신 끝");
        }

        private static SkillRoute LoadOrCreateRoute()
        {
            var route = AssetDatabase.LoadAssetAtPath<SkillRoute>(RoutePath);
            if (route != null)
                return route;

            var tree = AssetDatabase.LoadAssetAtPath<EnchantTree>(TreePath);
            if (tree == null)
            {
                Debug.LogError("[SkillRoute] 거너 트리가 없습니다: " + TreePath);
                return null;
            }

            var steps = new List<SkillRoute.Step>
            {
                new("ult1_entry", 1, "궁극기 파편이 늘면 치명이 터질 기회도 늘어납니다."),
                new("ult2_entry", 1, "초기화에 필요한 치명 횟수가 줄어듭니다."),
                new("ult1_r", 5, "파편 치명 확률. 초기화의 핵심입니다."),
                new("ult2_s1", 2, "필요한 치명이 더 줄어 초기화가 쉬워집니다."),
                new("ult1_s1", 3, "파편을 더 뿌립니다."),
                new("ult1_a1", 1, "파편 2배. 여기서부터 궁극기가 눈에 띄게 다시 돌아옵니다."),
                new("ult1_s2", 5, "치명 확률을 더 올려 초기화를 안정시킵니다."),
                new("ult2_a2", 1, "궁극기 뒤 평타, 충격파 치명도 초기화 횟수에 들어갑니다."),
                new("ult2_s2", 5, "궁극기 치명 확률을 크게 올립니다."),
                new("ult3_entry", 1, "연쇄가 이어질수록 강해지기 시작합니다."),
                new("ult3_l", 5, "연쇄 단계마다 피해가 올라갑니다."),
                new("ult3_s1", 3, "연쇄 단계마다 치명 피해가 올라갑니다."),
                new("ult3_a2", 1, "연쇄 중에는 모든 스킬이 빨리 돌아옵니다."),
                new("ult3_s2", 2, "연쇄가 오래 유지됩니다."),
                new("ult1_s3", 3, "파편 치명 피해. 끝없는 연쇄로 가는 길입니다."),
                new("ult_key", 1, "궁극기를 최대 3번 연속으로 씁니다."),
                new("dash1_entry", 1, "대시 직후 치명 창이 열립니다."),
                new("dash1_s1", 1, "대시를 더 자주 씁니다."),
                new("dash1_a1", 1, "대시 직후 3발이 무조건 치명타가 됩니다."),
            };

            route = ScriptableObject.CreateInstance<SkillRoute>();
            route.Set(tree, "끝없는 연쇄", steps);
            AssetDatabase.CreateAsset(route, RoutePath);
            AssetDatabase.SaveAssets();
            return route;
        }
    }
}
