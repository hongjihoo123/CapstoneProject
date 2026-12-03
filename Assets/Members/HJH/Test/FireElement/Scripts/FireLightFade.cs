using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public sealed class FireLightFade : MonoBehaviour
    {
        public float Duration = 0.4f;
        private Light _light;
        private float _start;
        private float _age;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _start = _light.intensity;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            _light.intensity = _start * Mathf.Clamp01(1f - _age / Duration);
        }
    }
}
