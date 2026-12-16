using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class PlayerFillLight : MonoBehaviour
    {
        [SerializeField] private Color color = new(0.9f, 0.88f, 1f);
        [SerializeField, Min(0f)] private float intensity = 1.2f;
        [SerializeField, Min(0.1f)] private float range = 2.3f;
        [SerializeField] private Vector3 offset = new(-0.55f, 2f, -0.55f);

        private Light _light;
        private Transform _target;

        private void Awake()
        {
            _light = gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            Apply();
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                var player = FindFirstObjectByType<PlayerAgent>();
                _light.enabled = player != null;
                if (player == null) return;
                _target = player.transform;
            }
            transform.position = _target.position + offset;
        }

        private void OnValidate()
        {
            if (_light != null) Apply();
        }

        private void Apply()
        {
            _light.color = color;
            _light.intensity = intensity;
            _light.range = range;
        }
    }
}
