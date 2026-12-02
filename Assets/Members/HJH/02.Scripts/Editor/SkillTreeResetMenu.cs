using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEditor;
using UnityEngine;

namespace HJH.EditorTools
{
    public static class SkillTreeResetMenu
    {
        private const string TreePath = "Assets/Members/HJH/05.Data/Enchant/EnchantTree_Gunner.asset";

        [MenuItem("HJH/스킬 트리/스킬 트리 초기화 (소울 전부 돌려받기)")]
        public static void ResetGunner()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var tree = AssetDatabase.LoadAssetAtPath<EnchantTree>(TreePath);
            int back = SkillTreeProgress.ResetFull(tree);
            Debug.Log($"[SkillTreeReset] 건슬링어 트리 초기화, 소울 {back} 돌려받음 → 현재 소울 {SkillTreeProgress.Soul}");
        }
    }
}
