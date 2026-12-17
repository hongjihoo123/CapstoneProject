using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Assets.Members.HJH._02.Scripts.Settings
{
    public class SoftFxDriver : MonoBehaviour
    {
        private const float Priority = 1000f;
        private const float BloomThreshold = 1f;
        private const float BloomIntensity = 0.4f;

        private Volume _volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("[SoftFx]");
            DontDestroyOnLoad(go);
            go.AddComponent<SoftFxDriver>();
        }

        private void Awake()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>(false);
            bloom.threshold.Override(BloomThreshold);
            bloom.intensity.Override(BloomIntensity);

            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = Priority;
            _volume.sharedProfile = profile;
            _volume.weight = GameSettings.SoftFx ? 1f : 0f;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame)
            {
                GameSettings.SoftFx = !GameSettings.SoftFx;
                Debug.Log("[SoftFx] " + (GameSettings.SoftFx ? "ON" : "OFF"));
            }

            _volume.weight = GameSettings.SoftFx ? 1f : 0f;
        }

        private void OnDestroy()
        {
            if (_volume != null)
                Destroy(_volume.sharedProfile);
        }
    }
}
