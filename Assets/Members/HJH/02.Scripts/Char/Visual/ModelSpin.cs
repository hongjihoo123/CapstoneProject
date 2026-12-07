using Assets.Members.HJH._02.Scripts.Char.Character;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public class ModelSpin : MonoBehaviour
    {
        private static readonly int SpinState = Animator.StringToHash("Spin");

        private CharacterModel _model;
        private Transform _target;
        private Quaternion _home;
        private float _speed;
        private float _angle;

        public static void Begin(Transform player, float degreesPerSecond)
        {
            if (player == null)
                return;
            if (!player.TryGetComponent(out ModelSpin spin))
                spin = player.gameObject.AddComponent<ModelSpin>();
            spin.StartSpin(degreesPerSecond);
        }

        public static void End(Transform player)
        {
            if (player != null && player.TryGetComponent(out ModelSpin spin))
                spin.StopSpin();
        }

        private void StartSpin(float degreesPerSecond)
        {
            StopSpin();
            if (!TryGetComponent(out _model) || _model.Current == null)
                return;

            _target = _model.Current.transform;
            _home = _target.localRotation;
            _speed = degreesPerSecond;
            _angle = 0f;
            enabled = true;

            Animator animator = _model.Animator;
            if (animator != null && animator.HasState(0, SpinState))
                animator.CrossFadeInFixedTime(SpinState, 0.06f, 0, 0f);
        }

        private void StopSpin()
        {
            if (_target != null)
                _target.localRotation = _home;
            _target = null;
            enabled = false;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                enabled = false;
                return;
            }

            _angle = Mathf.Repeat(_angle + _speed * Time.deltaTime, 360f);
            _target.localRotation = _home * Quaternion.Euler(0f, _angle, 0f);
        }

        private void OnDisable()
        {
            if (_target != null)
                _target.localRotation = _home;
            _target = null;
        }
    }
}
