using System.Collections;
using Members.KYR._01.Scripts.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public static class RunHealth
    {
        private static float _saved = -1f;

        public static bool HasSave => _saved > 0f;

        public static void Reset() => _saved = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset();
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                Attach();
        }

        private static void Attach()
        {
            PlayerAgent player = Object.FindAnyObjectByType<PlayerAgent>();
            if (player != null && !player.TryGetComponent(out RunHealthKeeper _))
                player.gameObject.AddComponent<RunHealthKeeper>();
        }

        internal static void Save(float hp) => _saved = hp;

        internal static bool TryGet(out float hp)
        {
            hp = _saved;
            return _saved > 0f;
        }
    }

    [DisallowMultipleComponent]
    public class RunHealthKeeper : MonoBehaviour
    {
        private PlayerAgent _player;
        private bool _ready;
        private bool _ended;

        private IEnumerator Start()
        {
            _player = GetComponent<PlayerAgent>();
            yield return null;
            if (_player == null || _player.Health == null)
                yield break;

            if (RunHealth.TryGet(out float hp) && _player.IsAlive)
                _player.Health.CurrentHealth = Mathf.Min(hp, _player.Health.MaxHealth);
            _ready = true;
        }

        private void Update()
        {
            if (!_ready || _ended || _player == null || _player.IsAlive)
                return;

            _ended = true;
            RunHealth.Reset();
        }

        private void OnDisable()
        {
            if (_ready && !_ended && _player != null && _player.IsAlive)
                RunHealth.Save(_player.Health.CurrentHealth);
        }
    }
}
