using System.Collections.Generic;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{
    [CreateAssetMenu(fileName = "Relic", menuName = "KYR/Relic/Relic")]
    public class RelicSo : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private RelicRarity rarity;
        [SerializeField] private List<RelicTagSo> tags = new();
        [SerializeField] private List<RelicStatBonus> statBonuses = new();
        [SerializeField] private List<RelicEffect> effects = new();

        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public RelicRarity Rarity => rarity;
        public IReadOnlyList<RelicTagSo> Tags => tags;
        public IReadOnlyList<RelicStatBonus> StatBonuses => statBonuses;
        public IReadOnlyList<RelicEffect> Effects => effects;
    }
}