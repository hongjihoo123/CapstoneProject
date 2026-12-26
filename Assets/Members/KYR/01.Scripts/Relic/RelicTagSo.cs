using System;
using System.Collections.Generic;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{
    [CreateAssetMenu(fileName = "RelicTag", menuName = "KYR/Relic/Tag")]
    public class RelicTagSo : ScriptableObject
    {
        public const int MaxStacks = 10;

        [Serializable]
        public class Tier
        {
            [Range(1, MaxStacks)] public int stacks = 2;
            [TextArea] public string description;
            public List<RelicStatBonus> bonuses = new();
            public List<RelicEffect> effects = new();
        }

        [SerializeField] private string displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private List<Tier> tiers = new();

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Sprite Icon => icon;
        public Color Color => color;
        public IReadOnlyList<Tier> Tiers => tiers;

        public int TopTierStacks
        {
            get
            {
                int top = 0;
                foreach (Tier tier in tiers)
                {
                    if (tier != null && tier.stacks > top)
                        top = tier.stacks;
                }
                return top;
            }
        }

        public Tier GetTier(int stacks)
        {
            stacks = Mathf.Min(stacks, MaxStacks);
            Tier best = null;
            foreach (Tier tier in tiers)
            {
                if (tier == null || tier.stacks > stacks)
                    continue;
                if (best == null || tier.stacks > best.stacks)
                    best = tier;
            }
            return best;
        }

        public int NextTierStacks(int stacks)
        {
            int next = -1;
            foreach (Tier tier in tiers)
            {
                if (tier == null || tier.stacks <= stacks)
                    continue;
                if (next < 0 || tier.stacks < next)
                    next = tier.stacks;
            }
            return next;
        }
    }
}