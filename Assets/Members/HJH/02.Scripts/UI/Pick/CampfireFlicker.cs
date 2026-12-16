using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    [RequireComponent(typeof(Light))]
    public class CampfireFlicker : MonoBehaviour
    {
        [SerializeField] private float baseIntensity = 6f;
        [SerializeField, Range(0f, 1f)] private float amount = 0.25f;
        [SerializeField] private float speed = 7f;
        [SerializeField] private float wobble = 0.04f;

        private Light _light;
        private Vector3 _origin;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _origin = transform.localPosition;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            float t = Time.time * speed + _seed;
            float n = Mathf.PerlinNoise(t, 0.37f) * 0.7f + Mathf.PerlinNoise(t * 2.3f, 5.1f) * 0.3f;
            _light.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * amount);
            transform.localPosition = _origin + new Vector3(
                Mathf.PerlinNoise(t * 0.8f, 9.3f) - 0.5f,
                Mathf.PerlinNoise(t * 0.8f, 2.7f) - 0.5f,
                Mathf.PerlinNoise(t * 0.8f, 6.1f) - 0.5f) * wobble;
        }
    }
}
