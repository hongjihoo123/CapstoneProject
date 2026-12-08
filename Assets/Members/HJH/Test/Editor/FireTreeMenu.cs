using Members.KYR._01.Scripts.Enchant.Data;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement.Editor
{
    [InitializeOnLoad]
    public static class FireTreeMenu
    {
        private const string PickScene = "Assets/Members/HJH/01.Scene/CharacterPick.unity";
        private const string Tab = "불";

        private static readonly (string id, string name, string per, string desc, int cost, Vector2 pos)[] Nodes =
        {
            ("fire_1a", "깊은 화상", "스택당 받는 피해 +3%, 스택이 쌓일수록 적 몸의 불꽃이 커지고 맞을 때 균열빛이 터짐", "스택이 쌓일수록 적이 더 아프게 맞습니다.", 4, new Vector2(280f, 45f)),
            ("fire_1b", "불꽃 환류", "화상 적 처치 시 불 스킬 쿨 -0.5초", "화상 적을 잡을수록 불 스킬이 빨리 돌아옵니다.", 4, new Vector2(520f, 45f)),
            ("fire_2a", "번지는 불", "처치 시 주변 적에게 스택 전부 이전", "화상 적이 죽으면 불이 옮겨 붙습니다.", 6, new Vector2(280f, 265f)),
            ("fire_2b", "불티", "폭발·처치 시 불티 최대 20개, 3개 맞을 때마다 스택 +1", "튀어 나간 불티가 떨어지는 자리에서 작게 터집니다.", 6, new Vector2(520f, 265f)),
            ("fire_3a", "불바다", "폭발 지점에 3초간 장판, 안의 적 매 초 스택 +1", "폭발한 자리에 불길 장판이 남아 스택을 계속 쌓습니다.", 9, new Vector2(280f, 485f)),
            ("fire_3b", "연쇄 폭발", "폭발에 맞은 화상 적이 피해 50%로 추가 폭발", "폭발이 이웃한 화상 적을 다시 터뜨립니다.", 9, new Vector2(520f, 485f)),
        };

        static FireTreeMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                    SessionState.SetBool(FireTestRoute.Key, false);
            };
        }

        [MenuItem("HJH/TEST/불 노드를 스킬 트리에 넣기")]
        public static void AddNodes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            var tree = AssetDatabase.LoadAssetAtPath<EnchantTree>(FireTestAssets.TreePath);
            if (tree == null)
            {
                Debug.LogError("[FireTest] 스킬 트리를 찾지 못했습니다: " + FireTestAssets.TreePath);
                return;
            }

            Undo.RecordObject(tree, "불 노드 넣기");
            foreach (var spec in Nodes)
            {
                EnchantTreeNode node = tree.FindNode(spec.id);
                if (node == null)
                {
                    node = new EnchantTreeNode { id = spec.id };
                    tree.Nodes.Add(node);
                }
                node.displayName = spec.name;
                node.kind = EnchantNodeKind.Ability;
                node.maxRank = 1;
                node.cost = spec.cost;
                node.exclusiveGroup = "fire" + spec.id[5];
                node.tab = Tab;
                node.description = spec.per + "\n" + spec.desc;
                node.position = spec.pos;
            }

            tree.Links.RemoveAll(l => l != null && l.childId != null && l.childId.StartsWith("fire_"));
            foreach (string child in new[] { "fire_2a", "fire_2b" })
                foreach (string parent in new[] { "fire_1a", "fire_1b" })
                    tree.Links.Add(new EnchantTreeLink { parentId = parent, childId = child });
            foreach (string child in new[] { "fire_3a", "fire_3b" })
                foreach (string parent in new[] { "fire_2a", "fire_2b" })
                    tree.Links.Add(new EnchantTreeLink { parentId = parent, childId = child });

            EditorUtility.SetDirty(tree);
            AssetDatabase.SaveAssetIfDirty(tree);
            Debug.Log("[FireTest] 스킬 트리에 불 탭 노드 6개를 넣었습니다.");
        }

        [MenuItem("HJH/TEST/불 원소 테스트 (픽창부터)")]
        public static void PlayFromPick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(PickScene, OpenSceneMode.Single);
            SessionState.SetBool(FireTestRoute.Key, true);
            EditorApplication.EnterPlaymode();
        }
    }
}
