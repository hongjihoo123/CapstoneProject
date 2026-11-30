using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.TopDown;
using Assets.Members.HJH._02.Scripts.Element;
using Assets.Members.HJH._02.Scripts.UI;
using Assets.Members.JJH._02_Scripts.Test;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.JJH._02_Scripts.ElementsSystem;
using Members.KYR._01.Scripts.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace Assets.Members.HJH._02.Scripts.Char.Character
{
    public sealed class VideoDirector : MonoBehaviour
    {
        public const string ClipKey = "HJH.Video.Clip";
        public const string OutDirKey = "HJH.Video.OutDir";

        public static bool Finished { get; private set; }
        public static bool Running { get; private set; }

        private static readonly string[][] ElementPairs =
        {
            new[] { "Fire/Fire_Fireball", "Fire/Fire_Meteor" },
            new[] { "Water_Wave", "Water_Whirlpool" },
            new[] { "Wind/Wind_Tornado", "Wind/Wind_WindCutter" },
            new[] { "Electric_ChainLightning", "Electric_Thunderbolt" },
            new[] { "Earth_EarthSplitter", "Earth_Earthquake" },
        };

        private PlayerAgent _player;
        private VideoPad _pad;
        private string _clip;
        private int _frames;
        private StreamWriter _marks;
        private bool _casting;
        private float _nextDash;
        private Vector3 _lastPos;
        private float _stuckFor;
        private int _spawnerVisit;

        private float Clock => _frames / 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Finished = false;
            Running = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSpawn()
        {
#if UNITY_EDITOR
            string clip = UnityEditor.SessionState.GetString(ClipKey, "");
            if (clip == "" || Running)
                return;

            var go = new GameObject("VideoDirector");
            DontDestroyOnLoad(go);
            var director = go.AddComponent<VideoDirector>();
            director._clip = clip;
            Running = true;
            Finished = false;
            director.StartCoroutine(director.Run());
#endif
        }

        private void Update()
        {
            _frames++;
            KeepAlive();
            _pad?.Push();
        }

        private IEnumerator Run()
        {
            string dir = "_Video/raw/auto";
#if UNITY_EDITOR
            dir = UnityEditor.SessionState.GetString(OutDirKey, dir);
#endif
            Directory.CreateDirectory(dir);
            _marks = new StreamWriter(Path.Combine(dir, _clip + "_marks.txt"), false);
            Mark("start");

            if (_clip != "menus" && _clip != "boss" && _clip != "bossintro")
            {
                Assets.Members.HJH._02.Scripts.Tutorial.TutorialSession.Abort();
                foreach (var tutorial in FindObjectsByType<Assets.Members.HJH._02.Scripts.Tutorial.TutorialDirector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    Destroy(tutorial.gameObject);
                yield return null;
                UiFocusService.ReleaseAll();
                Time.timeScale = 1f;
            }

            if (_clip == "menus")
            {
                _pad = new VideoPad();
                yield return Menus();
                Mark("end");
                yield return Frames(30);
                Finish();
                yield break;
            }

            while (_player == null)
            {
                _player = FindFirstObjectByType<PlayerAgent>();
                yield return null;
            }

            _pad = new VideoPad();
            yield return Frames(30);
            Mark($"player {_player.transform.position}");
            foreach (AbstractEnemy e in FindObjectsByType<AbstractEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Mark($"enemy {e.name} {e.transform.position} active={e.isActiveAndEnabled} alive={e.IsAlive}");
            foreach (TestEnemySpawner s in FindObjectsByType<TestEnemySpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Mark($"spawner {s.name} {s.transform.position} planned={s.PlannedCount}");

            IEnumerator body = _clip switch
            {
                "combat" => Combat(70f),
                "elements" => Elements(),
                "boss" => Boss(),
                "test" => Combat(15f),
                "shop" => Shop(),
                "hpcarry" => HpCarry(),
                "heal" => HealTest(),
                "bossintro" => ProbeIntro(),
                _ => Idle(5f),
            };
            yield return body;

            Mark("end");
            yield return Frames(30);
            Finish();
        }

        private void Finish()
        {
            if (Finished)
                return;
            _pad?.Dispose();
            _pad = null;
            _marks?.Dispose();
            _marks = null;
            Finished = true;
            Debug.Log($"[VideoDirector] {_clip} 끝 ({Clock:0.0}s)");
        }

        private void OnDestroy() => Finish();

        private void Mark(string what)
        {
            _marks?.WriteLine($"{Clock:0.00}\t{what}");
            _marks?.Flush();
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
                yield return null;
        }

        private IEnumerator Idle(float seconds)
        {
            yield return Frames(Mathf.RoundToInt(seconds * 60f));
        }

        private IEnumerator Combat(float seconds)
        {
            float end = Clock + seconds;
            while (Clock < end)
            {
                Brawl(null, true);
                yield return null;
            }
            _pad.Release();
        }

        private IEnumerator Elements()
        {
            SkillStateModule skills = _player.SkillFsm;
            SkillData q0 = skills.GetSkill(SkillSlotId.Basic1);
            SkillData e0 = skills.GetSkill(SkillSlotId.Basic2);

            foreach (string[] pair in ElementPairs)
            {
                SkillData a = LoadSkill(pair[0]);
                SkillData b = LoadSkill(pair[1]);
                if (a == null || b == null)
                    continue;

                skills.Equip(SkillSlotId.Basic1, a);
                skills.Equip(SkillSlotId.Basic2, b);
                Mark("element " + pair[0]);

                yield return FightFor(1.0f);
                yield return CastAndFight(SkillSlotId.Basic1, 2.2f);
                yield return CastAndFight(SkillSlotId.Basic2, 2.6f);
            }

            skills.Equip(SkillSlotId.Basic1, q0);
            skills.Equip(SkillSlotId.Basic2, e0);
            _pad.Release();
        }

        private IEnumerator FightFor(float seconds)
        {
            float end = Clock + seconds;
            while (Clock < end)
            {
                Brawl(null, false);
                yield return null;
            }
        }

        private IEnumerator CastAndFight(SkillSlotId slot, float after)
        {
            StartCoroutine(Cast(slot));
            yield return FightFor(after);
        }

        private IEnumerator Boss()
        {
            yield return Frames(60);
            Mark("intro");
            while (UiFocusService.IsUiFocused)
                yield return null;
            Mark("fight");

            BossEnemy boss = FindFirstObjectByType<BossEnemy>();
            if (boss == null)
            {
                Mark("no boss");
                yield break;
            }

            _bossMode = true;
            Vector3 front = _player.transform.position - boss.transform.position;
            front.y = 0f;
            _bossFront = front.sqrMagnitude > 0.01f ? front.normalized : -boss.transform.forward;
            Mark($"boss front {_bossFront}");
            float max = boss.EnemyData.Health;
            float start = Clock;
            const float fightLength = 55f;
            float nextAssist = Clock + 1f;
            bool forcedPhase = false;

            while (boss != null && boss.IsAlive)
            {
                Brawl(boss, true);
                float t = Clock - start;
                if (Clock >= nextAssist)
                {
                    nextAssist = Clock + 1f;
                    float want = Mathf.Max(0.02f, 1f - t / fightLength) * max;
                    float hp = boss.Health.CurrentHealth;
                    if (hp > want)
                        _player.ApplyDamageTo(boss, Mathf.Min(hp - want, max * 0.06f));
                }
                if (t < fightLength && boss.Health is global::Members.JJH._02_Scripts.Agents.Modules.AgentHealth health)
                {
                    float floor = Mathf.Max(0.03f, 0.95f - t / fightLength) * max;
                    if (health.CurrentHealth < floor)
                        health.CurrentHealth = floor;
                }
                if (!forcedPhase && t > fightLength + 15f)
                {
                    forcedPhase = true;
                    Mark("force phase");
                    boss.CompletePhaseTransition();
                }
                if (t > fightLength + 40f)
                {
                    Mark("boss timeout");
                    break;
                }
                yield return null;
            }

            _pad.Release();
            Mark($"boss down (min front dot {_maxBehind:0.00})");
            yield return Frames(60 * 16);
        }

        private static IEnumerator Seconds(float s) => Frames(Mathf.RoundToInt(s * 60f));

        private IEnumerator Menus()
        {
            MainMenuScreen menu;
            while ((menu = FindFirstObjectByType<MainMenuScreen>()) == null)
                yield return null;
            Mark("main menu");
            yield return Seconds(2.5f);
            menu.DebugAnswer(false);
            yield return Seconds(1.6f);
            menu.SetFocus(1);
            yield return Seconds(0.7f);
            menu.SetFocus(0);
            yield return Seconds(0.9f);
            menu.DebugStartGame();

            CharacterPickScreen pick;
            while ((pick = FindFirstObjectByType<CharacterPickScreen>()) == null)
                yield return null;
            Mark("pick");
            yield return Seconds(2.5f);
            pick.SelectCharacter(1);
            yield return Seconds(1.6f);
            pick.SelectCharacter(2);
            yield return Seconds(1.6f);
            pick.SelectCharacter(0);
            yield return Seconds(1.5f);
            pick.SelectSkill(1);
            yield return Seconds(1.4f);
            pick.SelectSkill(0);
            yield return Seconds(1.4f);
            pick.OpenOutUpgrade();
            Mark("skill tree");
            yield return Seconds(2.5f);
            if (SkillTreeScreen.Current != null)
            {
                SkillTreeScreen.Current.ShowNextRecommended();
                yield return Seconds(2.5f);
                SkillTreeScreen.Current.ShowNextRecommended();
                yield return Seconds(2.0f);
                SkillTreeScreen.Current.Close();
            }
            yield return Seconds(1.2f);
            pick.Confirm();
            Mark("confirm");

            while ((_player = FindFirstObjectByType<PlayerAgent>()) == null)
                yield return null;
            Mark("map");
            yield return Seconds(4f);
        }

        private IEnumerator ProbeIntro()
        {
            var intro = FindFirstObjectByType<global::Members.JJH._02_Scripts.UI.Timelines.BossIntroTimeline>(FindObjectsInactive.Include);
            var director = intro != null ? intro.GetComponent<UnityEngine.Playables.PlayableDirector>() : null;
            var brain = FindFirstObjectByType<Unity.Cinemachine.CinemachineBrain>();
            Mark($"intro={(intro != null ? intro.name + " active=" + intro.isActiveAndEnabled : "none")} director={(director != null ? director.playableAsset?.name : "none")} brains={FindObjectsByType<Unity.Cinemachine.CinemachineBrain>(FindObjectsSortMode.None).Length}");
            for (int i = 0; i < 13; i++)
            {
                Camera cam = Camera.main;
                string bound = "-";
                if (director != null && director.playableAsset is UnityEngine.Timeline.TimelineAsset tl)
                    foreach (var track in tl.GetOutputTracks())
                        if (track is Unity.Cinemachine.CinemachineTrack)
                            bound = director.GetGenericBinding(track)?.ToString() ?? "null";
                Mark($"t={i} state={director?.state} time={director?.time:0.00} timeScale={Time.timeScale} brainEnabled={brain?.enabled} active={(brain != null && brain.ActiveVirtualCamera != null ? brain.ActiveVirtualCamera.Name : "none")} camPos={(cam != null ? cam.transform.position.ToString() : "none")} trackBinding={bound} uiFocus={UiFocusService.IsUiFocused}");
                yield return Seconds(1f);
            }
        }

        private IEnumerator HealTest()
        {
            var shrine = FindFirstObjectByType<Assets.Members.HJH._02.Scripts.Quest.HealShrine>();
            if (shrine == null)
            {
                Mark("no shrine");
                yield break;
            }

            var currency = global::Members.KYR._01.Scripts.Currency.GameBootstrap.Currency;
            currency?.Add(global::Members.KYR._01.Scripts.Currency.CurrencyType.RunGold, 30);
            _player.Health.ApplyDamage(_player.Health.MaxHealth * 0.5f);
            Vector3 from = shrine.transform.position + shrine.transform.forward * 5f;
            if (UnityEngine.AI.NavMesh.SamplePosition(from, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                from = hit.position;
            _player.Teleport(from + Vector3.up * 0.3f);
            yield return Seconds(1f);

            float end = Clock + 4f;
            while (Clock < end && !shrine.PlayerNear)
            {
                _pad.SetMove(shrine.transform.position - _player.transform.position, Camera.main);
                yield return null;
            }
            _pad.Release();
            yield return Seconds(1f);
            Mark($"before hp={_player.Health.CurrentHealth} gold={currency?.Get(global::Members.KYR._01.Scripts.Currency.CurrencyType.RunGold)} near={shrine.PlayerNear}");
            yield return Tap(Key.F);
            yield return Seconds(1.5f);
            Mark($"after1 hp={_player.Health.CurrentHealth} gold={currency?.Get(global::Members.KYR._01.Scripts.Currency.CurrencyType.RunGold)}");
            currency?.Add(global::Members.KYR._01.Scripts.Currency.CurrencyType.RunGold, 100);
            yield return Tap(Key.F);
            yield return Seconds(1.5f);
            Mark($"after2 hp={_player.Health.CurrentHealth} gold={currency?.Get(global::Members.KYR._01.Scripts.Currency.CurrencyType.RunGold)}");
            yield return Tap(Key.F);
            yield return Seconds(1.5f);
        }

        private IEnumerator HpCarry()
        {
            _player.Health.ApplyDamage(_player.Health.MaxHealth * 0.4f);
            yield return Seconds(1f);
            Mark($"before load hp={_player.Health.CurrentHealth}/{_player.Health.MaxHealth}");
            _player = null;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Map_Shop");
            while ((_player = FindFirstObjectByType<PlayerAgent>()) == null)
                yield return null;
            yield return Seconds(1.5f);
            Mark($"after load hp={_player.Health.CurrentHealth}/{_player.Health.MaxHealth}");
        }

        private IEnumerator Shop()
        {
            ComboLoadout.BeginRun();
            ComboBindStation station = FindFirstObjectByType<ComboBindStation>();
            if (station == null)
            {
                Mark("no station");
                yield break;
            }

            Vector3 at = station.transform.position;
            Vector3 from = at + new Vector3(-5f, 0f, -4f);
            if (UnityEngine.AI.NavMesh.SamplePosition(from, out UnityEngine.AI.NavMeshHit hit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                from = hit.position;
            _player.Teleport(from + Vector3.up * 0.3f);
            Mark("shop start");
            yield return Seconds(1.2f);

            float walkEnd = Clock + 3.5f;
            while (Clock < walkEnd)
            {
                Vector3 to = at - _player.transform.position;
                to.y = 0f;
                if (to.magnitude < 1.6f)
                    break;
                _pad.SetMove(to, Camera.main);
                yield return null;
            }
            _pad.Release();
            yield return Seconds(0.8f);
            yield return Tap(Key.F);
            yield return Seconds(1.6f);

            ComboBindPanel panel = ComboBindPanel.Current;
            if (panel == null)
            {
                Mark("panel not open, opening directly");
                station.Open();
                yield return Seconds(1.2f);
                panel = ComboBindPanel.Current;
            }
            if (panel != null)
            {
                Mark("panel");
                foreach (ElementType e in new[] { ElementType.Fire, ElementType.Water, ElementType.Electric })
                {
                    panel.Add(e);
                    yield return Seconds(1.2f);
                }
                panel.Add(ElementType.Wind);
                yield return Seconds(1.0f);
                panel.RemoveLast();
                yield return Seconds(1.0f);
                panel.Add(ElementType.Earth);
                yield return Seconds(2.2f);
                panel.Save();
                Mark("saved");
                yield return Seconds(2.0f);
                if (ComboBindPanel.Current != null)
                    ComboBindPanel.Current.Close();
            }
            yield return Seconds(2.0f);
        }

        private bool _bossMode;
        private Vector3 _bossFront = Vector3.back;
        private float _maxBehind = 1f;
        private bool _bossWasCasting;
        private float _dodgeAt = -1f;
        private float _arcAngle;
        private float _nextArcPick;
        private global::Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.AbstractEnemySkill[] _bossSkills;

        private bool BossCasting(AbstractEnemy boss, out bool transition)
        {
            transition = false;
            _bossSkills ??= boss.GetComponentsInChildren<global::Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.AbstractEnemySkill>(true);
            bool any = false;
            foreach (var skill in _bossSkills)
            {
                if (skill == null || !skill.IsUsing)
                    continue;
                any = true;
                if (skill is global::Members.JJH._02_Scripts.Agents.Enemies.SkillSystem.Skills.BossSkills.BossPhaseTransitionSkill)
                    transition = true;
            }
            return any;
        }

        private Vector3 BossMove(AbstractEnemy boss, Vector3 me, out bool dodgeNow)
        {
            dodgeNow = false;
            Vector3 center = boss.transform.position;
            Vector3 forward = _bossFront;
            Vector3 side = Vector3.Cross(Vector3.up, forward);

            Vector3 rel = me - center;
            rel.y = 0f;
            float frontDot = rel.sqrMagnitude > 0.01f ? Vector3.Dot(rel.normalized, forward) : 1f;
            _maxBehind = Mathf.Min(_maxBehind, frontDot);

            bool casting = BossCasting(boss, out bool transition);
            if (casting && !_bossWasCasting)
            {
                _dodgeAt = Time.time + UnityEngine.Random.Range(0.25f, 0.45f);
                _arcAngle = _arcAngle >= 0f ? -UnityEngine.Random.Range(25f, 40f) : UnityEngine.Random.Range(25f, 40f);
                Mark(transition ? "boss transition" : "boss skill");
            }
            _bossWasCasting = casting;
            if (_dodgeAt > 0f && Time.time >= _dodgeAt)
            {
                _dodgeAt = -1f;
                dodgeNow = true;
            }

            if (!casting && Time.time >= _nextArcPick)
            {
                _arcAngle = Mathf.Clamp(_arcAngle + UnityEngine.Random.Range(-18f, 18f), -40f, 40f);
                _nextArcPick = Time.time + UnityEngine.Random.Range(0.8f, 1.6f);
            }

            _arcAngle = Mathf.Clamp(_arcAngle, -35f, 35f);
            float distance = transition ? 9f : 9.5f;
            Vector3 desired = center + Quaternion.Euler(0f, _arcAngle, 0f) * forward * distance;
            if (transition)
                desired = center + forward * 7f + side * (_arcAngle >= 0f ? 6.5f : -6.5f);
            if (frontDot < 0.55f)
            {
                float sideSign = Vector3.Dot(rel, side) >= 0f ? 1f : -1f;
                desired = center + (forward * 0.6f + side * sideSign * 0.8f).normalized * 10f;
            }

            Vector3 to = desired - me;
            to.y = 0f;
            return to.magnitude < 0.8f ? Vector3.zero : to;
        }

        private AbstractEnemy _target;
        private float _retargetAt;
        private Vector3 _cursor;
        private bool _hasCursor;
        private Vector3 _moveDir;
        private float _nextMovePick;
        private bool _firing;
        private float _nextFireToggle;
        private float _noiseSeed = 17.3f;
        private float _nextSpawn;

        private void KeepAlive()
        {
            if (_player == null || !_player.IsAlive || _player.Health == null)
                return;
            float max = _player.Health.MaxHealth;
            float hp = _player.Health.CurrentHealth;
            if (_bossMode)
            {
                if (hp < max * 0.45f)
                    _player.Health.CurrentHealth = max * 0.55f;
                if (_player.Health.CurrentShield < 20f)
                    _player.AddShield(30f - _player.Health.CurrentShield);
                return;
            }
            if (hp < max * 0.25f)
                _player.Heal(max * 0.25f - hp);
            else if (hp < max * 0.5f)
                _player.Heal(max * 0.12f * Time.deltaTime);
        }

        private void Brawl(AbstractEnemy forced, bool useSkills)
        {
            Vector3 me = _player.transform.position;
            Camera cam = Camera.main;
            AbstractEnemy target = PickTarget(forced, me);

            if (target == null)
            {
                _firing = false;
                _pad.Fire = false;
                WalkToSpawner(me, cam);
                return;
            }

            Vector3 to3 = target.transform.position - me;
            to3.y = 0f;
            float dist = to3.magnitude;
            Vector3 dir = dist > 0.01f ? to3 / dist : Vector3.forward;

            float t = Time.time;
            Vector3 wobble = new Vector3(Mathf.PerlinNoise(t * 0.9f, _noiseSeed) - 0.5f, 0f, Mathf.PerlinNoise(_noiseSeed, t * 0.9f) - 0.5f) * 1.6f;
            Vector3 desired = target.transform.position + Vector3.up + wobble;
            if (!_hasCursor)
            {
                _cursor = me + dir * 4f + Vector3.up;
                _hasCursor = true;
            }
            _cursor = Vector3.Lerp(_cursor, desired, 1f - Mathf.Exp(-6f * Time.deltaTime));
            TopDownAimController.ScriptedAimPoint = _cursor;
            if (cam != null)
                _pad.MousePosition = cam.WorldToScreenPoint(_cursor);

            float want = forced != null ? 9f : 7f;
            float moved = (me - _lastPos).magnitude;
            _lastPos = me;
            _stuckFor = _moveDir.sqrMagnitude > 0.01f && moved < 0.01f ? _stuckFor + Time.deltaTime : 0f;
            bool bossDodge = false;
            if (_bossMode && forced != null)
            {
                _moveDir = BossMove(forced, me, out bossDodge);
            }
            else if (t >= _nextMovePick || _stuckFor > 0.4f)
            {
                _stuckFor = 0f;
                _moveDir = ChooseMove(dir, dist, want);
                _nextMovePick = t + UnityEngine.Random.Range(0.5f, 1.4f);
            }
            _pad.SetMove(_moveDir, cam);
            if (bossDodge && !_casting)
            {
                _nextDash = t + UnityEngine.Random.Range(3f, 5f);
                StartCoroutine(Tap(Key.Space));
                return;
            }

            bool aimedClose = Vector3.Distance(new Vector3(_cursor.x, 0f, _cursor.z), new Vector3(target.transform.position.x, 0f, target.transform.position.z)) < 2.5f;
            if (t >= _nextFireToggle)
            {
                _firing = !_firing;
                _nextFireToggle = t + (_firing ? UnityEngine.Random.Range(0.8f, 2.2f) : UnityEngine.Random.Range(0.15f, 0.5f));
            }
            _pad.Fire = !_casting && _firing && aimedClose && dist < 15f;

            if (!useSkills || _casting)
                return;

            if (t >= _nextDash && (dist < 3.5f || (!_bossMode && UnityEngine.Random.value < 0.004f)))
            {
                _nextDash = t + UnityEngine.Random.Range(4f, 8f);
                _moveDir = dist < 3.5f ? -dir : _moveDir;
                _pad.SetMove(_moveDir, cam);
                StartCoroutine(Tap(Key.Space));
                return;
            }

            if (!aimedClose || dist > 13f)
                return;

            SkillSlotId? slot = ChooseSkill(out bool finisher);
            if (slot != null)
                StartCoroutine(finisher ? Finisher(slot.Value) : Cast(slot.Value));
        }

        private AbstractEnemy PickTarget(AbstractEnemy forced, Vector3 me)
        {
            if (forced != null && forced.IsAlive)
                return forced;
            bool valid = _target != null && _target.IsAlive && _target.isActiveAndEnabled
                && (_target.transform.position - me).sqrMagnitude < 18f * 18f;
            if (!valid || Time.time >= _retargetAt)
            {
                AbstractEnemy nearest = NearestEnemy();
                if (!valid || (nearest != null && (nearest.transform.position - me).sqrMagnitude < (_target.transform.position - me).sqrMagnitude * 0.5f))
                    _target = nearest;
                _retargetAt = Time.time + UnityEngine.Random.Range(2f, 4f);
            }
            return _target != null && _target.IsAlive ? _target : null;
        }

        private static Vector3 ChooseMove(Vector3 dir, float dist, float want)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (UnityEngine.Random.value < 0.5f ? 1f : -1f);
            float roll = UnityEngine.Random.value;
            Vector3 move;
            if (dist > want + 3f)
                move = roll < 0.75f ? dir + side * 0.4f : side;
            else if (dist < want - 2.5f)
                move = roll < 0.7f ? -dir + side * 0.5f : side;
            else if (roll < 0.18f)
                move = Vector3.zero;
            else
                move = side + dir * UnityEngine.Random.Range(-0.4f, 0.4f);
            if (move.sqrMagnitude < 0.01f)
                return Vector3.zero;
            return Quaternion.Euler(0f, UnityEngine.Random.Range(-20f, 20f), 0f) * move.normalized;
        }

        private void WalkToSpawner(Vector3 me, Camera cam)
        {
            TestEnemySpawner[] spawners = FindObjectsByType<TestEnemySpawner>(FindObjectsSortMode.InstanceID);
            if (spawners.Length == 0)
            {
                _pad.Release();
                return;
            }

            TestEnemySpawner spawner = spawners[_spawnerVisit % spawners.Length];
            Vector3 to = spawner.transform.position - me;
            to.y = 0f;
            if (to.magnitude > 30f)
            {
                Vector3 spot = spawner.transform.position + new Vector3(-6f, 0f, -6f);
                if (UnityEngine.AI.NavMesh.SamplePosition(spot, out UnityEngine.AI.NavMeshHit hit, 8f, UnityEngine.AI.NavMesh.AllAreas))
                    spot = hit.position;
                _player.Teleport(spot + Vector3.up * 0.3f);
                Mark($"cut teleport spawner → {spot}");
                return;
            }

            if (to.magnitude < 9f && Time.time >= _nextSpawn)
            {
                spawner.SpawnEnemies();
                Mark("respawn");
                _spawnerVisit++;
                _nextSpawn = Time.time + 3f;
            }

            Vector3 look = me + to.normalized * 5f + Vector3.up;
            _cursor = _hasCursor ? Vector3.Lerp(_cursor, look, 1f - Mathf.Exp(-4f * Time.deltaTime)) : look;
            _hasCursor = true;
            TopDownAimController.ScriptedAimPoint = _cursor;
            if (cam != null)
                _pad.MousePosition = cam.WorldToScreenPoint(_cursor);
            _pad.SetMove(to, cam);
        }

        private float _nextSkill;

        private SkillSlotId? ChooseSkill(out bool finisher)
        {
            finisher = false;
            if (Time.time < _nextSkill)
                return null;

            SkillStateModule skills = _player.SkillFsm;
            ElementComboChain chain = FindFirstObjectByType<ElementComboChain>();

            if (chain != null && chain.Stock.Count > 0 && !chain.IsArmed && Ready(skills, SkillSlotId.Ultimate))
            {
                finisher = true;
                return Pick(SkillSlotId.Ultimate);
            }

            if (chain != null && chain.TryGetNext(out ElementType next, out _, out _))
            {
                foreach (SkillSlotId s in SkillSlots.All)
                {
                    if (s == SkillSlotId.Dash || !Ready(skills, s))
                        continue;
                    SkillData data = skills.GetSkill(s);
                    if (data != null && data.TryGetElement(out ElementType e) && e.Equals(next))
                        return Pick(s);
                }
            }

            SkillSlotId[] order = { SkillSlotId.Weapon, SkillSlotId.Basic1, SkillSlotId.Basic2, SkillSlotId.Ultimate };
            foreach (SkillSlotId s in order.OrderBy(_ => UnityEngine.Random.value))
            {
                if (Ready(skills, s))
                    return Pick(s);
            }
            return null;
        }

        private SkillSlotId Pick(SkillSlotId slot)
        {
            _nextSkill = Time.time + UnityEngine.Random.Range(1.6f, 3.2f);
            return slot;
        }

        private static bool Ready(SkillStateModule skills, SkillSlotId slot)
        {
            if (skills.GetSkill(slot) == null || skills.GetLockRemaining(slot) > 0f)
                return false;
            return skills.GetMaxCharges(slot) > 1 ? skills.GetCharges(slot) > 0 : skills.GetCooldownRemaining(slot) <= 0f;
        }

        private IEnumerator Finisher(SkillSlotId slot)
        {
            _casting = true;
            Mark("finisher");
            yield return Tap(Key.C);
            yield return Frames(18);
            _casting = false;
            yield return Cast(slot);
        }

        private IEnumerator Cast(SkillSlotId slot)
        {
            _casting = true;
            _pad.Fire = false;
            Mark("skill " + slot);
            if (slot == SkillSlotId.Dash)
            {
                yield return Tap(Key.Space);
            }
            else
            {
                _pad.SetSlot(slot, true);
                yield return Frames(SkillSlots.CastsOnPress(slot) ? 3 : UnityEngine.Random.Range(16, 36));
                _pad.SetSlot(slot, false);
                yield return Frames(6);
            }
            _casting = false;
        }

        private IEnumerator Tap(Key key)
        {
            _pad.SetKey(key, true);
            yield return Frames(3);
            _pad.SetKey(key, false);
        }

        private AbstractEnemy NearestEnemy()
        {
            Vector3 me = _player.transform.position;
            AbstractEnemy best = null;
            float bestD = float.MaxValue;
            foreach (AbstractEnemy e in FindObjectsByType<AbstractEnemy>(FindObjectsSortMode.None))
            {
                if (e == null || !e.IsAlive || !e.isActiveAndEnabled)
                    continue;
                float d = (e.transform.position - me).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        private static SkillData LoadSkill(string path)
        {
#if UNITY_EDITOR
            var data = UnityEditor.AssetDatabase.LoadAssetAtPath<SkillData>($"Assets/Members/HJH/05.Data/Skill/Element/{path}.asset");
            if (data == null)
                Debug.LogWarning("[VideoDirector] 스킬 없음: " + path);
            return data;
#else
            return null;
#endif
        }
    }

    internal sealed class VideoPad : IDisposable
    {
        private readonly Keyboard _keyboard;
        private readonly Mouse _mouse;
        private readonly HashSet<Key> _keys = new();
        private readonly HashSet<Key> _moveKeys = new();
        private readonly List<InputDevice> _disabled = new();
        private readonly InputSettings _originalSettings;
        private readonly InputSettings _settings;
        private bool _right;

        public bool Fire { get; set; }
        public Vector2 MousePosition { get; set; }

        public VideoPad()
        {
            _originalSettings = InputSystem.settings;
            _settings = Object.Instantiate(_originalSettings);
            _settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings = _settings;

            foreach (InputDevice device in InputSystem.devices.ToArray())
            {
                if ((device is Keyboard || device is Mouse) && device.enabled)
                {
                    InputSystem.DisableDevice(device);
                    _disabled.Add(device);
                }
            }

            _keyboard = InputSystem.AddDevice<Keyboard>("VideoKeyboard");
            _mouse = InputSystem.AddDevice<Mouse>("VideoMouse");
            _keyboard.MakeCurrent();
            _mouse.MakeCurrent();
            MousePosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        public void SetKey(Key key, bool down)
        {
            if (down) _keys.Add(key);
            else _keys.Remove(key);
        }

        public void SetSlot(SkillSlotId slot, bool down)
        {
            switch (slot)
            {
                case SkillSlotId.Weapon: _right = down; break;
                case SkillSlotId.Ultimate: SetKey(Key.R, down); break;
                case SkillSlotId.Basic1: SetKey(Key.Q, down); break;
                case SkillSlotId.Basic2: SetKey(Key.E, down); break;
                case SkillSlotId.Dash: SetKey(Key.Space, down); break;
            }
        }

        public void SetMove(Vector3 world, Camera cam)
        {
            _moveKeys.Clear();
            world.y = 0f;
            if (world.sqrMagnitude < 0.01f || cam == null)
                return;

            Vector3 right = cam.transform.right;
            Vector3 forward = cam.transform.forward;
            right.y = 0f;
            forward.y = 0f;
            world.Normalize();
            float x = Vector3.Dot(world, right.normalized);
            float y = Vector3.Dot(world, forward.normalized);
            if (y > 0.38f) _moveKeys.Add(Key.W);
            if (y < -0.38f) _moveKeys.Add(Key.S);
            if (x > 0.38f) _moveKeys.Add(Key.D);
            if (x < -0.38f) _moveKeys.Add(Key.A);
        }

        public void Release()
        {
            _keys.Clear();
            _moveKeys.Clear();
            _right = false;
            Fire = false;
        }

        public void Push()
        {
            if (_keyboard == null || !_keyboard.added)
                return;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(_keys.Concat(_moveKeys).ToArray()));
            MouseState mouse = new MouseState { position = MousePosition }
                .WithButton(MouseButton.Left, Fire)
                .WithButton(MouseButton.Right, _right);
            InputSystem.QueueStateEvent(_mouse, mouse);
        }

        public void Dispose()
        {
            TopDownAimController.ScriptedAimPoint = null;
            if (_keyboard != null && _keyboard.added) InputSystem.RemoveDevice(_keyboard);
            if (_mouse != null && _mouse.added) InputSystem.RemoveDevice(_mouse);
            foreach (InputDevice device in _disabled)
            {
                if (device.added)
                    InputSystem.EnableDevice(device);
            }
            _disabled.Clear();
            InputSystem.settings = _originalSettings;
            Object.Destroy(_settings);
        }
    }
}
