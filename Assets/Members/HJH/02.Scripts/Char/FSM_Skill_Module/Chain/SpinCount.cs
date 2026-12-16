using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Chain
{
    public static class SpinCount
    {
        private const float MaxDegreesPerSecond = 2160f;

        public static float Speed(ISkillContext context) =>
            context.Weapon is IAttackSpeedScalable scalable ? Mathf.Max(1f, scalable.AttackSpeedMultiplier) : 1f;

        public static int Scaled(int baseCount, ISkillContext context) =>
            Mathf.Max(1, Mathf.FloorToInt(baseCount * Speed(context) + 0.001f));

        public static float DegreesPerSecond(int turns, float seconds) =>
            Mathf.Min(360f * turns / Mathf.Max(0.05f, seconds), MaxDegreesPerSecond);
    }
}
