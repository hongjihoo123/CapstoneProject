using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Effects;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic.Effects
{
    public interface IProjectileMotionSource
    {
        int Priority { get; }
        ISkillProjectileMotion Create(SkillProjectile projectile, ref SkillProjectile.Settings settings);
    }

    public interface IProjectileMotionModifier
    {
        int Order { get; }
        ISkillProjectileMotion Wrap(SkillProjectile projectile, ref SkillProjectile.Settings settings, ISkillProjectileMotion inner);
    }

    public static class ProjectileMotionHub
    {
        private static readonly List<IProjectileMotionSource> Sources = new();
        private static readonly List<IProjectileMotionModifier> Modifiers = new();
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Sources.Clear();
            Modifiers.Clear();
            _hooked = false;
        }

        public static void Add(IProjectileMotionSource source)
        {
            if (source == null || Sources.Contains(source))
                return;

            int index = 0;
            while (index < Sources.Count && Sources[index].Priority >= source.Priority)
                index++;
            Sources.Insert(index, source);
            Hook();
        }

        public static void Remove(IProjectileMotionSource source)
        {
            Sources.Remove(source);
            Hook();
        }

        public static void Add(IProjectileMotionModifier modifier)
        {
            if (modifier == null || Modifiers.Contains(modifier))
                return;

            int index = 0;
            while (index < Modifiers.Count && Modifiers[index].Order <= modifier.Order)
                index++;
            Modifiers.Insert(index, modifier);
            Hook();
        }

        public static void Remove(IProjectileMotionModifier modifier)
        {
            Modifiers.Remove(modifier);
            Hook();
        }

        private static void Hook()
        {
            bool wanted = Sources.Count + Modifiers.Count > 0;
            if (wanted == _hooked)
                return;

            _hooked = wanted;
            if (wanted)
                SkillProjectile.Launching += HandleLaunching;
            else
                SkillProjectile.Launching -= HandleLaunching;
        }

        private static void HandleLaunching(SkillProjectile projectile, ref SkillProjectile.Settings settings)
        {
            if (settings.Motion != null || SkillUpgrades.SlotOf(settings.Skill) == null)
                return;

            ISkillProjectileMotion motion = null;
            for (int i = 0; i < Sources.Count && motion == null; i++)
                motion = Sources[i].Create(projectile, ref settings);

            for (int i = 0; i < Modifiers.Count; i++)
                motion = Modifiers[i].Wrap(projectile, ref settings, motion) ?? motion;

            settings.Motion = motion;
        }
    }
}
