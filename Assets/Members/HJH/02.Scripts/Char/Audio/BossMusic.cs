using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class BossMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
        [SerializeField, Min(0f)] private float fadeIn = 1.5f;
        [SerializeField, Min(0f)] private float fadeOut = 2.5f;

        private AudioSource _source;
        private BossEnemy _boss;
        private PlayerAgent _player;
        private float _fade;
        private bool _ended;
        private float _nextSearch;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
            _source.clip = clip;
        }

        private void Update()
        {
            if (clip == null)
                return;

            if (!_source.isPlaying && !_ended)
            {
                if (Time.unscaledTime < _nextSearch)
                    return;
                _nextSearch = Time.unscaledTime + 0.5f;
                _boss = FindFirstObjectByType<BossEnemy>();
                _player = FindFirstObjectByType<PlayerAgent>();
                if (_boss == null)
                    return;
                _source.outputAudioMixerGroup = SoundManager.GroupOf(SoundBus.Music);
                _source.Play();
                Debug.Log($"[BossMusic] {clip.name} 재생 시작 ({_boss.name})");
            }
            if (!_source.isPlaying)
                return;

            bool over = _boss == null || !_boss.IsAlive || (_player != null && !_player.IsAlive);
            _ended |= over;
            float target = _ended ? 0f : 1f;
            float time = _ended ? fadeOut : fadeIn;
            _fade = Mathf.MoveTowards(_fade, target, time > 0f ? Time.unscaledDeltaTime / time : 1f);
            _source.volume = _fade * volume * SoundManager.BusGain(SoundBus.Music);

            if (_ended && _fade <= 0f && _source.isPlaying)
                _source.Stop();
        }
    }
}
