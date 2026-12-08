using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.KYR._01.Scripts.Modules;
using Members.KYR._01.Scripts.Player;
using Members.KYR._01.Scripts.Stats;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.Chain
{
    [CreateAssetMenu(menuName = "Skill/Passive/Blood Frenzy")]
    public class BloodFrenzyPassiveData : PassiveData
    {
        [Header("타격 스택 (흡혈)")]
        [SerializeField, Range(0f, 1f)] private float lifestealPerStack = 0.01f;
        [SerializeField, Min(1)] private int maxHitStacks = 10;
        [SerializeField] private float hitStackDuration = 4f;
        [SerializeField, Tooltip("같은 적에게서 스택을 다시 얻기까지의 시간")]
        private float hitStackInterval = 0.5f;

        [Header("타격 스택 최대일 때 피해 분할")]
        [SerializeField, Range(0f, 1f)] private float delayedRatio = 1f;
        [SerializeField, Min(0.1f)] private float delaySeconds = 3f;

        [Header("처치 스택 (공속)")]
        [SerializeField, Tooltip("Attack speed per stack (0.1 = +10%).")]
        private float attackSpeedPerStack = 0.04f;
        [SerializeField, Min(1)] private int maxStacks = 10;
        [SerializeField] private float stackDuration = 3f;

        [SerializeField] private Color bloodColor = new(1f, 0.12f, 0.15f);
        [SerializeField, Tooltip("Lifesteal drops, stack ring and ember aura. Off = the passive works without its own effects.")]
        private bool showEffects = true;

        public override IPassive CreateRuntime(IPassiveHost host) => new Runtime(this, host);

        private sealed class Runtime : PassiveRuntime, IPassiveGauge, IDamageDelay
        {
            private struct Debt
            {
                public float PerSecond;
                public float TimeLeft;
            }

            private readonly BloodFrenzyPassiveData _data;
            private readonly Dictionary<object, float> _nextStackTime = new();
            private readonly List<Debt> _debts = new();
            private PlayerHealth _health;
            private float _clock;
            private int _hitStacks;
            private float _hitRemaining;
            private int _stacks;
            private float _remaining;
            private FxHandle _aura;

            public Runtime(BloodFrenzyPassiveData data, IPassiveHost host) : base(host) => _data = data;

            public float Fill => (float)_hitStacks / _data.maxHitStacks;
            public bool IsFull => _hitStacks >= _data.maxHitStacks;

            public override void OnDamageDealt(in DamageDealtInfo info)
            {
                GainHitStack(info.Target);
                Context.Heal(info.Amount * _data.lifestealPerStack * _hitStacks);

                if (info.Target is Component target)
                {
                    Vector3 from = target.transform.position + Vector3.up;
                    if (_data.showEffects)
                        Fx.Lifesteal(from, Context.Transform.position + Vector3.up, _data.bloodColor);
                }
            }

            public float Delay(float damage)
            {
                if (!IsFull)
                    return 0f;

                float delayed = damage * _data.delayedRatio;
                if (delayed > 0f)
                    _debts.Add(new Debt { PerSecond = delayed / _data.delaySeconds, TimeLeft = _data.delaySeconds });
                return delayed;
            }

            public override void OnEnemyKilled()
            {
                _stacks = Mathf.Min(_data.maxStacks, _stacks + 1);
                _remaining = _data.stackDuration;
                ApplyStacks();

                if (_data.showEffects)
                    Fx.FrenzyStack(Context.Transform.position, _data.bloodColor, _stacks);
            }

            public override void Tick(float deltaTime)
            {
                _clock += deltaTime;
                PayDebts(deltaTime);

                if (_hitStacks > 0)
                {
                    _hitRemaining -= deltaTime;
                    if (_hitRemaining <= 0f)
                    {
                        _hitStacks = 0;
                        _nextStackTime.Clear();
                    }
                }

                if (_stacks == 0)
                    return;

                _remaining -= deltaTime;
                if (_remaining > 0f)
                    return;

                _stacks = 0;
                ApplyStacks();
            }

            public override void Dispose()
            {
                if (_health != null && ReferenceEquals(_health.DamageDelay, this))
                    _health.DamageDelay = null;
                _debts.Clear();
                _hitStacks = 0;
                _stacks = 0;
                ApplyStacks();
            }

            private void GainHitStack(object target)
            {
                _hitRemaining = _data.hitStackDuration;
                if (target == null || (_nextStackTime.TryGetValue(target, out float next) && _clock < next))
                    return;

                _nextStackTime[target] = _clock + _data.hitStackInterval;
                _hitStacks = Mathf.Min(_data.maxHitStacks, _hitStacks + 1);

                if (_health == null && Context.Transform.TryGetComponent(out PlayerAgent player))
                {
                    _health = player.Health;
                    _health.DamageDelay = this;
                }
            }

            private void PayDebts(float deltaTime)
            {
                float due = 0f;
                for (int i = _debts.Count - 1; i >= 0; i--)
                {
                    Debt debt = _debts[i];
                    float step = Mathf.Min(deltaTime, debt.TimeLeft);
                    due += debt.PerSecond * step;
                    debt.TimeLeft -= step;

                    if (debt.TimeLeft <= 0f)
                        _debts.RemoveAt(i);
                    else
                        _debts[i] = debt;
                }

                if (due > 0f && _health != null)
                    _health.ApplyDelayedDamage(due);
            }

            private void ApplyStacks()
            {
                UpdateAura();
                if (!Context.StatsReady)
                    return;

                Context.RemoveStatModifiers(this);
                if (_stacks > 0)
                    Context.AddStatModifier(PlayerStatId.AttackSpeed,
                        new StatModifier(this, StatModifierType.PercentAdd, _data.attackSpeedPerStack * _stacks));
            }

            private void UpdateAura()
            {
                if (_stacks <= 0 || !_data.showEffects)
                {
                    _aura?.Kill();
                    _aura = null;
                    return;
                }

                _aura ??= Fx.FrenzyAura(Context.Transform, _data.bloodColor, _stacks);
                _aura.SetValue(_stacks);
            }
        }
    }
}
