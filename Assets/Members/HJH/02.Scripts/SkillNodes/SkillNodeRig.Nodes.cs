using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.KYR._01.Scripts.Stats;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed partial class SkillNodeRig
    {
        private const int MaxDrops = 3, MaxBlades = 5, MaxRocks = 3;

        private sealed class Zone
        {
            public Vector3 At, Drift;
            public float Until, Next, Every;
            public Action<Vector3> Tick;
        }

        private readonly List<Zone> _zones = new();
        private FxOrbit _bladeOrbit, _rockOrbit;
        private int _blades, _rocks, _bladesThrown, _geysers;
        private float _nextBlade, _nextZapStop;
        private int _liveArcs;

        private static Vector3 Ground(Vector3 at) => new(at.x, 0.1f, at.z);

        private void Feel(float stop, float shake) => _player.SkillFsm.Context.PlayHitFeel(stop, shake);

        private void Area(Vector3 center, float radius, float damage, Action<NodeStatus> also = null)
        {
            foreach (NodeStatus other in Near(center, radius))
            {
                also?.Invoke(other);
                Proc(other.Victim, damage, ProcKind.Reaction);
            }
        }

        private void ResetNodes()
        {
            _zones.Clear();
            ClearBuffs();
            _liveArcs = 0;
            _blades = _rocks = _bladesThrown = _geysers = 0;
            _bladeOrbit?.SetCount(0);
            _rockOrbit?.SetCount(0);
        }

        private void NodeTick()
        {
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                Zone zone = _zones[i];
                zone.At += zone.Drift * Time.deltaTime;
                if (Time.time >= zone.Next)
                {
                    zone.Next = Time.time + zone.Every;
                    zone.Tick(zone.At);
                }
                if (Time.time >= zone.Until)
                    _zones.RemoveAt(i);
            }

            if (!Equipped(El.Wind))
            {
                if (_blades > 0) SetBlades(0);
                return;
            }
            if (_player.Mover.Body.velocity.sqrMagnitude > 1f && Time.time >= _nextBlade)
                SetBlades(_blades + 1);
        }

        private void SetBlades(int count)
        {
            _blades = Mathf.Clamp(count, 0, MaxBlades);
            _nextBlade = Time.time + 0.7f;
            if (_bladeOrbit == null)
                _bladeOrbit = ElementNodeFx.Orbit(_player.transform, "FX_Wind_Blade", 1.1f, 1.35f, 260f);
            _bladeOrbit.SetCount(_blades, Has("aSharp") ? 1.15f : 0.8f);
        }

        private void WindDash()
        {
            if (Equipped(El.Wind))
                SetBlades(Has("aLong") ? MaxBlades : _blades + 2);
        }

        private void WindSkill()
        {
            if (!Equipped(El.Wind) || !Has("windRes"))
                return;
            Later(0.15f, () =>
            {
                var near = Near(_player.transform.position, 9f);
                Vector3 from = _player.transform.position + Vector3.up;
                for (int i = 0; i < 5; i++)
                {
                    Vector3 out_ = from + Quaternion.Euler(0f, i * 72f, 0f) * _player.transform.forward * 5f;
                    Throw(from, near.Count > 0 ? near[i % near.Count] : null, out_);
                }
                Reacted("칼바람");
            });
        }

        private void ReleaseBlades(NodeStatus first)
        {
            if (_blades <= 0 || first == null || !Equipped(El.Wind))
                return;
            int count = _blades;
            var targets = new List<NodeStatus> { first };
            targets.AddRange(Near(first.Center, 5f, first.Victim));
            for (int i = 0; i < count; i++)
                Throw(_bladeOrbit != null ? _bladeOrbit.ItemPosition(i) : _player.transform.position + Vector3.up, targets[i % targets.Count], first.Center);
            SetBlades(0);
            _nextBlade = Time.time + 1.2f;
            Reacted("칼바람");
            Feel(0.02f, 0.15f);

            if (Has("aTail"))
            {
                _tailUntil = Time.time + 2f;
                Buff("뒷바람", PlayerStatId.MoveSpeed, 0.1f, 2f);
            }
            if (Has("aPull") && count >= 3)
                Whirl(Ground(first.transform.position), Vector3.zero, 1.15f, 2f, 10f);
            if (Has("aTornado") && (_bladesThrown += count) >= 10)
            {
                _bladesThrown = 0;
                Count("토네이도");
                Vector3 forward = first.transform.position - _player.transform.position;
                forward.y = 0f;
                Whirl(Ground(_player.transform.position), forward.normalized * 4.5f, 2.2f, 2.4f, 30f);
                Feel(0.04f, 0.3f);
            }
        }

        private void Whirl(Vector3 at, Vector3 drift, float scale, float time, float damage)
        {
            ElementNodeFx.Tornado(at, scale, time, drift);
            _zones.Add(new Zone
            {
                At = at,
                Drift = drift,
                Until = Time.time + time,
                Every = 0.3f,
                Tick = p =>
                {
                    _player.SkillFsm.Context.PullToward(p, 3f * scale, 1.6f);
                    Area(p, 2f * scale, damage * ReactionBoost(), s => ElementNodeFx.WindHit(s.Center, 0.6f));
                }
            });
        }

        private void Throw(Vector3 from, NodeStatus victim, Vector3 fallback)
        {
            float damage = 15f * (Has("aSharp") ? 1.4f : 1f) * ReactionBoost();
            float scale = Has("aSharp") ? 1.35f : 1f;
            Vector3 last = victim != null ? victim.Center : fallback;
            ElementNodeFx.Blade(from, () => victim != null ? last = victim.Center : last, scale, 0.24f, () =>
            {
                ElementNodeFx.WindHit(last, scale);
                if (victim != null)
                    Proc(victim.Victim, damage, ProcKind.Reaction);
            }, Has("aPierce"), () => _player.transform.position + Vector3.up);
        }

        private void Droplet(NodeStatus s, int amount)
        {
            if (s == null || !s.Alive || Time.time - s.DropTime < 0.3f)
                return;
            s.DropTime = Time.time;
            s.Drops += amount;
            ElementNodeFx.Splash(s.Center, 0.7f);
            if (s.Drops >= MaxDrops)
            {
                s.Drops = 0;
                Later(0.1f, () => Geyser(s));
            }
        }

        private void Geyser(NodeStatus s)
        {
            if (s == null)
                return;
            Vector3 ground = Ground(s.transform.position);
            ElementNodeFx.Geyser(ground, 1f);
            Reacted("물기둥");
            Feel(0.04f, 0.25f);
            float slow = Has("wSlow") ? 0.35f : 0.15f;
            Area(s.Center, 2.5f, 60f * ReactionBoost(), other =>
            {
                other.WetUntil = Time.time + 4f;
                CrowdControl.Of(other.Victim)?.ApplySlow(slow, 4f);
            });

            if (Has("wBless"))
            {
                NodeShowFx.Drop(s.Center, _player.transform.position + Vector3.up, El.Colors[El.Water], 0.9f, () => ElementNodeFx.Splash(_player.transform.position + Vector3.up, 1.1f));
                _player.Heal(MaxHp * 0.02f);
            }
            if (Has("wSpread"))
                Surge(ground, ground - Ground(_player.transform.position), s.Victim);
            if (Has("wPrison") && ++s.Geysers >= 2 && s.Alive)
            {
                s.Geysers = 0;
                s.StunnedUntil = Time.time + 1.2f;
                CrowdControl.Of(s.Victim)?.ApplyStun(1.2f);
                ElementNodeFx.Bubble(s.transform, 1.2f);
                Count("거품 감옥");
            }
            if (Has("wWave") && ++_geysers % 5 == 0)
                Later(0.15f, () =>
                {
                    ElementNodeFx.Tsunami(Ground(_player.transform.position), 6f);
                    Count("해일");
                    Feel(0.07f, 0.45f);
                    Later(0.25f, () => Area(_player.transform.position, 6.5f, 80f * ReactionBoost(), other => other.WetUntil = Time.time + 4f));
                });
        }

        private void Surge(Vector3 from, Vector3 direction, IDamageable source)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = _player.transform.forward;
            direction.Normalize();
            ElementNodeFx.Wave(from, direction, 6f, 0.5f);
            var hit = new HashSet<NodeStatus>();
            NodeStatus origin = NodeStatus.Of(source, this);
            for (int k = 1; k <= 6; k++)
            {
                Vector3 at = from + direction * k;
                Later(0.08f * k, () => Area(at + Vector3.up, 1.3f, 0f, other =>
                {
                    if (other == origin || !hit.Add(other))
                        return;
                    ElementNodeFx.Splash(other.Center, 1.2f);
                    Proc(other.Victim, 50f * ReactionBoost(), ProcKind.Reaction);
                    Droplet(other, 1);
                }));
            }
        }

        private void EarthHit(NodeStatus s, DamageDealtInfo info, bool fromSkill, int amount, bool force)
        {
            bool big = info.Target != null && info.Amount >= 60f;
            if (big || fromSkill || force)
                Crack(s);
            else if (++s.Taps >= 3)
            {
                s.Taps = 0;
                Crack(s);
            }
        }

        private void Crack(NodeStatus s)
        {
            if (s == null || !s.Alive || Time.time < s.StunnedUntil || Time.time - s.CrackTime < 0.25f)
                return;
            s.CrackTime = Time.time;
            if (++s.Cracks < 3)
                return;
            Quake(s);
        }

        private void Quake(NodeStatus s)
        {
            if (s == null || s.Cracks <= 0)
                return;
            s.Cracks = 0;
            s.StunnedUntil = Time.time + 1f;
            CrowdControl.Of(s.Victim)?.ApplyStun(1f);
            Vector3 ground = Ground(s.transform.position);
            ElementNodeFx.Spikes(ground, 1.2f);
            Reacted("균열 기절");
            Feel(0.06f, 0.35f);
            Area(s.Center, 2.2f, 40f * ReactionBoost());

            if (Has("eVuln"))
                SpikeRow(ground, ground - Ground(_player.transform.position), s);
            if (Has("eLight"))
            {
                ElementNodeFx.Quake(ground, 1f, 3f);
                _zones.Add(new Zone
                {
                    At = ground,
                    Until = Time.time + 3f,
                    Next = Time.time + 0.8f,
                    Every = 1f,
                    Tick = p => Area(p + Vector3.up, 2.3f, 25f * ReactionBoost(), Crack)
                });
            }
            if (Has("eShard"))
            {
                var others = Near(s.Center, 6f, s.Victim);
                Vector3 from = s.Center;
                for (int i = 0; i < 6 && others.Count > 0; i++)
                {
                    NodeStatus other = others[i % others.Count];
                    Vector3 last = other.Center;
                    ElementNodeFx.Rock(from, () => other != null ? last = other.Center : last, 0.3f + 0.02f * i, () =>
                    {
                        ElementNodeFx.Spikes(Ground(last), 0.45f);
                        if (other != null)
                            Proc(other.Victim, 30f * ReactionBoost(), ProcKind.Reaction);
                    });
                }
            }
            if (Has("eAfter"))
                GatherRock();
            if (Has("eArmor"))
            {
                Vector3 from = s.Center;
                ElementNodeFx.Rock(from, () => _player.transform.position + Vector3.up, 0.35f, () => ElementNodeFx.Spikes(Ground(_player.transform.position), 0.5f));
                _player.AddShield(MaxHp * 0.05f);
            }
        }

        private void SpikeRow(Vector3 from, Vector3 direction, NodeStatus origin)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = _player.transform.forward;
            direction.Normalize();
            ElementNodeFx.SpikeLine(from, direction, 5, 1.2f);
            var hit = new HashSet<NodeStatus> { origin };
            for (int k = 1; k <= 5; k++)
            {
                Vector3 at = from + direction * (1.2f * k);
                Later(0.06f * k, () => Area(at + Vector3.up, 1.3f, 0f, other =>
                {
                    if (hit.Add(other))
                        Proc(other.Victim, 40f * ReactionBoost(), ProcKind.Reaction);
                }));
            }
        }

        private void GatherRock()
        {
            if (_rockOrbit == null)
                _rockOrbit = ElementNodeFx.Orbit(_player.transform, "FX_Earth_Rock", 1.4f, 1.5f, 160f);
            if (_rocks >= MaxRocks)
                return;
            _rockOrbit.SetCount(++_rocks, 2.2f);
            if (_rocks < MaxRocks)
                return;
            Later(1.1f, () =>
            {
                var near = Near(_player.transform.position, 10f);
                for (int i = 0; i < MaxRocks && near.Count > 0; i++)
                {
                    NodeStatus other = near[i % near.Count];
                    Vector3 last = other.Center;
                    ElementNodeFx.Rock(_rockOrbit.ItemPosition(i), () => other != null ? last = other.Center : last, 0.28f, () =>
                    {
                        ElementNodeFx.Spikes(Ground(last), 0.9f);
                        if (other != null)
                            Proc(other.Victim, 70f * ReactionBoost(), ProcKind.Reaction);
                    });
                }
                _rocks = 0;
                _rockOrbit.SetCount(0);
                Count("바위 위성");
                Feel(0.05f, 0.3f);
            });
        }

        private void EarthRing(Vector3 at)
        {
            if (!Equipped(El.Earth))
                return;
            for (int i = 0; i < 10; i++)
                ElementNodeFx.Spikes(Ground(at + Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * 3.2f), 0.9f);
        }

        private void Arc(NodeStatus s, float hit, bool second)
        {
            if (s == null || _popDepth > 6)
                return;
            s.ShockedAt = Time.time;
            float damage = Mathf.Max(12f, hit * 0.3f) * (Has("bHigh") ? 1.4f : 1f) * (s.Wet && Has("wSteam") ? 1.5f : 1f) * ReactionBoost() * (second ? 0.5f : 1f);
            var chain = Near(s.Center, 6f, s.Victim).Take(3 + (Has("boltRes") ? 1 : 0)).ToList();
            Vector3 previous = s.Center;
            bool show = _liveArcs < (second ? 2 : 3);
            if (show)
            {
                _liveArcs++;
                Later(0.3f, () => _liveArcs = Mathf.Max(0, _liveArcs - 1));
                ElementNodeFx.Spark(previous, 1.2f);
            }
            for (int i = 0; show && i < chain.Count; i++)
            {
                Vector3 from = previous, to = chain[i].Center;
                Later(0.035f * i, () =>
                {
                    ElementNodeFx.Zap(from, to);
                    if (!second)
                        ElementNodeFx.Spark(to);
                });
                previous = to;
            }

            Vector3 start = s.Center;
            Later(0.035f * chain.Count + (second ? 0f : 0.09f), () =>
            {
                if (!second && show)
                {
                    ElementNodeFx.Pop(start, 0.75f);
                    float stop = Time.time >= _nextZapStop ? 0.03f : 0f;
                    if (stop > 0f)
                        _nextZapStop = Time.time + 1.2f;
                    Feel(stop, 0.2f);
                }
                _popDepth++;
                foreach (NodeStatus other in chain)
                {
                    if (other == null)
                        continue;
                    if (show && !second)
                        ElementNodeFx.Pop(other.Center, 0.85f);
                    else if (show)
                        ElementNodeFx.Spark(other.Center, 1f);
                    other.ShockedAt = Time.time;
                    Proc(other.Victim, damage, ProcKind.Reaction);
                    if (Has("bOver") && !second)
                        Later(0.08f, () => Arc(other, hit, true));
                }
                _popDepth--;
            });

            if (second)
                return;
            Reacted("감전 갈래");
            if (Has("bStatic")) { _staticBonus = Mathf.Min(0.15f, _staticBonus + 0.03f); _staticUntil = Time.time + 4f; Buff("정전기", PlayerStatId.AttackSpeed, _staticBonus, 4f); }
            if (Has("bStrike") && ++_strikeCount % 5 == 0)
                Thunder(s.transform.position);
        }

        private void Thunder(Vector3 at)
        {
            Vector3 ground = Ground(at);
            for (int i = 0; i < 6; i++)
            {
                Vector3 sky = ground + new Vector3(UnityEngine.Random.Range(-2f, 2f), 7f, UnityEngine.Random.Range(-0.5f, 2f));
                Later(0.03f * i, () => ElementNodeFx.Zap(sky, ground + Vector3.up * 0.5f, 0.07f));
            }
            Later(0.2f, () =>
            {
                ElementNodeFx.Pop(ground + Vector3.up * 0.6f, 1.7f);
                Count("낙뢰");
                Feel(0.08f, 0.5f);
                Area(ground + Vector3.up, 3f, 120f * ReactionBoost());
            });
        }
    }
}
