using System;
using System.Collections.Generic;
using Members.KYR._01.Scripts.Enchant;
using Members.KYR._01.Scripts.Enchant.So;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Element.Upgrade
{
    [CreateAssetMenu(menuName = "HJH/Skill Tree/추천 경로", fileName = "SkillRoute")]
    public class SkillRoute : ScriptableObject
    {
        [Serializable]
        public struct Step
        {
            public string nodeId;
            [Min(1)] public int rank;
            [TextArea(1, 3)] public string reason;

            public Step(string nodeId, int rank, string reason)
            {
                this.nodeId = nodeId;
                this.rank = rank;
                this.reason = reason;
            }
        }

        [SerializeField] private EnchantTree tree;
        [SerializeField] private string title;
        [SerializeField, Tooltip("위에서부터 차례로 추천. 윗 노드가 먼저 와야 함")] private List<Step> steps = new();

        public EnchantTree Tree => tree;
        public string Title => title;
        public IReadOnlyList<Step> Steps => steps;

        public void Set(EnchantTree tree, string title, List<Step> steps)
        {
            this.tree = tree;
            this.title = title;
            this.steps = steps;
        }

        public bool TryGetNext(out Step next)
        {
            foreach (Step step in steps)
            {
                EnchantTreeNode node = tree.FindNode(step.nodeId);
                if (node == null || SkillTreeProgress.Rank(tree, node) >= step.rank)
                    continue;

                EnchantLearnResult result = SkillTreeProgress.CanLearn(tree, node);
                if (result is not (EnchantLearnResult.Ok or EnchantLearnResult.NotEnoughCurrency))
                    continue;

                next = step;
                return true;
            }

            next = default;
            return false;
        }

        public int OrderOf(string nodeId) => steps.FindIndex(s => s.nodeId == nodeId) + 1;

        public bool TryGetReason(string nodeId, out string reason)
        {
            int index = OrderOf(nodeId) - 1;
            reason = index < 0 ? null : steps[index].reason;
            return !string.IsNullOrEmpty(reason);
        }

        public void Count(out int done, out int total)
        {
            done = 0;
            total = 0;
            foreach (Step step in steps)
            {
                total += step.rank;
                done += Mathf.Min(step.rank, SkillTreeProgress.Rank(tree, tree.FindNode(step.nodeId)));
            }
        }
    }
}
