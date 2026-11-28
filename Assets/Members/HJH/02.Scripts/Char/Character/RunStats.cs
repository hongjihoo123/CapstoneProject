using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public static class RunStats
    {
        public static float TotalDamage { get; private set; }
        public static float MaxHit { get; private set; }

        public static void Record(DamageDealtInfo info)
        {
            if (info.Amount <= 0f)
                return;

            TotalDamage += info.Amount;
            MaxHit = Mathf.Max(MaxHit, info.Amount);
        }

        public static string Format(float damage) => Mathf.RoundToInt(damage).ToString("N0");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            TotalDamage = 0f;
            MaxHit = 0f;
        }
    }
}
