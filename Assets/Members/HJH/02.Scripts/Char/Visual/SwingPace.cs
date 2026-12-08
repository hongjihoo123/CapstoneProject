using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public static class SwingPace
    {
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Attack2 = Animator.StringToHash("Attack2");
        private static readonly int Attack3 = Animator.StringToHash("Attack3");

        public static float Of(Animator animator, int layer)
        {
            AnimatorStateInfo state = animator.IsInTransition(layer)
                ? animator.GetNextAnimatorStateInfo(layer)
                : animator.GetCurrentAnimatorStateInfo(layer);
            float time = state.normalizedTime;

            if (state.shortNameHash == Attack)
                return time < 0.23f ? 0.6f : time < 0.5f ? 1.5f : 0.8f;
            if (state.shortNameHash == Attack2)
                return time < 0.33f ? 0.6f : time < 0.52f ? 1.5f : 0.8f;
            if (state.shortNameHash == Attack3)
                return time < 0.34f ? 0.55f : time < 0.55f ? 1.6f : 0.75f;
            return 1f;
        }
    }
}
