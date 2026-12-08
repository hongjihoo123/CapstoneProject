using System.Collections;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.JJH._02_Scripts.Agents.Enemies;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public sealed class FireStackTarget : MonoBehaviour
    {
        private const float DecayTime = 7f;
        private const float DotInterval = 0.5f;

        public int Stacks { get; private set; }
        public int SparkHits { get; set; }
        public ISkillContext Context { get; private set; }
        public SkillData Skill { get; private set; }
        public IDamageable Victim { get; private set; }
        public Vector3 Center => transform.position + Vector3.up * 1.1f;
        public bool VictimAlive => Victim != null && (Victim is not Object unity || unity != null) && Victim.IsAlive;

        private FireElementRig _rig;
        private float _lastGain;
        private float _nextDot;
        private float _flash;
        private bool _dead;
        private bool _pending;
        private Transform _root;
        private Light _light;
        private GameObject _aura;
        private bool _auraOn;

        public static FireStackTarget Of(IDamageable target, FireElementRig rig)
        {
            if (target is not Component part || part == null)
                return null;

            var enemy = part.GetComponentInParent<AbstractEnemy>();
            GameObject host = enemy != null ? enemy.gameObject : part.gameObject;
            if (!host.TryGetComponent(out FireStackTarget stack))
            {
                stack = host.AddComponent<FireStackTarget>();
                stack._rig = rig;
                stack.Victim = enemy != null ? enemy : target;
            }
            return stack;
        }

        public void Gain(int amount, ISkillContext context, SkillData skill, bool force = false)
        {
            if (_dead || !VictimAlive)
                return;
            if (!force && Time.time - _lastGain < 0.3f)
                return;

            Context = context;
            Skill = skill;
            _lastGain = Time.time;
            Stacks = Mathf.Min(FireElementRig.Cap, Stacks + amount);
            _flash = 1.6f;
            EnsureVisuals();
            HitFlash.Flash(this, FireFx.Orange, 0.1f);
            FireFx.StackPop(Center);
            Fx.PopText(Center + Vector3.up * 1.1f, Stacks + " / " + FireElementRig.Cap, FireFx.Orange, 0.75f);

            if (Stacks >= FireElementRig.Cap && !_pending)
                StartCoroutine(Detonate());
        }

        public void CrackFlash()
        {
            _flash = 3.2f;
            FireFx.Crack(Center);
        }

        public void ClearStacks()
        {
            Stacks = 0;
            SparkHits = 0;
        }

        private IEnumerator Detonate()
        {
            _pending = true;
            yield return new WaitForSeconds(0.14f);
            _pending = false;
            if (!_dead && Stacks >= FireElementRig.Cap)
                _rig.Explode(this, Context, Skill);
        }

        private void Update()
        {
            if (_dead)
                return;

            if (!VictimAlive)
            {
                _dead = true;
                _rig.OnBurningDeath(this);
                if (_root != null)
                    Destroy(_root.gameObject);
                return;
            }

            if (Stacks > 0)
            {
                if (Time.time - _lastGain > DecayTime)
                {
                    ClearStacks();
                }
                else if (Time.time >= _nextDot && Context != null)
                {
                    _nextDot = Time.time + DotInterval;
                    Context.DealDamage(Victim, 2f * Stacks, null);
                }
            }

            UpdateVisuals();
        }

        private void EnsureVisuals()
        {
            if (_root != null)
                return;

            _root = new GameObject("FireStackAura").transform;
            _root.SetParent(transform, false);
            _root.localPosition = Vector3.up * 1.1f;

            _aura = FireFx.Aura(_root);
            FireFx.SetEmitting(_aura, false);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(_root, false);
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.5f, 0.15f);
            _light.range = 4.5f;
            _light.intensity = 0f;
            _light.shadows = LightShadows.None;
        }

        private void UpdateVisuals()
        {
            if (_root == null)
                return;

            float k = Stacks / (float)FireElementRig.Cap;
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 6f);
            _light.intensity = Mathf.Lerp(0f, 3f, k) + _flash * 3f;

            bool burning = Stacks > 0;
            if (burning != _auraOn)
            {
                _auraOn = burning;
                FireFx.SetEmitting(_aura, burning);
            }
            if (_aura != null)
            {
                float target = (0.6f + 0.14f * Stacks) * (_rig.Has(0, 0) ? 1f + 0.06f * Stacks : 1f) * (1f + _flash * 0.08f);
                _aura.transform.localScale = Vector3.Lerp(_aura.transform.localScale, Vector3.one * target, Time.deltaTime * 10f);
            }
        }
    }
}
