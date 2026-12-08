using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class TorsoMatch
    {
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Attack2 = Animator.StringToHash("Attack2");
        private static readonly int Attack3 = Animator.StringToHash("Attack3");

        private const float BodyKeep = 0.75f;
        private const float ChestCalm = 0.3f;
        private const float NeckCalm = 0.8f;
        private const float HeadForward = 0.35f;

        private static readonly HumanBodyBones[] Bones =
            { HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head };

        private readonly Transform[] _bones = new Transform[Bones.Length];
        private readonly Quaternion[] _rest = new Quaternion[Bones.Length];
        private Quaternion _restSpine;
        private Quaternion _restHead;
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

            bool fromSwing = IsSwing(current);
            bool toSwing = IsSwing(next);
            float blend = blending ? animator.GetAnimatorTransitionInfo(layer).normalizedTime : 0f;
            float amount = weight * Mathf.Lerp(fromSwing ? 1f : 0f, toSwing ? 1f : 0f, blend);
            Quaternion standing = Standing(fromSwing ? current : next);
            if (fromSwing && toSwing && blending)
                standing = Quaternion.Slerp(standing, Standing(next), blend);

            Quaternion model = animator.transform.rotation;
            standing = Quaternion.Slerp(model * _restSpine, standing, BodyKeep);
            _spine.rotation = Quaternion.Slerp(_spine.rotation, standing, amount);
            for (int i = 0; i < Bones.Length; i++)
            {
                if (_bones[i] == null)
                    continue;
                float calm = Bones[i] is HumanBodyBones.Neck or HumanBodyBones.Head ? NeckCalm : ChestCalm;
                _bones[i].localRotation = Quaternion.Slerp(_bones[i].localRotation, _rest[i], amount * calm);
            }
            Transform head = _bones[Bones.Length - 1];
            if (head != null)
                head.rotation = Quaternion.Slerp(head.rotation, model * _restHead, amount * HeadForward);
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

        private Quaternion Standing(AnimatorStateInfo state)
        {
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
            if (_spine == null || _ghostSpine == null)
                return false;

            _ghost.Play("Idle", 0, 0f);
            _ghost.Update(0f);
            Quaternion root = Quaternion.Inverse(_ghost.transform.rotation);
            _restSpine = root * _ghostSpine.rotation;
            for (int i = 0; i < Bones.Length; i++)
            {
                _bones[i] = animator.GetBoneTransform(Bones[i]);
                Transform rest = _ghost.GetBoneTransform(Bones[i]);
                if (rest == null)
                    continue;
                _rest[i] = rest.localRotation;
                if (Bones[i] == HumanBodyBones.Head)
                    _restHead = root * rest.rotation;
            }
            return true;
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
