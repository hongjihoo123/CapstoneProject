using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class TorsoMatch
    {
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Attack2 = Animator.StringToHash("Attack2");
        private static readonly int Attack3 = Animator.StringToHash("Attack3");

        private Animator _owner;
        private Animator _ghost;
        private Transform _spine;
        private Transform _ghostSpine;

        public void Apply(Animator animator, int layer)
        {
            float weight = animator.GetLayerWeight(layer);
            if (weight <= 0f)
                return;

            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(layer);
            bool blending = animator.IsInTransition(layer);
            AnimatorStateInfo next = blending ? animator.GetNextAnimatorStateInfo(layer) : current;
            if (!IsSwing(current) && !IsSwing(next) || !Prepare(animator))
                return;

            Quaternion moving = _spine.rotation;
            Quaternion standing = Standing(current, moving);
            if (blending)
                standing = Quaternion.Slerp(standing, Standing(next, moving), animator.GetAnimatorTransitionInfo(layer).normalizedTime);
            _spine.rotation = Quaternion.Slerp(moving, standing, weight);
        }

        public void Dispose()
        {
            if (_ghost != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(_ghost.gameObject);
                else
                    Object.DestroyImmediate(_ghost.gameObject);
            }
            _ghost = null;
            _owner = null;
        }

        private static bool IsSwing(AnimatorStateInfo state) =>
            state.shortNameHash == Attack || state.shortNameHash == Attack2 || state.shortNameHash == Attack3;

        private Quaternion Standing(AnimatorStateInfo state, Quaternion fallback)
        {
            if (!IsSwing(state))
                return fallback;

            _ghost.Play(state.shortNameHash, 0, Mathf.Clamp01(state.normalizedTime));
            _ghost.Update(0f);
            return _owner.transform.rotation * (Quaternion.Inverse(_ghost.transform.rotation) * _ghostSpine.rotation);
        }

        private bool Prepare(Animator animator)
        {
            if (animator == _owner && _ghost != null)
                return true;

            Dispose();
            if (!animator.isHuman)
                return false;

            GameObject bones = CopyBones(animator.transform, null);
            bones.hideFlags = HideFlags.HideInHierarchy;
            _ghost = bones.AddComponent<Animator>();
            _ghost.avatar = animator.avatar;
            _ghost.runtimeAnimatorController = animator.runtimeAnimatorController;
            _ghost.applyRootMotion = false;
            _ghost.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _ghost.speed = 0f;
            for (int i = 1; i < _ghost.layerCount; i++)
                _ghost.SetLayerWeight(i, 0f);

            _owner = animator;
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _ghostSpine = _ghost.GetBoneTransform(HumanBodyBones.Spine);
            return _spine != null && _ghostSpine != null;
        }

        private static GameObject CopyBones(Transform source, Transform parent)
        {
            var copy = new GameObject(source.name);
            copy.transform.SetParent(parent, false);
            copy.transform.localPosition = source.localPosition;
            copy.transform.localRotation = source.localRotation;
            copy.transform.localScale = source.localScale;
            foreach (Transform child in source)
                CopyBones(child, copy.transform);
            return copy;
        }
    }
}
