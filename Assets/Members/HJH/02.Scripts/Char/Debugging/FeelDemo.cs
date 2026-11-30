using System.Collections;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.JJH._02_Scripts.Test;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.KYR._01.Scripts.Player;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public sealed class FeelDemo : MonoBehaviour
    {
        public const string SessionKey = "HJH.FeelDemo";
        private const string ExpandKey = "HJH.StatsHud.ForceExpand";

        private PlayerAgent _player;
        private string _mode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            string mode = UnityEditor.SessionState.GetString(SessionKey, "");
            if (mode == "")
                return;

            var go = new GameObject("FeelDemo");
            DontDestroyOnLoad(go);
            var demo = go.AddComponent<FeelDemo>();
            demo._mode = mode;
            demo.StartCoroutine(demo.Run());
#endif
        }

        private void Update()
        {
            if (_player != null && _player.IsAlive)
                _player.Heal(9999f);
        }

        private IEnumerator Run()
        {
            while (_player == null)
            {
                _player = FindFirstObjectByType<PlayerAgent>();
                yield return null;
            }
            yield return Real(2f);
            yield return _mode == "boss" ? Boss() : Room();
            Debug.Log("[FeelDemo] DONE");
        }

        private IEnumerator Boss()
        {
            float[] cues = { 1.2f, 2.7f, 4.4f, 5.7f, 7.35f, 8.05f, 8.8f, 10.2f };
            int next = 0;
            while (UiFocusService.IsUiFocused)
            {
                var director = FindFirstObjectByType<UnityEngine.Playables.PlayableDirector>();
                if (director != null && next < cues.Length && director.time >= cues[next])
                    Shot($"a{next++}_intro");
                yield return null;
            }

            BossEnemy boss = FindFirstObjectByType<BossEnemy>();
            float max = boss.EnemyData.Health;
            _player.Teleport(boss.transform.position + new Vector3(-7f, 0.2f, -7f));
            yield return Real(0.9f);
            Shot("b1_intro");
            yield return Real(2.5f);

            SetExpanded(true);
            yield return Real(0.4f);
            Shot("b2_stats");
            for (int i = 0; i < 3; i++)
            {
                _player.ApplyDamageTo(boss, 5f);
                yield return Real(0.07f);
                Shot($"h{i}_hit");
                yield return Real(0.5f);
            }
            yield return Real(0.3f);
            SetExpanded(false);

            boss.Health.TakeDamage(boss.Health.CurrentHealth - max * 0.7f);
            yield return Real(0.35f);
            Shot("b3_break");
            yield return Real(1.8f);

            boss.Health.TakeDamage(boss.Health.CurrentHealth - max * 0.45f);
            yield return Real(0.5f);
            Shot("b4_rage");
            yield return Real(1.2f);
            boss.CompletePhaseTransition();
            yield return Real(0.3f);
            Shot("b5_phase2");
            yield return Real(2.5f);

            _player.ApplyDamageTo(boss, 1000000f);
            yield return Real(1.5f);
            Shot("b6_bursts");
            yield return Real(1.2f);
            Shot("b7_finale");
            yield return Real(0.5f);
            Shot("b8_dissolve");
            yield return Real(0.25f);
            Shot("b9_gone");
        }

        private IEnumerator Room()
        {
            var tracker = FindFirstObjectByType<RoomClearTracker>();
            float end = Time.unscaledTime + 60f;
            int killed = 0;
            int visit = 0;

            while (Time.unscaledTime < end && (tracker == null || !tracker.IsCleared))
            {
                AbstractEnemy enemy = FindObjectsByType<AbstractEnemy>(FindObjectsSortMode.None)
                    .Where(e => e.IsAlive)
                    .OrderBy(e => (e.transform.position - _player.transform.position).sqrMagnitude)
                    .FirstOrDefault();
                if (enemy == null)
                {
                    TestEnemySpawner[] spawners = FindObjectsByType<TestEnemySpawner>(FindObjectsSortMode.InstanceID);
                    if (spawners.Length > 0)
                        _player.Teleport(spawners[visit++ % spawners.Length].transform.position + Vector3.up * 0.5f);
                    yield return Real(1.5f);
                    continue;
                }

                if (killed == 0)
                {
                    _player.Teleport(enemy.transform.position + new Vector3(-2.5f, 0.2f, -2.5f));
                    yield return Real(1.2f);
                    Shot("r0_before");
                    yield return Real(0.2f);
                }

                _player.ApplyDamageTo(enemy, 1000000f);
                killed++;
                if (killed == 1)
                {
                    float[] at = { 0.06f, 0.3f, 0.6f, 0.9f };
                    float from = Time.unscaledTime;
                    for (int i = 0; i < at.Length; i++)
                    {
                        while (Time.unscaledTime - from < at[i])
                            yield return null;
                        Shot($"r{i + 1}_death");
                    }
                    yield return Real(1f);
                }
                else if (killed == 3)
                {
                    yield return Real(0.2f);
                    Shot("r5_streak");
                }
                else
                {
                    yield return Real(0.25f);
                }
            }

            Debug.Log($"[FeelDemo] 처치 {killed}, 클리어 {(tracker != null && tracker.IsCleared)}");
            yield return Real(0.45f);
            Shot("r6_clear");
            foreach (AbstractEnemy left in FindObjectsByType<AbstractEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Debug.Log($"[FeelDemo] 남은 적 {left.name} 생존={left.IsAlive} 활성={left.isActiveAndEnabled} 체력={left.Health?.CurrentHealth}");
        }

        private static void SetExpanded(bool on)
        {
#if UNITY_EDITOR
            UnityEditor.EditorPrefs.SetBool(ExpandKey, on);
#endif
        }

        private static WaitForSecondsRealtime Real(float seconds) => new(seconds);

        private static void Shot(string name)
        {
            System.IO.Directory.CreateDirectory("Captures/feel_live");
            ScreenCapture.CaptureScreenshot($"Captures/feel_live/{name}.png");
        }

        private void OnDestroy() => SetExpanded(false);
    }
}
