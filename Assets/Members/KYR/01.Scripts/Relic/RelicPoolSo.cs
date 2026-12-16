using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Members.KYR._01.Scripts.Relic
{
    [CreateAssetMenu(fileName = "RelicPool", menuName = "KYR/Relic/Pool")]
    public class RelicPoolSo : ScriptableObject
    {
        [Serializable]
        public class RarityRule
        {
            public RelicRarity rarity;
            [Min(0f)] public float weight;
            [Min(0)] public int price;
        }

        [SerializeField] private List<RarityRule> rules = new()
        {
            new RarityRule { rarity = RelicRarity.Common, weight = 55f, price = 30 },
            new RarityRule { rarity = RelicRarity.Rare, weight = 30f, price = 60 },
            new RarityRule { rarity = RelicRarity.Epic, weight = 12f, price = 100 },
            new RarityRule { rarity = RelicRarity.Legendary, weight = 3f, price = 160 }
        };

        [SerializeField] private List<RelicSo> relics = new();

        public int GetPrice(RelicRarity rarity)
        {
            RarityRule rule = rules.Find(r => r.rarity == rarity);
            return rule != null ? rule.price : 0;
        }

        public List<RelicSo> Draw(int count, Predicate<RelicSo> exclude)
        {
            var candidates = new List<RelicSo>();
            foreach (RelicSo relic in relics)
            {
                if (relic != null && !candidates.Contains(relic) && (exclude == null || !exclude(relic)))
                    candidates.Add(relic);
            }

            var result = new List<RelicSo>(count);
            while (result.Count < count && candidates.Count > 0)
            {
                RelicSo picked = PickOne(candidates);
                if (picked == null)
                    break;

                candidates.Remove(picked);
                result.Add(picked);
            }

            return result;
        }

        private RelicSo PickOne(List<RelicSo> candidates)
        {
            float total = 0f;
            foreach (RarityRule rule in rules)
            {
                if (HasRarity(candidates, rule.rarity))
                    total += rule.weight;
            }

            if (total <= 0f)
                return candidates[Random.Range(0, candidates.Count)];

            float roll = Random.Range(0f, total);
            foreach (RarityRule rule in rules)
            {
                if (!HasRarity(candidates, rule.rarity) || rule.weight <= 0f)
                    continue;

                roll -= rule.weight;
                if (roll > 0f)
                    continue;

                List<RelicSo> sameRarity = candidates.FindAll(r => r.Rarity == rule.rarity);
                return sameRarity[Random.Range(0, sameRarity.Count)];
            }

            return candidates[Random.Range(0, candidates.Count)];
        }

        private static bool HasRarity(List<RelicSo> candidates, RelicRarity rarity) =>
            candidates.Exists(r => r.Rarity == rarity);
    }
}
