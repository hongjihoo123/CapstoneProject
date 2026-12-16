using System.Collections;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.Quest;
using Assets.Members.HJH._02.Scripts.Tutorial;
using Members.JJH._02_Scripts.Agents.Enemies;
using Members.JJH._02_Scripts.ElementsSystem;
using Members.KYR._01.Scripts.Player;
using RobotWeapons;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Assets.Members.HJH.TEST.FireElement
{
    public sealed class FireElementRig : MonoBehaviour
    {
        public const int Cap = 5;
        private const float BlastRadius = 3.2f;
        private const float TargetHealth = 800f;

        private static readonly string[,] Names =
        {
            { "깊은 화상", "불꽃 환류" },
            { "번지는 불", "불티" },
            { "불바다", "연쇄 폭발" },
        };

        private readonly bool[,] _on = new bool[3, 2];
        private readonly List<GameObject> _targets = new();
        private PlayerAgent _player;
        private ElementSkillBase _fireball;
        private ElementSkillBase _flame;

        public bool GameMode { get; private set; }

        public bool Has(int tier, int side) => _on[tier, side];
        public PlayerAgent Player => _player;
        public ISkillContext Context => _player != null && _player.SkillFsm != null ? _player.SkillFsm.Context : null;
        public ElementSkillBase Fireball => _fireball;

        private void OnEnable() => ElementSkillCast.TargetHit += OnTargetHit;
        private void OnDisable()
        {
            ElementSkillCast.TargetHit -= OnTargetHit;
            Assets.Members.HJH._02.Scripts.Element.Upgrade.SkillTreeProgress.Changed -= ReadLearnedNodes;
        }

        private IEnumerator Start()
        {
            GameMode = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != FireTestBoot.SceneName;
            if (GameMode)
            {
                ReadLearnedNodes();
                Assets.Members.HJH._02.Scripts.Element.Upgrade.SkillTreeProgress.Changed += ReadLearnedNodes;
                float wait = Time.unscaledTime + 15f;
                while (Time.unscaledTime < wait && _player == null)
                {
                    _player = FindFirstObjectByType<PlayerAgent>();
                    yield return null;
                }
                if (_player == null)
                    Destroy(gameObject);
                yield break;
            }

            _fireball = FireTestAssets.Load<ElementSkillBase>(FireTestAssets.FireballPath);
            _flame = FireTestAssets.Load<ElementSkillBase>(FireTestAssets.FlameThrowerPath);

            float until = Time.unscaledTime + 15f;
            while (Time.unscaledTime < until)
            {
                _player = FindFirstObjectByType<PlayerAgent>();
                if (_player != null && _player.SkillFsm != null && _player.SkillFsm.Context != null)
                    break;
                yield return null;
            }
            if (_player == null)
            {
                Debug.LogError("[FireTest] 플레이어를 찾지 못했습니다.");
                yield break;
            }

            for (int i = 0; i < 3; i++)
                yield return null;

            StartCoroutine(QuietCommonHit());

            if (_fireball != null)
                _player.SkillFsm.Equip(SkillSlotId.Basic1, _fireball);
            if (_flame != null)
                _player.SkillFsm.Equip(SkillSlotId.Basic2, _flame);

            bool fromTree = LoadPickedNodes();
            if (!fromTree)
            {
                _on[0, 0] = true;
                _on[1, 1] = true;
                _on[2, 0] = true;
            }
            SpawnTargets();
            Debug.Log("[FireTest] 준비 완료. F1~F6 노드 토글, F7 허수아비 다시, F8 가장 가까운 화상 적 처치");

#if UNITY_EDITOR
            if (System.IO.File.Exists("Captures/_fire_preview.txt"))
                StartCoroutine(FireTestPreview.Run(this));
            else if (System.IO.File.Exists("Captures/_fire_demo.txt"))
            {
                System.IO.File.Delete("Captures/_fire_demo.txt");
                StartCoroutine(FireTestDemo.Run(this));
            }
#endif
        }

        private void ReadLearnedNodes() => LoadPickedNodes(true);

        private bool LoadPickedNodes() => LoadPickedNodes(false);

        private bool LoadPickedNodes(bool game)
        {
            FireElementKit kit = FireElementKit.Instance;
            var tree = kit != null ? kit.tree : null;
            if (tree == null)
                tree = FireTestAssets.Load<global::Members.KYR._01.Scripts.Enchant.So.EnchantTree>(FireTestAssets.TreePath);
            if (tree == null || tree.FindNode("fire_1a") == null)
                return false;
            if (!game && !FireTestRoute.CameFromPick)
                return false;

            for (int tier = 0; tier < 3; tier++)
                for (int side = 0; side < 2; side++)
                {
                    var node = tree.FindNode($"fire_{tier + 1}{(side == 0 ? 'a' : 'b')}");
                    _on[tier, side] = node != null && Assets.Members.HJH._02.Scripts.Element.Upgrade.SkillTreeProgress.Rank(tree, node) > 0;
                }
            return true;
        }

        private string PickedSummary()
        {
            var picked = new List<string>();
            for (int tier = 0; tier < 3; tier++)
                for (int side = 0; side < 2; side++)
                    if (_on[tier, side])
                        picked.Add(Names[tier, side]);
            return picked.Count > 0 ? string.Join(", ", picked) : "없음";
        }

        private const System.Reflection.BindingFlags Private =System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;

        /// <summary>
        /// 흰 링과 푸른 번쩍임의 정체는 게임 공통 연출이다 (MuteImpactPresentation 참고).
        /// 스킬이 아닌 피해(화상 틱, 폭발)는 CombatFeedback이 FX_Hit(Sparks/Flare/Flash)을 띄우고,
        /// 스킬 적중·강타·처치는 FX_HitFlare 링을 띄운다. 적 몸 번쩍임(HitFlash)과 FX_Hit 색은
        /// 캐릭터의 HitColor(푸른 계열)를 따른다. 처치 때는 공통 폭발 연기(kill burst)와
        /// 강한 처치 화면 번쩍임(strongKill impact frame)도 나온다. 이 씬에서만 모두 끈다.
        /// </summary>
        private IEnumerator QuietCommonHit()
        {
            System.Type type = typeof(CombatFeedback);
            System.Reflection.FieldInfo particles = type.GetField("_hitParticles", Private);
            System.Reflection.FieldInfo hitColor = type.GetField("_hitColor", Private);
            System.Reflection.FieldInfo killBurst = type.GetField("_killBurst", Private);
            System.Reflection.FieldInfo strongKill = type.GetField("strongKill", Private);
            System.Reflection.FieldInfo flareLoaded = type.GetField("_flareLoaded", Private);
            System.Reflection.FieldInfo flarePrefab = type.GetField("_flarePrefab", Private);
            while (true)
            {
                MuteImpactPresentation();
                var feedback = FindFirstObjectByType<CombatFeedback>();
                if (feedback != null)
                {
                    particles?.SetValue(feedback, false);
                    hitColor?.SetValue(feedback, FireFx.Orange);
                    killBurst?.SetValue(feedback, false);
                    object strong = strongKill?.GetValue(feedback);
                    strong?.GetType().GetField("enabled")?.SetValue(strong, false);
                }
                flareLoaded?.SetValue(null, true);
                flarePrefab?.SetValue(null, null);
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }

        private SkillPresentation _presentation;
        private System.Action<Vector3, float, SkillData> _impactHandler;

        /// <summary>
        /// 흰 링(FX_Shockwave)과 흰 섬광(LightFlash, ScreenPulse)의 진짜 출처.
        /// context.OverlapSphere(반경 1 이상)는 SkillImpacts를 올리고, SkillPresentation.OnImpact가
        /// 스킬이 null이면 흰색으로 충격파·섬광을 띄운다. 폭발·불바다 틱이 이 호출을 쓴다.
        /// 이 씬에서만 그 구독을 뺀다.
        /// </summary>
        private void MuteImpactPresentation()
        {
            if (_impactHandler != null)
                return;
            _presentation = FindFirstObjectByType<SkillPresentation>();
            System.Reflection.MethodInfo method = typeof(SkillPresentation).GetMethod("OnImpact", Private);
            if (_presentation == null || method == null)
                return;
            _impactHandler = (System.Action<Vector3, float, SkillData>)System.Delegate.CreateDelegate(typeof(System.Action<Vector3, float, SkillData>), _presentation, method);
            SkillImpacts.ImpactedBy -= _impactHandler;
        }

        private void OnDestroy()
        {
            if (GameMode)
                return;
            typeof(CombatFeedback).GetField("_flareLoaded", Private)?.SetValue(null, false);
            if (_impactHandler != null && _presentation != null)
                SkillImpacts.ImpactedBy += _impactHandler;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            if (GameMode)
                return;

            if (kb.f1Key.wasPressedThisFrame) Toggle(0, 0);
            if (kb.f2Key.wasPressedThisFrame) Toggle(0, 1);
            if (kb.f3Key.wasPressedThisFrame) Toggle(1, 0);
            if (kb.f4Key.wasPressedThisFrame) Toggle(1, 1);
            if (kb.f5Key.wasPressedThisFrame) Toggle(2, 0);
            if (kb.f6Key.wasPressedThisFrame) Toggle(2, 1);
            if (kb.f7Key.wasPressedThisFrame) SpawnTargets();
            if (kb.f8Key.wasPressedThisFrame) KillNearest();
        }

        public void Set(int tier, int side, bool on)
        {
            _on[tier, 0] = false;
            _on[tier, 1] = false;
            _on[tier, side] = on;
        }

        private void Toggle(int tier, int side)
        {
            bool turnOn = !_on[tier, side];
            Set(tier, side, turnOn);
        }

        /* ---------- 허수아비 ---------- */

        public IReadOnlyList<GameObject> Targets => _targets;

        public void SpawnTargets()
        {
            foreach (GameObject old in _targets)
                if (old != null)
                    Destroy(old);
            _targets.Clear();

            var prefab = FireTestAssets.Load<GameObject>(FireTestAssets.DummyPath);
            if (prefab == null || _player == null)
                return;

            Camera cam = Camera.main;
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 forward = cam != null ? cam.transform.forward : Vector3.forward;
            right.y = 0f;
            forward.y = 0f;
            right.Normalize();
            forward.Normalize();
            Vector3 anchor = _player.transform.position + right * 4.5f;

            var offsets = new[] { new Vector2(0f, 0f), new Vector2(1.8f, 0f), new Vector2(-1.8f, 0f), new Vector2(0f, 1.8f), new Vector2(0f, -1.8f), new Vector2(3.6f, 1f), new Vector2(-3.6f, -1f) };
            foreach (Vector2 o in offsets)
            {
                Vector3 pos = anchor + right * o.x + forward * o.y;
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    pos = hit.position;
                GameObject go = Instantiate(prefab, pos, Quaternion.LookRotation(-right, Vector3.up));
                go.name = "FireTestDummy";
                go.AddComponent<RoomClearIgnore>();
                var enemy = go.GetComponentInChildren<AbstractEnemy>();
                if (enemy != null)
                {
                    go.AddComponent<TutorialStationary>().Enemy = enemy;
                    StartCoroutine(SetHealth(enemy));
                }
                _targets.Add(go);
            }
        }

        private static IEnumerator SetHealth(AbstractEnemy enemy)
        {
            for (int i = 0; i < 4; i++)
                yield return null;
            if (enemy != null && enemy.Health != null)
                enemy.Health.InitHealth(TargetHealth);
        }

        public void KillNearest()
        {
            if (_player == null || Context == null)
                return;

            AbstractEnemy best = null;
            float bestScore = float.MaxValue;
            foreach (GameObject go in _targets)
            {
                if (go == null || !go.TryGetComponent(out AbstractEnemy enemy) || !enemy.IsAlive)
                    continue;
                bool burning = go.TryGetComponent(out FireStackTarget stack) && stack.Stacks > 0;
                float score = (burning ? 0f : 1000f) + (go.transform.position - _player.transform.position).sqrMagnitude;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }
            if (best != null)
                Context.DealDamage(best, 99999f, _fireball);
        }

        /* ---------- 불 스킬 적중 ---------- */

        private void OnTargetHit(ElementSkillCast cast, IDamageable target, Vector3 push)
        {
            if (cast.Skill.Element != ElementType.Fire)
                return;
            ApplyFireHit(target, cast.Context, cast.Skill);
        }

        public void ApplyFireHit(IDamageable target, ISkillContext context, SkillData skill)
        {
            FireStackTarget stack = FireStackTarget.Of(target, this);
            if (stack == null)
                return;

            if (Has(0, 0) && stack.Stacks > 0)
            {
                stack.CrackFlash();
                context.DealDamage(target, 30f * 0.03f * stack.Stacks, null);
            }
            stack.Gain(1, context, skill);
        }

        public void Explode(FireStackTarget source, ISkillContext context, SkillData skill)
        {
            if (source == null || context == null)
                return;

            int used = source.Stacks;
            source.ClearStacks();
            Vector3 center = source.Center;
            float damage = 90f + 10f * used;
            if (Has(0, 0))
                damage *= 1f + 0.03f * used;

            FireFx.Explosion(center, BlastRadius * 0.8f);
            HitFeel.Play(0.05f, 0.3f);
            context.PlayCameraKick(Vector3.down * 0.08f, 0.2f);
            context.DealDamage(source.Victim, damage, null);

            var near = new List<IDamageable>(context.OverlapSphere(center, BlastRadius));
            foreach (IDamageable victim in near)
            {
                if (ReferenceEquals(victim, source.Victim) || victim == null || !victim.IsAlive)
                    continue;
                FireStackTarget other = FireStackTarget.Of(victim, this);
                if (other == null)
                    continue;

                bool burning = other.Stacks > 0;
                context.DealDamage(victim, damage * 0.4f, null);
                other.Gain(2, context, skill, true);
                if (Has(2, 1) && burning)
                    StartCoroutine(MiniBlast(other, context, skill, damage * 0.5f));
            }

            if (Has(1, 1))
                Sparks(center, Mathf.Min(20, 4 + used * 2), context, skill);
            if (Has(2, 0))
                FireZone.Create(this, new Vector3(center.x, source.transform.position.y, center.z), BlastRadius, context, skill);
        }

        private IEnumerator MiniBlast(FireStackTarget target, ISkillContext context, SkillData skill, float damage)
        {
            yield return new WaitForSeconds(0.14f);
            if (target == null || !target.VictimAlive)
                yield break;
            FireFx.Explosion(target.Center, BlastRadius * 0.38f, false);
            HitFeel.Play(0.02f, 0.1f);
            context.DealDamage(target.Victim, damage, null);
        }

        public void OnBurningDeath(FireStackTarget dead)
        {
            if (dead == null || dead.Stacks <= 0 || dead.Context == null)
                return;

            ISkillContext context = dead.Context;
            SkillData skill = dead.Skill;
            Vector3 center = dead.Center;

            if (Has(0, 1))
            {
                context.ReduceCooldown(SkillSlotId.Basic1, 0.5f);
                context.ReduceCooldown(SkillSlotId.Basic2, 0.5f);
                FireFx.Reflux(_player.transform.position);
            }

            if (Has(1, 0))
            {
                foreach (IDamageable victim in new List<IDamageable>(context.OverlapSphere(center, 4.5f)))
                {
                    if (ReferenceEquals(victim, dead.Victim) || victim == null || !victim.IsAlive)
                        continue;
                    FireSpark.Launch(this, center, victim, context, skill, dead.Stacks);
                }
            }

            if (Has(1, 1))
                Sparks(center, Mathf.Min(20, 4 + dead.Stacks * 2), context, skill);
        }

        private void Sparks(Vector3 center, int count, ISkillContext context, SkillData skill)
        {
            var victims = new List<IDamageable>(context.OverlapSphere(center, 6f));
            victims.RemoveAll(v => v == null || !v.IsAlive);
            if (victims.Count == 0)
                return;

            for (int i = 0; i < count; i++)
                FireSpark.Launch(this, center + Vector3.up * 0.3f, victims[Random.Range(0, victims.Count)], context, skill);
        }

        public void OnSparkLanded(IDamageable victim, ISkillContext context, SkillData skill)
        {
            FireStackTarget stack = FireStackTarget.Of(victim, this);
            if (stack == null)
                return;

            stack.SparkHits++;
            if (stack.SparkHits >= 3)
            {
                stack.SparkHits = 0;
                stack.Gain(1, context, skill, true);
            }
        }
    }

    public static class FireTestBoot
    {
        public const string SceneName = "Fire_Test";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            Install(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => Install(scene);

        private static void Install(UnityEngine.SceneManagement.Scene scene)
        {
            if (scene.name != SceneName || Object.FindFirstObjectByType<FireElementRig>() != null)
                return;
            new GameObject("FireElementRig").AddComponent<FireElementRig>();
        }

        private static bool AnyFireNodeLearned()
        {
            FireElementKit kit = FireElementKit.Instance;
            if (kit == null || kit.tree == null)
                return false;
            foreach (string id in new[] { "fire_1a", "fire_1b", "fire_2a", "fire_2b", "fire_3a", "fire_3b" })
            {
                var node = kit.tree.FindNode(id);
                if (node != null && Assets.Members.HJH._02.Scripts.Element.Upgrade.SkillTreeProgress.Rank(kit.tree, node) > 0)
                    return true;
            }
            return false;
        }
    }
}
