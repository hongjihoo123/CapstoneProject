using System;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module
{
    public readonly struct SkillEventInfo
    {
        public readonly SkillData Skill;
        public readonly SkillSlotId? Slot;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly IDamageable Target;

        public SkillEventInfo(SkillData skill, SkillSlotId? slot, Vector3 position, Vector3 direction, IDamageable target = null)
        {
            Skill = skill;
            Slot = slot;
            Position = position;
            direction.y = 0f;
            Direction = direction.normalized;
            Target = target;
        }
    }

    public static class SkillEvents
    {
        public static event Action<SkillEventInfo> SkillUsed;
        public static event Action<SkillEventInfo> SkillHit;
        public static event Action<SkillEventInfo> ProjectileFired;
        public static event Action<SkillEventInfo> ProjectileHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SkillUsed = null;
            SkillHit = null;
            ProjectileFired = null;
            ProjectileHit = null;
        }

        internal static void RaiseUsed(in SkillEventInfo info) => Raise(SkillUsed, info);
        internal static void RaiseHit(in SkillEventInfo info) => Raise(SkillHit, info);
        internal static void RaiseProjectileFired(in SkillEventInfo info) => Raise(ProjectileFired, info);
        internal static void RaiseProjectileHit(in SkillEventInfo info) => Raise(ProjectileHit, info);

        private static void Raise(Action<SkillEventInfo> listeners, in SkillEventInfo info)
        {
            if (listeners == null)
                return;

            foreach (Delegate listener in listeners.GetInvocationList())
            {
                try
                {
                    ((Action<SkillEventInfo>)listener)(info);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }
    }
}
