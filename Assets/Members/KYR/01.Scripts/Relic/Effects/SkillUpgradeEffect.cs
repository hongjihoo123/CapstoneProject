using System;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    [CreateAssetMenu(fileName = "SkillUpgrade", menuName = "KYR/Relic/Effect/Skill Upgrade")]
    public class SkillUpgradeEffect : RelicEffect
    {
        [Serializable]
        public struct Bonus
        {
            public SkillUpgradeKind kind;
            public SkillUpgradeScope scope;
            public float value;
        }

        [SerializeField] private List<Bonus> bonuses = new();

        public override void OnEquip(RelicContext context)
        {
            var entries = new List<SkillUpgradeBoard.Entry>(bonuses.Count);
            foreach (Bonus bonus in bonuses)
                entries.Add(new SkillUpgradeBoard.Entry(bonus.kind, bonus.scope, bonus.value));
            SkillUpgrades.Board.Set(this, entries);
        }

        public override void OnUnequip(RelicContext context) => SkillUpgrades.Board.Clear(this);

        private void OnDestroy() => SkillUpgrades.Board.Clear(this);
    }
}
