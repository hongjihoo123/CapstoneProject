using System.Collections.Generic;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.KYR._01.Scripts.Player;
using Members.KYR._01.Scripts.Stats;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public enum ProcKind { None, Bonus, Axe, Blade, Shock, Burst, Orb, Thirst, Crack, Storm, Reaction, Dot }

    public sealed partial class SkillNodeRig
    {
        private enum Source { Basic, Finisher, Ram, Spin, Ult, Element }

        private readonly Collider[] _overlap = new Collider[96];
        private readonly List<(float at, System.Action run)> _queue = new();
        private readonly List<(float at, float amount)> _damageLog = new();
        private readonly Dictionary<string, int> _counts = new();
        private readonly object _dynamicSource = new();
        private ProcKind _proc;
        private float _dashUntil, _skillUntil, _ultLandAt, _ultUntil;
        private int _swingTargets, _lastSwingFrame, _ramStacked, _ultExtended, _eyeExtended, _ultTicks, _burstDepth;
        private int _previousCombo = -1;
        private float _flowUntil, _ultStormUntil, _nextRecast, _nextDashReset, _nextDynamic, _tailUntil, _thirstStock;
        private float _baseSpinDuration, _baseUltDuration, _baseTicks;
        private bool _dashSkillReady;
        private bool _extraDash = true;
        private float _nextShieldText, _shieldShown;
        private FxHandle _dome;

        private void RememberBase()
        {
            _baseSpinDuration = Get(_ult, "spinDuration");
            _baseUltDuration = Get(_ult, "duration");
            _baseTicks = Get(_strike, "tickCount");
        }

        private object Passive => _knight ? _player.SkillFsm.Context.Passive : null;
        private int Blood => Passive != null ? (int)Get(Passive, "_hitStacks") : 0;
        private int Frenzy => Passive != null ? (int)Get(Passive, "_stacks") : 0;
        private bool BloodFull => _passive != null && Blood >= (int)Get(_passive, "maxHitStacks");
        private float MaxHp => _player.Health.MaxHealth;

        private void AddBlood(int amount)
        {
            if (Passive == null || amount <= 0)
                return;
            Set(Passive, "_hitStacks", Mathf.Min(Get(_passive, "maxHitStacks"), Blood + amount));
            Set(Passive, "_hitRemaining", Get(_passive, "hitStackDuration"));
        }

        private void AddFrenzy(int amount)
        {
            if (Passive == null || amount <= 0)
                return;
            int next = (int)Mathf.Min(Get(_passive, "maxStacks"), Frenzy + amount);
            Set(Passive, "_remaining", Get(_passive, "stackDuration"));
            if (next == Frenzy)
                return;
            Set(Passive, "_stacks", next);
            Passive.GetType().GetMethod("ApplyStacks", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(Passive, null);
        }

        private void Later(float delay, System.Action run) => _queue.Add((Time.time + delay, run));

        private void Count(string name) => _counts[name] = (_counts.TryGetValue(name, out int n) ? n : 0) + 1;

        private List<NodeStatus> Near(Vector3 center, float radius, IDamageable except = null)
        {
            var result = new List<NodeStatus>();
            NodeStatus skip = except != null ? NodeStatus.Of(except, this) : null;
            int hits = Physics.OverlapSphereNonAlloc(center, radius, _overlap, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits; i++)
            {
                IDamageable target = _overlap[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || _overlap[i].GetComponentInParent<PlayerAgent>() != null)
                    continue;
                NodeStatus status = NodeStatus.Of(target, this);
                if (status == null || status == skip || result.Contains(status))
                    continue;
                result.Add(status);
            }
            return result.OrderBy(s => (s.transform.position - center).sqrMagnitude).ToList();
        }

        public void Proc(IDamageable target, float amount, ProcKind kind)
        {
            if (_player == null || target == null || (target is Object o && o == null) || !target.IsAlive || amount <= 0f)
                return;
            ProcKind previous = _proc;
            _proc = kind;
            HitSource.Push(HitSourceKind.Passive);
            try
            {
                _player.ApplyDamageTo(target, amount);
            }
            finally
            {
                HitSource.Pop();
                _proc = previous;
            }
        }

        private void OnDealt(DamageDealtInfo info)
        {
            NodeStatus target = NodeStatus.Of(info.Target, this);
            if (target == null)
                return;

            target.Observe(info.Amount);
            _damageLog.Add((Time.time, info.Amount));
            ExtraHeal(info, target);

            if (info.Killed)
            {
                ProcKind by = _proc;
                Source source = Classify();
                int depth = _burstDepth;
                Later(0.02f, () => OnKill(target, by, source, depth));
            }

            if (_proc != ProcKind.None)
            {
                if (Has("procStatus") && info.Target.IsAlive && _proc is ProcKind.Axe or ProcKind.Blade or ProcKind.Shock or ProcKind.Storm or ProcKind.Crack)
                    Imprint(target, 1, info, false);
                return;
            }

            Source from = Classify();
            if (info.Target.IsAlive)
                ReleaseBlades(target);

            if (Has("fDeep") && target.Fire > 0)
                Proc(info.Target, info.Amount * 0.03f * target.Fire, ProcKind.Bonus);
            if (Has("eVuln") && target.Cracks > 0)
                Proc(info.Target, info.Amount * 0.1f, ProcKind.Bonus);
            if (Has("earthRes") && Time.time < target.StunnedUntil)
                Proc(info.Target, info.Amount * 0.2f, ProcKind.Bonus);

            if (info.Target.IsAlive)
                Imprint(target, 1, info, from is Source.Spin or Source.Ult or Source.Element);

            if (Has("orb") && BloodFull && Random.value < 0.2f)
                Orbs(target, info.Amount * 0.5f);
            if (Has("thirst") && BloodFull)
                Thirst(target, info.Amount);

            switch (from)
            {
                case Source.Finisher: Finisher(target, info); break;
                case Source.Ram: Ram(target, info); break;
                case Source.Spin: SpinHit(target); break;
                case Source.Ult: UltHit(); break;
            }
        }

        private Source Classify()
        {
            if (HitSource.Current == HitSourceKind.Weapon)
                return _player.Weapon.Weapon is ChainWeapon chain && chain.ComboIndex == chain.ComboCount - 1 ? Source.Finisher : Source.Basic;
            if (Time.time >= _ultLandAt && Time.time <= _ultUntil) return Source.Ult;
            if (Time.time <= _skillUntil) return Source.Spin;
            if (Time.time <= _dashUntil) return Source.Ram;
            return Source.Element;
        }

        private void ExtraHeal(DamageDealtInfo info, NodeStatus target)
        {
            float per = 0f;
            if (Has("lsFrenzy") && Frenzy >= 5) per += P("lsFrenzy");
            if (Has("lsStatus") && target.Any) per += P("lsStatus");
            float heal = info.Amount * per;
            float steal = info.Amount * (_passive != null ? Get(_passive, "lifestealPerStack") : 0f) * Blood;
            if (target.Wet && Has("wBless")) heal += info.Amount * 0.02f;
            float room = MaxHp * 0.2f - _player.Health.CurrentShield;
            if (Has("overShield") && _player.Health.CurrentHealth >= MaxHp - 0.5f && room > 0f && steal > 0f)
            {
                _player.AddShield(Mathf.Min(steal, room));
                NodeShowFx.Drop(target.Center, _player.transform.position + Vector3.up, NodeShowFx.Gold, 0.4f);
            }
            if (heal > 0f) _player.Heal(heal);
            if (Has("stackStatus") && _proc == ProcKind.None && target.Any) AddBlood(1);
        }

        private void Finisher(NodeStatus target, DamageDealtInfo info)
        {
            if (Time.frameCount - _lastSwingFrame > 5)
                _swingTargets = 0;
            _lastSwingFrame = Time.frameCount;
            _swingTargets++;

            float bonus = 0f;
            if (Blood >= 5) bonus += P("finisherBlood");
            bonus += P("finisherFrenzy") * Frenzy;
            if (target.Any) bonus += P("finStatus");
            if (Has("execute") && target.Ratio <= 0.3f)
            {
                bonus += P("execute");
                Count("처형");
                NodeShowFx.Splash(target.Center, 1.8f);
            }
            if (Has("overShield") && _player.Health.CurrentShield > 0f) bonus += 0.15f;
            if (bonus > 0f)
                Proc(info.Target, info.Amount * bonus, ProcKind.Bonus);

            if (Has("execute") && !info.Target.IsAlive && _player.Weapon.Weapon is ChainWeapon chain)
            {
                chain.ForceFinisher();
            }

            if (Has("execReact") && target.Ratio <= 0.3f)
                Pop(target);
            if (Has("mark3") && target.Alive)
                Imprint(target, 1, info, false, true);

            if (_swingTargets > 3 || !Has("axe"))
                return;

            bool rage = Has("berserk") && BloodFull;
            int axes = 2 + (rage ? 1 : 0);
            float damage = info.Amount * 0.4f;
            Vector3 from = target.Center;
            var others = Near(from, 6f, info.Target);
            for (int i = 0; i < axes; i++)
            {
                NodeStatus victim = others.Count > 0 ? others[i % others.Count] : target;
                Vector3 start = others.Count > 0 ? from : _player.transform.position + Vector3.up;
                bool extra = rage && i == axes - 1;
                Later(extra ? 0.35f : 0.06f * i, () =>
                {
                    if (victim == null) return;
                    Count("도끼날");
                    NodeShowFx.Axe(_player.transform, _player.transform.position + Vector3.up * 1.2f, victim, extra ? NodeShowFx.Rage : NodeShowFx.Gold, extra ? 1.5f : 1.15f, _ =>
                    {
                        if (victim == null) return;
                        if (extra)
                            Fx.DamageNumber(victim.Center + Vector3.up, damage, NodeShowFx.Rage, 1.9f);
                        Proc(victim.Victim, damage, ProcKind.Axe);
                    });
                });
            }
        }

        private void Orbs(NodeStatus target, float damage)
        {
            var others = Near(target.Center, 6f, target.Victim);
            for (int i = 0; i < Mathf.Min(2, others.Count); i++)
            {
                NodeStatus victim = others[i];
                Count("피 구체");
                NodeShowFx.Drop(target.Center, victim.Center, NodeShowFx.Blood, 1.3f, () =>
                {
                    if (victim == null) return;
                    NodeShowFx.Splash(victim.Center, 1.4f);
                    Proc(victim.Victim, damage, ProcKind.Orb);
                    _player.Heal(damage * 0.1f);
                    NodeShowFx.Drop(victim.Center, _player.transform.position + Vector3.up, new Color(0.35f, 1f, 0.45f), 0.7f);
                });
            }
        }

        private void Thirst(NodeStatus target, float dealt)
        {
            _thirstStock += dealt * Get(_passive, "lifestealPerStack") * Blood * 0.5f;
            if (_thirstStock < 15f)
                return;
            float damage = _thirstStock;
            _thirstStock = 0f;
            NodeShowFx.Splash(target.Center, 2.2f);
            foreach (NodeStatus other in Near(target.Center, 4f, target.Victim).Take(3))
            {
                Count("피의 갈증");
                NodeShowFx.Drop(target.Center, other.Center, NodeShowFx.Blood, 1.1f, () =>
                {
                    if (other == null) return;
                    NodeShowFx.Splash(other.Center, 1.2f);
                    Proc(other.Victim, damage, ProcKind.Thirst);
                    Imprint(other, 1, default, false, true);
                });
            }
        }

        private void Ram(NodeStatus target, DamageDealtInfo info)
        {
            if (Has("ramStun"))
            {
                CrowdControl.Of(info.Target)?.ApplyStun(P("ramStun"));
                target.StunnedUntil = Time.time + 1.2f;
            }
            if (Has("ramStack") && (_ramStacked & 1) == 0)
            {
                _ramStacked |= 1;
                AddBlood((int)P("ramStack"));
            }
            if (Has("ramStatus") && target.Alive)
            {
                float n = P("ramStatus");
                Imprint(target, Mathf.FloorToInt(n) + (Random.value < n % 1f ? 1 : 0), info, false, true);
            }
            if (Has("ramPop") && target.Any)
                Later(0.08f, () => Pop(target));
            if (Has("ramShare"))
            {
                var group = Near(target.Center, 4f);
                if (group.Count > 0)
                {
                    int fire = Mathf.Min(group.Max(s => s.Fire), NodeStatus.FireCap - 1);
                    int cracks = Mathf.Min(group.Max(s => s.Cracks), 2);
                    if ((_ramStacked & 4) == 0 && (fire > 0 || cracks > 0))
                    {
                        _ramStacked |= 4;
                        foreach (NodeStatus s in group)
                            NodeFxLibrary.Fly(target.Center, s, El.Colors[fire > 0 ? El.Fire : El.Earth], 0.6f, _ => { });
                    }
                    foreach (NodeStatus s in group)
                    {
                        s.Fire = fire;
                        s.Cracks = cracks;
                        if (fire > 0) s.FireTime = Time.time;
                    }
                }
            }
            if (Has("dashToSkill") && _dashSkillReady)
            {
                _dashSkillReady = false;
                _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, 1f);
            }
            if (Has("shock") && (_ramStacked & 2) == 0)
            {
                _ramStacked |= 2;
                float damage = info.Amount * 0.5f;
                Vector3 forward = _player.transform.forward;
                for (int wave = 0; wave < 4; wave++)
                    KnightFx.Slash(new CrescentShape { Position = target.Center, Forward = forward, Radius = 2f + wave * 1.3f, Arc = 90f + wave * 8f, Width = 2.4f, Height = 0f, Delay = wave * 0.07f, Duration = 0.34f });
                foreach (NodeStatus other in Near(target.Center + forward * 1.5f, 4f, info.Target).Take(3))
                {
                    Count("충격파");
                    Fx.Hit(other.Center, forward, NodeShowFx.Gold, true);
                    Proc(other.Victim, damage, ProcKind.Shock);
                }
            }
        }

        private void SpinHit(NodeStatus target)
        {
            if (!Has("blade"))
                return;
            var others = Near(target.Center, 6f, target.Victim);
            NodeStatus victim = others.Count > 0 ? others[Random.Range(0, others.Count)] : target;
            Count("피의 칼날");
            float damage = Get(_strike, "damagePerTick") * 0.35f;
            NodeShowFx.Axe(_player.transform, target.Center, victim, NodeShowFx.Blood, 0.9f, _ =>
            {
                if (victim == null) return;
                Proc(victim.Victim, damage, ProcKind.Blade);
            });
        }

        private void UltHit()
        {
            if (Has("uStack"))
                AddBlood((int)P("uStack"));
            if (Has("axeStorm") && ++_ultTicks % 4 == 0)
            {
                float damage = Get(_ult, "spinDamagePerTick") * 0.4f;
                Vector3 from = _player.transform.position + Vector3.up;
                var others = Near(from, 8f);
                for (int i = 0; i < 4 && others.Count > 0; i++)
                {
                    NodeStatus victim = others[(i + _ultTicks) % others.Count];
                    Count("도끼 폭풍");
                    NodeShowFx.Axe(_player.transform, from, victim, NodeShowFx.Gold, 1.1f, _ =>
                    {
                        if (victim != null) Proc(victim.Victim, damage, ProcKind.Storm);
                    });
                }
            }
        }

        private void OnKill(NodeStatus dead, ProcKind by, Source source, int depth)
        {
            if (dead == null)
                return;
            Count("처치");
            dead.Dead = true;
            Vector3 center = dead.Center;

            if (_sandbox)
                _player.OnEnemyKilled();

            if (Has("dashReset") && Time.time >= _nextDashReset)
            {
                _nextDashReset = Time.time + 0.3f;
                _player.SkillFsm.ReduceCooldown(SkillSlotId.Dash, 900f);
            }
            if (Has("skKill"))
                _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, P("skKill"));
            if (Has("extend") && Time.time <= _ultUntil)
                ExtendUlt(ref _ultExtended, 0.5f);
            if (Has("burst") && (by != ProcKind.Burst || depth < 3))
                Burst(center, by == ProcKind.Burst ? depth + 1 : 1);
            if (Has("skSpread") && source == Source.Spin)
                foreach (NodeStatus other in Near(center, 4f).Take(3))
                {
                    if (dead.Fire > 0) { other.Fire = Mathf.Min(NodeStatus.FireCap - 1, other.Fire + dead.Fire); other.FireTime = Time.time; }
                    other.Cracks = Mathf.Min(2, other.Cracks + dead.Cracks);
                    if (dead.Wet) other.WetUntil = Time.time + 4f;
                    NodeShowFx.Drop(center, other.Center, El.Colors[dead.Fire > 0 ? El.Fire : El.Earth], 1.2f,
                        () => NodeShowFx.Blast(center, 1.4f, El.Colors[dead.Fire > 0 ? El.Fire : El.Earth]));
                }
            ElementKill(dead);
        }

        private void Burst(Vector3 center, int depth)
        {
            Later(0.12f, () =>
            {
                Count("피 폭발");
                NodeShowFx.Splash(center + Vector3.up * 0.6f, 3f);
                int previous = _burstDepth;
                _burstDepth = depth;
                foreach (NodeStatus other in Near(center, 3f).Take(2))
                    Proc(other.Victim, 60f, ProcKind.Burst);
                _burstDepth = previous;
            });
        }

        private void ExtendUlt(ref int used, float seconds)
        {
            if (used * seconds >= 3f)
                return;
            used++;
            Add(_ult, "spinDuration", seconds);
            Add(_ult, "duration", seconds);
            _ultUntil += seconds;
        }

        private void OnCasting(SkillUsedInfo info)
        {
            if (!_knight)
            {
                if (info.Slot == SkillSlotId.Dash)
                    _dashUntil = Time.time + 0.3f;
                else if (info.Slot == SkillSlotId.Weapon)
                    _skillUntil = Time.time + 0.75f;
                else if (info.Slot == SkillSlotId.Ultimate)
                {
                    _ultLandAt = Time.time;
                    _ultUntil = Time.time + 1.5f;
                }
                return;
            }
            if (info.Slot == SkillSlotId.Weapon)
            {
                Set(_strike, "tickCount", _baseTicks + (Frenzy >= 5 && Random.value < P("skTickFrenzy") ? 1 : 0));
                _skillUntil = Time.time + 0.75f;
            }
            else if (info.Slot == SkillSlotId.Ultimate)
            {
                Set(_ult, "spinDuration", _baseSpinDuration);
                Set(_ult, "duration", _baseUltDuration);
                _ultLandAt = Time.time + Get(_ult, "riseDuration") + Get(_ult, "diveDuration") - 0.05f;
                _ultUntil = Time.time + _baseUltDuration;
                _ult.SecondLeap = null;
                if (Has("secondLeap"))
                {
                    _ult.SecondLeap = SecondLeap;
                    Add(_ult, "duration", _ult.SecondLeapDuration);
                    _ultUntil += _ult.SecondLeapDuration;
                }
                _ultExtended = _eyeExtended = _ultTicks = 0;
            }
            else if (info.Slot == SkillSlotId.Dash)
            {
                _dashUntil = Time.time + Get(_dash, "duration") + 0.05f;
                _ramStacked = 0;
                _dashSkillReady = true;
            }
        }

        private void OnUsed(SkillUsedInfo info)
        {
            if (info.Slot != SkillSlotId.Dash)
                WindSkill();
            if (!_knight)
            {
                if (info.Slot == SkillSlotId.Dash)
                    WindDash();
                return;
            }
            if (info.Slot == SkillSlotId.Dash)
            {
                bool nearStatus = Near(_player.transform.position, 8f).Any(s => s.Any);
                float cut = (Frenzy >= 3 ? P("dashCDFrenzy") : 0f) + (nearStatus ? P("dashCDStatus") : 0f);
                if (Has("killMS") && _passive != null && Frenzy >= (int)Get(_passive, "maxStacks") && _extraDash)
                {
                    _extraDash = false;
                    Later(0.3f, () => _player.SkillFsm.ReduceCooldown(SkillSlotId.Dash, 900f));
                    Later(3f, () => _extraDash = true);
                }
                if (cut > 0f)
                    Later(0.05f, () => _player.SkillFsm.ReduceCooldown(SkillSlotId.Dash, _dash.Cooldown * cut));
                WindDash();
                if (Has("afterDash"))
                    Later(_dash.Duration, () =>
                    {
                        if (_player.Weapon.Weapon is ChainWeapon chain)
                        {
                            chain.ForceFinisher();
                        }
                    });
            }
            else if (info.Slot == SkillSlotId.Weapon)
            {
                if (BloodFull && Has("skCDBlood"))
                    Later(0.7f, () => _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, _strike.Cooldown * P("skCDBlood")));
                if (Has("recast") && Time.time >= _nextRecast)
                {
                    _nextRecast = Time.time + 4f;
                    Later(0.7f, () =>
                    {
                        _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, 900f);
                        Fx.Shockwave(_player.transform.position + Vector3.up * 0.1f, NodeShowFx.Gold, 2f);
                    });
                }
                Later(0.66f, SkillEnd);
            }
            else if (info.Slot == SkillSlotId.Ultimate)
            {
                Later(Mathf.Max(0f, _ultLandAt - Time.time) + 0.1f, Landing);
                Later(_baseUltDuration, UltEnd);
            }
        }

        private void SkillEnd()
        {
            Vector3 at = _player.transform.position;
            float radius = Get(_strike, "strikeRadius");
            if (Has("pull"))
                _player.SkillFsm.Context.PullToward(at, radius * 1.8f, 3f);
            if (Has("skFinisher"))
            {
                var steps = _weapon.steps;
                float damage = _weapon.baseDamage * steps[steps.Length - 1].damageMultiplier;
                KnightFx.Slash(new CrescentShape { Position = at + Vector3.up * 0.9f, Forward = _player.transform.forward, Radius = radius * 1.2f, Arc = 360f, Width = 2.6f, Height = 0.2f, Duration = 0.4f, Finisher = true });
                NodeShowFx.Splash(at + Vector3.up * 0.5f, radius);
                foreach (NodeStatus s in Near(at, radius))
                {
                    Count("돌진 끝 3타");
                    Proc(s.Victim, damage, ProcKind.Bonus);
                    Finisher(s, new DamageDealtInfo(s.Victim, damage, false, !s.Alive));
                }
            }
            if (Has("skPop"))
                foreach (NodeStatus s in Near(at, radius + 1f))
                    Pop(s);
        }

        private void Landing()
        {
            Vector3 at = _player.transform.position;
            var targets = Near(at, Get(_ult, "spinRadius"));
            if (Has("landDmg"))
                foreach (NodeStatus s in targets)
                    Proc(s.Victim, P("landDmg"), ProcKind.Bonus);
            if (Has("crack"))
                for (int i = 0; i < 4; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, i * 90f, 0f) * _player.transform.forward;
                    for (int k = 1; k <= 4; k++)
                    {
                        Vector3 spot = at + dir * (1.5f * k);
                        spot.y = 0.1f;
                        Later(0.07f * k, () =>
                        {
                            NodeShowFx.Blast(spot + Vector3.up * 0.3f, 2f, new Color(1f, 0.45f, 0.08f));
                            NodeFxLibrary.Burst(impactFx[El.Earth], spot, 1.6f);
                        });
                    }
                    Fx.Beam(at + Vector3.up * 0.15f, at + dir * 6.5f + Vector3.up * 0.15f, new Color(1f, 0.4f, 0.05f), 1.1f, 0.9f);
                    for (float d = 1.5f; d <= 6f; d += 1.5f)
                        foreach (NodeStatus s in Near(at + dir * d, 1f))
                        {
                            Count("착지 균열");
                            Proc(s.Victim, 40f, ProcKind.Crack);
                        }
                }
            if (Has("earthRes"))
                EarthRing(at);
            if (Has("landFrenzy"))
                AddFrenzy(Mathf.FloorToInt(P("landFrenzy") * targets.Count));
            foreach (NodeStatus s in targets)
            {
                if (Has("landStatus"))
                    Imprint(s, (int)P("landStatus"), default, true, true);
                if (Has("earthRes") && s.Alive)
                {
                    s.Cracks = 3;
                    Quake(s);
                }
            }
        }

        private void SecondLeap(bool landed)
        {
            if (!landed)
            {
                Count("두 번째 도약");
                if (_player.TryGetComponent(out CharacterAnimator animator))
                    animator.ReplaySkillMotion();
                return;
            }
            float radius = Get(_ult, "spinRadius") * 1.3f;
            foreach (NodeStatus s in Near(_player.transform.position, radius))
            {
                Proc(s.Victim, 80f, ProcKind.Bonus);
                Pop(s);
            }
        }

        private void UltEnd()
        {
            if (Time.time < _ultUntil - 0.05f)
            {
                Later(_ultUntil - Time.time, UltEnd);
                return;
            }
            if (Has("ultStorm"))
                _ultStormUntil = Time.time + 8f;
        }

        private void Update()
        {
            if (!_ready)
                return;

            for (int i = _queue.Count - 1; i >= 0; i--)
                if (i < _queue.Count && Time.time >= _queue[i].at)
                {
                    System.Action run = _queue[i].run;
                    _queue.RemoveAt(i);
                    run();
                }

            _damageLog.RemoveAll(e => Time.time - e.at > 5f);

            if (_invincible && _player.Health.CurrentHealth < MaxHp * 0.25f)
            {
                _player.Heal(MaxHp);
            }

            if (_player.Weapon.Weapon is ChainWeapon chain)
                TrackSwing(chain);

            ElementTick();
            BuffLook();
            _dome?.MoveTo(_player.transform.position + Vector3.up * 0.2f);
            SandboxUpdate();

            if (Time.time < _nextDynamic)
                return;
            _nextDynamic = Time.time + 0.2f;
            Dynamic();
        }

        private void TrackSwing(ChainWeapon chain)
        {
            int step = (int)Get(chain, "activeStep");
            if (step == _previousCombo)
                return;
            int previous = _previousCombo;
            _previousCombo = step;

            if (step == 1 && Has("whirl2"))
            {
                Vector3 at = _player.transform.position;
                ModelSpin.Begin(_player.transform, 1440f);
                Later(0.3f, () => ModelSpin.End(_player.transform));
                KnightFx.Slash(new CrescentShape { Position = at + Vector3.up * 0.9f, Forward = _player.transform.forward, Radius = 3.4f, Arc = 360f, Width = 1.7f, Height = 0.2f, Delay = 0.1f, Duration = 0.3f });
                Fx.Shockwave(at + Vector3.up * 0.1f, NodeShowFx.Gold, 3.2f);
            }

            if (previous != chain.ComboCount - 1)
                return;
            if (Has("flow"))
            {
                _flowUntil = Time.time + 3f;
                Buff("흐름", PlayerStatId.AttackSpeed, P("flow"), 3f);
            }
            if (Has("comboDash")) _player.SkillFsm.ReduceCooldown(SkillSlotId.Dash, P("comboDash"));
            if (Has("comboSkill")) _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, P("comboSkill"));
            if (Has("catalyst") && BloodFull)
                foreach (NodeStatus s in Near(_player.transform.position, 5f).Take(3))
                {
                    NodeShowFx.Drop(_player.transform.position + Vector3.up, s.Center, NodeShowFx.Blood, 0.9f, () => Imprint(s, 1, default, false, true));
                }
        }

        private void Dynamic()
        {
            var near = Near(_player.transform.position, 8f);
            int status = Mathf.Min(5, near.Count(s => s.Any));
            float attack = P("as") + (BloodFull ? P("asBlood") : 0f) + P("asStatus") * status;
            float move = P("ms");
            RushBuff();
            float guard = (Has("berserk") ? 0.1f : 0f) + (status > 0 ? Mathf.Min(0.5f, P("drStatus")) : 0f) + (Time.time <= _skillUntil ? P("skDR") : 0f);

            float shield = _player.Health.CurrentShield;
            if (Has("overShield") && shield > 0.5f)
            {
                if (_dome == null)
                    {
                    _dome = NodeFxLibrary.Hold(El.Wind, "Dome", _player.transform.position, 1f);
                    _dome?.SetTint(NodeShowFx.Gold);
                }
                if (shield > _shieldShown + 1f && Time.time >= _nextShieldText)
                {
                    _nextShieldText = Time.time + 0.6f;
                    Fx.Shockwave(_player.transform.position + Vector3.up * 0.1f, NodeShowFx.Gold, 1.6f);
                    _shieldShown = shield;
                }
            }
            else
            {
                _dome?.Kill();
                _dome = null;
                _shieldShown = 0f;
            }

            _player.Stats.RemoveModifiers(_dynamicSource);
            if (attack > 0f) _player.Stats.AddModifier(PlayerStatId.AttackSpeed, new StatModifier(_dynamicSource, StatModifierType.PercentAdd, attack));
            if (move > 0f) _player.Stats.AddModifier(PlayerStatId.MoveSpeed, new StatModifier(_dynamicSource, StatModifierType.PercentAdd, move));
            if (guard > 0f) _player.Stats.AddModifier(PlayerStatId.IncomingDamageTaken, new StatModifier(_dynamicSource, StatModifierType.PercentAdd, -Mathf.Min(0.3f, guard)));

            if (Time.time < _ultStormUntil)
                AddFrenzy(99);
        }
    }
}
