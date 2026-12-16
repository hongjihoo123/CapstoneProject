using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH._02.Scripts.Hud;
using Members.KYR._01.Scripts.Stats;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed partial class SkillNodeRig
    {
        private sealed class NodeBuff : INamedBuff
        {
            public NodeBuff(string name) => BuffName = name;

            public string BuffName { get; }
        }

        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimPowerId = Shader.PropertyToID("_RimPower");
        private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Dictionary<string, NodeBuff> _buffs = new();
        private SkinnedMeshRenderer[] _armor;
        private MaterialPropertyBlock _glow;
        private bool _glowing;
        private float _rushValue, _rushLeft, _nextTrail;

        private void Buff(string name, PlayerStatId stat, float value, float time)
        {
            if (value <= 0f || time <= 0f)
                return;
            if (!_buffs.TryGetValue(name, out NodeBuff buff))
                _buffs[name] = buff = new NodeBuff(name);
            _player.Stats.RemoveModifiers(buff);
            _player.Stats.AddModifier(stat, new StatModifier(buff, StatModifierType.PercentAdd, value, time));
        }

        private void EndBuff(string name)
        {
            if (_buffs.TryGetValue(name, out NodeBuff buff))
                _player.Stats.RemoveModifiers(buff);
        }

        private void ClearBuffs()
        {
            foreach (string name in _buffs.Keys)
                EndBuff(name);
            _flowUntil = _tailUntil = 0f;
            _rushValue = _rushLeft = 0f;
        }

        private void RushBuff()
        {
            float value = Mathf.Min(0.3f, P("killMS") * Frenzy);
            float left = value > 0f && Passive != null ? Get(Passive, "_remaining") : 0f;
            if (value <= 0f)
            {
                if (_rushValue > 0f)
                    EndBuff("광란의 질주");
            }
            else if (!Mathf.Approximately(value, _rushValue) || left > _rushLeft + 0.1f)
                Buff("광란의 질주", PlayerStatId.MoveSpeed, value, left);
            _rushValue = value;
            _rushLeft = left;
        }

        private void BuffLook()
        {
            Glow(Time.time < _flowUntil);

            bool tail = Time.time < _tailUntil;
            if (!tail && _rushValue <= 0f || Time.time < _nextTrail || _player.Mover.Body.velocity.sqrMagnitude < 4f)
                return;
            _nextTrail = Time.time + 0.09f;
            GunnerFx.Afterimages(_player.transform, _rushValue > 0f ? NodeShowFx.Rage : El.Colors[El.Wind], 1, 0f);
        }

        private void Glow(bool on)
        {
            if (!on && !_glowing)
                return;
            _armor ??= _player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            _glow ??= new MaterialPropertyBlock();
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 9f);
            foreach (SkinnedMeshRenderer body in _armor)
            {
                if (body == null)
                    continue;
                if (!on)
                {
                    body.SetPropertyBlock(null);
                    continue;
                }
                body.GetPropertyBlock(_glow);
                _glow.SetColor(RimColorId, new Color(1f, 0.18f, 0.6f) * (2.3f * pulse));
                _glow.SetFloat(RimPowerId, 1.7f);
                _glow.SetFloat(RimStrengthId, 1.6f);
                _glow.SetColor(BaseColorId, new Color(1f, 0.82f, 0.92f));
                body.SetPropertyBlock(_glow);
            }
            _glowing = on;
        }
    }
}
