using System;
using Members.KYR._01.Scripts.Modules;
using Members.KYR._01.Scripts.Stats;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{ 
    [Serializable]
    public struct RelicStatBonus
    {
        public PlayerStatId stat;
        public StatModifierType type;
        public float value;

        public void ApplyTo(PlayerStatsModule stats, object source)
        {
            if (stats == null || stat == PlayerStatId.None || Mathf.Approximately(value, 0f))
                return;

            stats.AddModifier(stat, new StatModifier(source, type, value));
        }
    }
}