using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Assets.Members.HJH._02.Scripts.Char.Character;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Chain;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Player_1;
using Assets.Members.HJH._02.Scripts.Element.Upgrade;
using Members.JJH._02_Scripts.ElementsSystem;
using Members.KYR._01.Scripts.Player;
using Members.KYR._01.Scripts.Stats;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed partial class SkillNodeRig : MonoBehaviour
    {
        [SerializeField] private TextAsset treeJson;
        [SerializeField] private CharacterData knight;
        [SerializeField] private WeaponKitData kit;
        [SerializeField] private GameObject dummyPrefab;
        [SerializeField] private GameObject[] enemyPrefabs;
        [SerializeField] private ElementSkillBase[] elementSkills;
        [SerializeField] private GameObject[] impactFx;
        [SerializeField] private global::Members.KYR._01.Scripts.Enchant.So.EnchantTree knightTree;
        [SerializeField] private global::Members.KYR._01.Scripts.Enchant.So.EnchantTree elementTree;
        [SerializeField] private global::Assets.Members.HJH._02.Scripts.UI.SkillTreeScreen screenPrefab;

        private static readonly ElementType[] ElementTypes = { ElementType.Fire, ElementType.Water, ElementType.Wind, ElementType.Earth, ElementType.Electric };

        private TreeData _data;
        private readonly Dictionary<string, TreeNode> _nodes = new();
        private readonly Dictionary<string, int> _build = new();
        private readonly List<int> _elements = new();
        private readonly Dictionary<string, float> _p = new();
        private readonly List<Object> _clones = new();
        private PlayerAgent _player;
        private WeaponKitData _sourceKit;
        private ChainWeaponData _weapon;
        private DashSkillData _dash;
        private DashStrikeSkillData _strike;
        private ChainPullSpinSkillData _ult;
        private BloodFrenzyPassiveData _passive;
        private bool _ready, _sandbox, _knight, _loading, _applying;
        private bool _invincible;
        private string _signature;

        private float P(string key) => _p.TryGetValue(key, out float v) ? v : 0f;
        private bool Has(string key) => P(key) > 0f;

        private bool Equipped(int element)
        {
            if (_sandbox)
                return _elements.Contains(element);
            return _player != null && (Carries(SkillSlotId.Basic1, element) || Carries(SkillSlotId.Basic2, element));
        }

        private bool Carries(SkillSlotId slot, int element) =>
            _player.SkillFsm.GetSkill(slot) is ElementSkillBase skill && skill.Element == ElementTypes[element];

        partial void SandboxBegin();
        partial void SandboxReady();
        partial void SandboxEquip();
        partial void SandboxUpdate();
        partial void SandboxElements(Dictionary<string, int> build);

        private IEnumerator Start()
        {
            _sandbox = treeJson != null;
            if (!_sandbox)
            {
                SkillNodeKit game = SkillNodeKit.Instance;
                treeJson = game.treeJson;
                knightTree = game.knightTree;
                elementTree = game.elementTree;
                impactFx = game.impactFx;
            }
            _data = JsonUtility.FromJson<TreeData>(treeJson.text);
            foreach (TreeNode node in _data.nodes)
                _nodes[node.id] = node;

            float until = Time.unscaledTime + 15f;
            while (Time.unscaledTime < until)
            {
                _player = FindFirstObjectByType<PlayerAgent>();
                if (_player != null && _player.SkillFsm != null && _player.SkillFsm.Context != null && _player.Weapon != null && _player.Weapon.Weapon != null)
                    break;
                yield return null;
            }
            if (_player == null)
            {
                Destroy(gameObject);
                yield break;
            }
            yield return null;
            yield return null;

            SandboxBegin();
            _sourceKit = _sandbox ? kit : (WeaponKitData)Field(typeof(PlayerAgent), "kit").GetValue(_player);
            _knight = _sourceKit != null && _sourceKit.weapon is ChainWeaponData;

            _player.DamageDealt += OnDealt;
            _player.SkillFsm.SkillCasting += OnCasting;
            _player.SkillFsm.SkillUsed += OnUsed;
            _player.SkillFsm.LoadoutChanged += OnLoadout;
            _ready = true;

            ReadTrees();
            SandboxReady();
            SkillTreeProgress.Changed += ReadTrees;
        }

        private void OnDestroy()
        {
            if (_player == null || !_ready)
                return;
            SkillTreeProgress.Changed -= ReadTrees;
            _player.DamageDealt -= OnDealt;
            if (_player.SkillFsm != null)
            {
                _player.SkillFsm.SkillCasting -= OnCasting;
                _player.SkillFsm.SkillUsed -= OnUsed;
                _player.SkillFsm.LoadoutChanged -= OnLoadout;
            }
            if (_player.Stats != null && _player.Stats.Tree != null)
            {
                _player.Stats.RemoveModifiers(this);
                _player.Stats.RemoveModifiers(_dynamicSource);
                ClearBuffs();
            }
        }

        private void OnLoadout()
        {
            if (!_applying)
                ReadStats();
        }

        private static string Key(string id) => id.StartsWith("kt_") || id.StartsWith("sn_") ? id.Substring(3) : id;

        private void ReadTrees()
        {
            if (_loading)
                return;

            var build = new Dictionary<string, int>();
            foreach (var tree in new[] { _knight ? knightTree : null, elementTree })
            {
                if (tree == null)
                    continue;
                foreach (var node in tree.Nodes)
                {
                    int rank = SkillTreeProgress.Rank(tree, node);
                    if (rank > 0)
                        build[Key(node.id)] = rank;
                }
            }

            string signature = string.Join(",", build.OrderBy(p => p.Key).Select(p => p.Key + ":" + p.Value));
            if (signature == _signature)
                return;
            _signature = signature;

            SandboxElements(build);
            _build.Clear();
            foreach (var pair in build)
                _build[pair.Key] = pair.Value;
            Apply();
        }

        private T Clone<T>(T source) where T : Object
        {
            T copy = Instantiate(source);
            copy.name = source.name;
            _clones.Add(copy);
            return copy;
        }

        private static FieldInfo Field(System.Type type, string name)
        {
            for (; type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null)
                    return field;
            }
            return null;
        }

        private static float Get(object target, string name) => System.Convert.ToSingle(Field(target.GetType(), name).GetValue(target));

        private static void Set(object target, string name, float value)
        {
            FieldInfo field = Field(target.GetType(), name);
            field.SetValue(target, field.FieldType == typeof(int) ? (object)Mathf.RoundToInt(value) : value);
        }

        private static void Mul(object target, string name, float factor) => Set(target, name, Get(target, name) * factor);
        private static void Add(object target, string name, float amount) => Set(target, name, Get(target, name) + amount);

        private void ReadStats()
        {
            _p.Clear();
            foreach (var pair in _build)
            {
                if (!_nodes.TryGetValue(pair.Key, out TreeNode node))
                    continue;
                int element = System.Array.IndexOf(El.Ids, node.tab);
                if (element >= 0 && !Equipped(element))
                    continue;
                for (int i = 0; i < node.keys.Length; i++)
                    _p[node.keys[i]] = P(node.keys[i]) + node.values[i] * pair.Value;
            }
        }

        private void Apply()
        {
            ReadStats();
            if (!_ready)
                return;

            _applying = true;
            if (_knight)
                ApplyKit();
            SandboxEquip();
            _applying = false;
            ReadStats();

            _player.Stats.RemoveModifiers(this);
            if (P("hp") > 0f)
                _player.Stats.AddModifier(PlayerStatId.MaxHp, new StatModifier(this, StatModifierType.PercentAdd, P("hp")));
        }

        private void ApplyKit()
        {
            var old = new List<Object>(_clones);
            _clones.Clear();

            WeaponKitData k = Clone(_sourceKit);
            _weapon = Clone((ChainWeaponData)_sourceKit.weapon);
            _dash = Clone((DashSkillData)_sourceKit.dash);
            _strike = Clone((DashStrikeSkillData)_sourceKit.weaponSkill);
            _ult = Clone((ChainPullSpinSkillData)_sourceKit.ultimate);
            _passive = Clone((BloodFrenzyPassiveData)_sourceKit.passive);
            k.weapon = _weapon;
            k.dash = _dash;
            k.weaponSkill = _strike;
            k.ultimate = _ult;
            k.passive = _passive;

            var steps = _weapon.steps;
            for (int i = 0; i < steps.Length - 1; i++)
                steps[i].damageMultiplier *= 1f + P("basicMul");
            var last = steps[steps.Length - 1];
            last.damageMultiplier *= 1f + P("finisher");
            float grow = 1f + P("atkR");
            last.hitCenter.z *= grow;
            last.hitSize = new Vector3(last.hitSize.x * grow, last.hitSize.y, last.hitSize.z * grow);
            if (Has("whirl2") && steps.Length > 2)
            {
                steps[1].hitCenter = new Vector3(0f, steps[1].hitCenter.y, 0f);
                steps[1].hitSize = new Vector3(6f, steps[1].hitSize.y, 6f);
                steps[1].damageMultiplier *= 0.7f;
            }

            Mul(_dash, "cooldown", 1f - Mathf.Min(0.6f, P("dashCD")));
            Mul(_dash, "dashForce", 1f + P("dashDist"));
            Mul(_dash, "ramDamage", 1f + P("ram"));
            Mul(_dash, "ramRadius", 1f + P("ramR"));
            Mul(_dash, "ramKnockback", 1f + P("knock"));
            Mul(_strike, "cooldown", 1f - Mathf.Min(0.6f, P("skCD")));
            Mul(_strike, "damagePerTick", 1f + P("skMul"));
            Mul(_strike, "strikeRadius", 1f + P("skR"));
            Mul(_strike, "maxRange", 1f + P("skDist"));
            Mul(_ult, "cooldown", 1f - Mathf.Min(0.6f, P("uCD")));
            Mul(_ult, "spinDamagePerTick", 1f + P("uMul"));
            Mul(_ult, "spinRadius", 1f + P("uR"));
            Add(_ult, "spinDuration", P("spin"));
            Add(_ult, "duration", P("spin"));
            Add(_ult, "landingStun", P("stun"));
            Add(_passive, "lifestealPerStack", P("ls"));
            Add(_passive, "maxHitStacks", P("maxHit"));
            Add(_passive, "delaySeconds", P("delay"));
            Add(_passive, "stackDuration", P("killDur"));
            Add(_passive, "maxStacks", P("killMax"));
            Add(_passive, "attackSpeedPerStack", P("killAS"));
            RememberBase();

            _player.EquipKit(k);

            foreach (Object o in old)
                Destroy(o, 1f);
        }
    }
}
