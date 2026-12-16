using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public static class SkillNodeBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            SkillTreeProgress.Changed -= OnChanged;
            SkillTreeProgress.Changed += OnChanged;
            Install(SceneManager.GetActiveScene());
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void OnChanged() => Install(SceneManager.GetActiveScene());

        private static void Install(Scene scene)
        {
            if (scene.name is "MainMenu" or "CharacterPick" or "KnightTree_Test" or "Fire_Test")
                return;
            SkillNodeKit kit = SkillNodeKit.Instance;
            if (kit == null || Object.FindFirstObjectByType<SkillNodeRig>() != null)
                return;
            if (Learned(kit.knightTree) || Learned(kit.elementTree))
                new GameObject("SkillNodeRig").AddComponent<SkillNodeRig>();
        }

        private static bool Learned(EnchantTree tree)
        {
            if (tree == null)
                return false;
            foreach (var node in tree.Nodes)
                if (node != null && SkillTreeProgress.Rank(tree, node) > 0)
                    return true;
            return false;
        }
    }
}
