using System;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module
{
    public static class SkillDamageScale
    {
        public static float Current { get; private set; } = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = 1f;

        public static Scope Push(float scale)
        {
            var scope = new Scope(Current);
            Current *= scale;
            return scope;
        }

        public readonly struct Scope : IDisposable
        {
            private readonly float _previous;

            public Scope(float previous) => _previous = previous;

            public void Dispose() => Current = _previous;
        }
    }
}
