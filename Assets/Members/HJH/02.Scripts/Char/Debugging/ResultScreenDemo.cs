using Assets.Members.HJH._02.Scripts.UI;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public sealed class ResultScreenDemo : MonoBehaviour
    {
        public const string SessionKey = "HJH.ResultScreenDemo";

        private bool _boss;
        private bool _hit;
        private bool _finished;
        private float _start;
        private float _readyAt = -1f;
        private float _hitAt;
        private int _shot;
        private bool _prepared;
        private bool _lockLogged;

        private static readonly float[] ShotTimes = { 1.4f, 2.6f, 3.5f, 6.8f };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            string mode = UnityEditor.SessionState.GetString(SessionKey, "");
            if (mode == "")
                return;

            var go = new GameObject("ResultScreenDemo");
            DontDestroyOnLoad(go);
            var demo = go.AddComponent<ResultScreenDemo>();
            demo._boss = mode == "boss";
            demo._start = Time.unscaledTime;
#endif
        }

        private void Update()
        {
            if (_finished)
                return;

            float t = Time.unscaledTime - _start;
            PlayerAgent player = FindFirstObjectByType<PlayerAgent>();

            if (!_hit)
            {
                if (t < 2f || player == null)
                    return;

                BossEnemy boss = FindFirstObjectByType<BossEnemy>();
                if (boss == null)
                {
                    Debug.LogError("[ResultDemo] 씬에 보스가 없습니다.");
                    _finished = true;
                    return;
                }

                if (_boss && UiFocusService.IsUiFocused)
                {
                    if (!_lockLogged)
                    {
                        _lockLogged = true;
                        Debug.Log($"[ResultDemo] 인트로 중 t={t:0.0} 조작가능={player.ControlFsm.IsGameplayAlive}");
                        Shoot("intro");
                    }
                    return;
                }

                if (_boss && !_prepared)
                {
                    _prepared = true;
                    _start = Time.unscaledTime - 2f;
                    Debug.Log($"[ResultDemo] 인트로 끝 t={t:0.0} 조작가능={player.ControlFsm.IsGameplayAlive} 커서={Cursor.lockState}");
                    boss.Health.TakeDamage(boss.Health.CurrentHealth * 0.6f);
                    return;
                }

                if (_boss)
                    boss.CompletePhaseTransition();
                if (t < 5f)
                    return;

                _hit = true;
                _hitAt = Time.unscaledTime;
                player.ApplyDamageTo(boss, _boss ? 100f : 777f);
                if (_boss)
                    player.ApplyDamageTo(boss, 1000000f);
                else
                    player.TakeDamage(999999f, null);
                Debug.Log($"[ResultDemo] total={RunStats.TotalDamage} max={RunStats.MaxHit}");
                return;
            }

            if (_shot < ShotTimes.Length && Time.unscaledTime - _hitAt >= ShotTimes[_shot])
                Shoot($"t{_shot++}");

            var death = FindFirstObjectByType<DeathOverlay>();
            var clear = FindFirstObjectByType<BossClearOverlay>();
            bool ready = _boss ? clear != null && clear.IsReady : death != null && death.IsShown;
            if (!ready)
                return;

            if (_readyAt < 0f)
                _readyAt = Time.unscaledTime;
            if (Time.unscaledTime - _readyAt < 3f)
                return;

            _finished = true;
            Shoot("ready");
            StartCoroutine(Leave(death, clear));
        }

        private void Shoot(string label)
        {
            System.IO.Directory.CreateDirectory("Captures/result_live");
            ScreenCapture.CaptureScreenshot($"Captures/result_live/{(_boss ? "boss" : "death")}_{label}.png");
        }

        private System.Collections.IEnumerator Leave(DeathOverlay death, BossClearOverlay clear)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log($"[ResultDemo] 버튼 누름 (씬 {SceneManager.GetActiveScene().name})");
            if (_boss)
                clear.DebugGoToMenu();
            else
                death.DebugGoToMenu();
        }
    }
}
