using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module
{
    public static class SkillMuzzle
    {
        private const float BodyHeight = 1.1f;
        private const float Forward = 0.6f;

        public static Vector3 Flight(ISkillContext context, Vector3 visual, out float lift)
        {
            Vector3 flight = visual;
            if (context.Transform.TryGetComponent(out IWeaponOwner owner))
                flight.y = owner.AimOrigin.position.y;
            lift = visual.y - flight.y;
            return flight;
        }

        public static Vector3 Of(ISkillContext context)
        {
            if (context.Weapon is IMuzzleSource muzzle)
                return muzzle.CurrentMuzzle;

            Vector3 aim = context.AimDirection;
            aim.y = 0f;
            Vector3 forward = aim.sqrMagnitude > 0.0001f ? aim.normalized : context.Transform.forward;
            return context.Transform.position + Vector3.up * BodyHeight + forward * Forward;
        }
    }
}
