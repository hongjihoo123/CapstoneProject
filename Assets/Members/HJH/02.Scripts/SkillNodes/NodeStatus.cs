using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH.TEST.FireElement;
using Members.JJH._02_Scripts.Agents.Enemies;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed class NodeStatus : MonoBehaviour
    {
        public const int FireCap = 5;

        public int Fire;
        public float FireTime;
        public float WetUntil;
        public int Drops;
        public float DropTime;
        public int Geysers;
        public int Taps;
        public float CrackTime;
        public int Cracks;
        public float StunnedUntil;
        public float ShockedAt = -99f;
        public float ChainStart;
        public int ChainHits;
        public float MaxSeen;
        public bool Dead;

        private AbstractEnemy _enemy;
        private float _nextDot;
        private SkillNodeRig _rig;
        private readonly FxHandle[] _marks = new FxHandle[4];
        private GameObject _flames;
        private FxOrbit _water;
        private GameObject _crack;
        private int _shownFire, _shownCracks, _shownDrops;
        private bool _shownStun;

        public IDamageable Victim { get; private set; }
        public bool Alive => Victim != null && (Victim is not Object o || o != null) && Victim.IsAlive;
        public bool Wet => Time.time < WetUntil;
        public bool Any => Fire > 0 || Wet || Cracks > 0 || Time.time - ShockedAt < 3f;
        public Vector3 Center => transform.position + Vector3.up * 1.1f;
        public float Health => _enemy != null && _enemy.Health != null ? _enemy.Health.CurrentHealth : 0f;
        public float Ratio => MaxSeen > 0f ? Health / MaxSeen : 1f;

        public static NodeStatus Of(IDamageable target, SkillNodeRig rig)
        {
            if (target is not Component part || part == null)
                return null;

            var enemy = part.GetComponentInParent<AbstractEnemy>();
            GameObject host = enemy != null ? enemy.gameObject : part.gameObject;
            if (!host.TryGetComponent(out NodeStatus status))
            {
                status = host.AddComponent<NodeStatus>();
                status._rig = rig;
                status._enemy = enemy;
                status.Victim = enemy != null ? enemy : target;
            }
            return status;
        }

        public void Observe(float dealt) => MaxSeen = Mathf.Max(MaxSeen, Health + dealt);

        private void Update()
        {
            if (Dead || _rig == null)
                return;

            MaxSeen = Mathf.Max(MaxSeen, Health);

            if (Fire > 0)
            {
                if (Time.time - FireTime > 7f)
                    Fire = 0;
                else if (Time.time >= _nextDot && Alive)
                {
                    _nextDot = Time.time + 0.5f;
                    _rig.Proc(Victim, 2f * Fire, ProcKind.Dot);
                }
            }

            if (!Alive)
                Dead = true;
            if (Dead && _water != null)
                _water.SetCount(0);
            if (Dead && _crack != null)
                Destroy(_crack);
            Marks();
        }

        private void Marks()
        {
            bool alive = !Dead;
            int fire = alive ? Fire : 0, cracks = alive ? Cracks : 0;
            int drops = alive ? Drops : 0;
            if (drops > 0 && Time.time - DropTime > 6f)
                drops = Drops = 0;
            bool stun = alive && Time.time < StunnedUntil;


            if (fire != _shownFire) Burn(fire);
            if (cracks != _shownCracks) Fissure(cracks);
            if (drops != _shownDrops) Droplets(drops);
            if (stun != _shownStun) Mark(3, El.Bolt, "Shell", stun, 0.6f);

            _shownFire = fire;
            _shownCracks = cracks;
            _shownDrops = drops;
            _shownStun = stun;
            for (int i = 0; i < _marks.Length; i++)
                _marks[i]?.MoveTo(transform.position + Vector3.up * (i == 3 ? 1f : 0.15f));
        }

        private void Burn(int stacks)
        {
            if (stacks > _shownFire)
                FireFx.StackPop(Center);
            if (stacks > 0 && _flames == null)
                _flames = FireFx.Aura(transform);
            if (_flames == null)
                return;
            FireFx.SetEmitting(_flames, stacks > 0);
            if (stacks > 0)
                _flames.transform.localScale = Vector3.one * (0.9f + 0.22f * stacks) / Mathf.Max(0.01f, transform.lossyScale.x);
        }

        private void Droplets(int count)
        {
            if (_water == null)
                _water = ElementNodeFx.Orbit(transform, "FX_Water_Drop", 2.3f, 0.45f, 220f);
            _water.SetCount(count, 1.25f);
        }

        private void Fissure(int cracks)
        {
            if (cracks <= 0)
            {
                if (_crack != null)
                    Destroy(_crack);
                return;
            }
            if (_crack == null)
                _crack = ElementNodeFx.CrackMark(transform);
            if (_crack != null)
                _crack.transform.localScale = Vector3.one * (0.55f + 0.3f * cracks);
        }

        private void Mark(int slot, int element, string part, bool on, float scale)
        {
            _marks[slot]?.Kill();
            _marks[slot] = on ? NodeFxLibrary.Hold(element, part, transform.position, scale) : null;
        }

        private void OnDestroy()
        {
            if (_water != null)
                Destroy(_water.gameObject);
            if (_crack != null)
                Destroy(_crack);
            foreach (FxHandle mark in _marks)
                mark?.Kill();
        }
    }
}
