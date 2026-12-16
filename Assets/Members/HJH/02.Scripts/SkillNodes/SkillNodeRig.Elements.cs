using System.Collections.Generic;
using System.Linq;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH.TEST.FireElement;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Members.KYR._01.Scripts.Stats;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public sealed partial class SkillNodeRig
    {
        private float _staticUntil, _staticBonus;
        private int _strikeCount, _popDepth;
        private readonly List<(Vector3 at, float until, float next)> _fireZones = new();

        private void Imprint(NodeStatus s, int amount, DamageDealtInfo info, bool fromSkill, bool force = false)
        {
            if (s == null || !s.Alive || amount <= 0)
                return;

            bool wet = s.Wet;
            int extra = wet ? 1 : 0;

            if (Equipped(El.Water))
                Droplet(s, force ? amount : 1);

            if (Equipped(El.Fire) && (force || Time.time - s.FireTime >= 0.3f))
            {
                s.FireTime = Time.time;
                s.Fire += amount + extra;
                if (s.Fire >= NodeStatus.FireCap)
                    Later(0.12f, () => Explode(s, false));
            }

            if (Equipped(El.Fire) && Has("fireRes") && HitSource.Current == HitSourceKind.Weapon && s.Fire >= NodeStatus.FireCap - 1)
                Later(0.05f, () => Explode(s, false));

            if (Equipped(El.Earth))
                EarthHit(s, info, fromSkill, amount, force);

            if (Equipped(El.Bolt))
            {
                if (Time.time - s.ChainStart > 1f) { s.ChainStart = Time.time; s.ChainHits = 0; }
                s.ChainHits += amount + extra + (Has("boltRes") && fromSkill ? 1 : 0);
                if (info.IsWeakpoint || s.ChainHits >= (Has("bShort") ? 2 : 3))
                {
                    s.ChainHits = 0;
                    Arc(s, info.Target != null ? info.Amount : 40f, false);
                }
            }
        }

        private float ReactionBoost()
        {
            float mul = 1f + P("reactDmg");
            if (Time.time <= _skillUntil) mul += P("skReact");
            if (Time.time <= _ultUntil) mul += P("uReact");
            if (Time.time <= _dashUntil) mul += P("ramReact");
            if (Time.time < _ultStormUntil) mul += 0.5f;
            return mul;
        }

        private void Reacted(string name)
        {
            Count(name);
            if (Has("healReact")) _player.Heal(MaxHp * P("healReact"));
            if (Has("reactFrenzy")) AddFrenzy(1);
            if (Has("skCDReact")) _player.SkillFsm.ReduceCooldown(SkillSlotId.Weapon, P("skCDReact"));
            if (Time.time <= _ultUntil)
            {
                if (Has("uCDReact")) _player.SkillFsm.ReduceCooldown(SkillSlotId.Ultimate, P("uCDReact"));
                if (Has("eyeStorm") && Time.time >= _ultLandAt) ExtendUlt(ref _eyeExtended, 0.3f);
            }
        }

        private void Explode(NodeStatus s, bool mini)
        {
            if (s == null || s.Fire <= 0 || _popDepth > 6)
                return;

            s.Fire = 0;
            Vector3 at = s.Center;
            bool steam = s.Wet && Has("wSteam");
            float damage = 60f * ReactionBoost() * (steam ? 1.5f : 1f) * (mini ? 0.5f : 1f);
            float radius = steam ? 4f : 3f;
            FireFx.Explosion(at, mini ? radius * 0.38f : radius * 0.8f, !mini);
            _player.SkillFsm.Context.PlayHitFeel(0.03f, 0.2f);
            Reacted("화상 폭발");

            _popDepth++;
            var near = Near(at, radius);
            foreach (NodeStatus other in near)
            {
                bool burning = other != s && other.Fire > 0;
                Proc(other.Victim, damage, ProcKind.Reaction);
                if (burning && Has("fChain") && !mini)
                    Later(0.14f, () => Explode(other, true));
            }
            if (Has("fSea") && !mini)
            {
                _fireZones.Add((s.transform.position, Time.time + 3f, Time.time + 0.5f));
                GroundFlames(s.transform.position, radius);
            }
            if (Has("fSpark") && !mini)
                foreach (NodeStatus other in near.Where(o => o != s && o.Alive).OrderBy(_ => Random.value).Take(3))
                    NodeFxLibrary.Fly(at, other, El.Colors[El.Fire], 0.15f, _ =>
                    {
                        other.Fire = Mathf.Min(NodeStatus.FireCap - 1, other.Fire + 1);
                        other.FireTime = Time.time;
                    });
            _popDepth--;
        }

        private void Pop(NodeStatus s)
        {
            if (s == null || !s.Alive)
                return;
            if (s.Fire > 0) Explode(s, false);
            if (s.Cracks > 0) Quake(s);
            if (s.Wet && Equipped(El.Bolt)) Arc(s, 60f, false);
            if (s.Drops > 0) { s.Drops = 0; Geyser(s); }
        }

        private void ElementKill(NodeStatus dead)
        {
            Vector3 center = dead.Center;
            if (dead.Fire > 0)
            {
                if (Has("fCdr"))
                {
                    foreach (SkillSlotId slot in new[] { SkillSlotId.Weapon, SkillSlotId.Basic1, SkillSlotId.Basic2 })
                        _player.SkillFsm.ReduceCooldown(slot, 0.5f);
                    FireFx.Reflux(_player.transform.position);
                }
                if (Has("fSpread"))
                {
                    NodeStatus next = Near(center, 4.5f).FirstOrDefault();
                    if (next != null)
                    {
                        next.Fire = Mathf.Min(NodeStatus.FireCap, next.Fire + dead.Fire);
                        next.FireTime = Time.time;
                        NodeFxLibrary.Fly(center, next, El.Colors[El.Fire], 0.3f, _ =>
                        {
                            if (next.Fire >= NodeStatus.FireCap) Explode(next, false);
                        });
                    }
                }
                if (Has("fireRes"))
                    Buff("불의 공명", PlayerStatId.AttackSpeed, 0.1f, 2f);
                dead.Fire = 0;
            }
            if (dead.Wet && Has("waterRes"))
            {
                _player.AddShield(MaxHp * 0.04f);
                NodeShowFx.Drop(dead.Center, _player.transform.position + Vector3.up, El.Colors[El.Water], 1f, () => ElementNodeFx.Splash(_player.transform.position + Vector3.up, 1.3f));
            }
            if (Time.time < dead.StunnedUntil && Has("eCollapse"))
            {
                Vector3 ground = Ground(dead.transform.position);
                ElementNodeFx.Boulder(ground, () =>
                {
                    Count("낙석");
                    Feel(0.09f, 0.55f);
                    Area(ground + Vector3.up, 3f, 120f * ReactionBoost(), other =>
                    {
                        other.StunnedUntil = Time.time + 1f;
                        CrowdControl.Of(other.Victim)?.ApplyStun(1f);
                    });
                });
            }
            if (Time.time - dead.ShockedAt < 3f && Has("bDischarge"))
                foreach (NodeStatus other in Near(center, 6f).Take(5))
                {
                    ElementNodeFx.Zap(center, other.Center);
                    ElementNodeFx.Pop(other.Center, 0.5f);
                    Proc(other.Victim, 12f * ReactionBoost(), ProcKind.Reaction);
                }
        }

        private static void GroundFlames(Vector3 at, float radius)
        {
            var holder = new GameObject("KnightFireZone");
            holder.transform.position = new Vector3(at.x, FireFx.GroundY(at + Vector3.up), at.z);
            GameObject flames = FireFx.GroundFire(holder.transform, radius * 0.75f);
            if (flames != null)
                {
                    Transform sheet = flames.transform.Find("Sheet");
                    if (sheet != null)
                        sheet.gameObject.SetActive(false);
                }

            if (flames != null)
                foreach (ParticleSystem particles in flames.GetComponentsInChildren<ParticleSystem>())
                {
                    var emission = particles.emission;
                    emission.rateOverTimeMultiplier *= 0.22f;
                    var main = particles.main;
                    var tint = main.startColor;
                    Color deep = new(1f, 0.55f, 0.3f, 0.7f);
                    main.startColor = new ParticleSystem.MinMaxGradient(tint.color * deep);
                }
            Destroy(holder, 3.2f);
        }

        private void ElementTick()
        {
            if (Time.time > _staticUntil)
                _staticBonus = 0f;

            for (int i = _fireZones.Count - 1; i >= 0; i--)
            {
                var zone = _fireZones[i];
                if (Time.time < zone.next)
                    continue;
                foreach (NodeStatus s in Near(zone.at, 2.8f))
                {
                    s.Fire++;
                    s.FireTime = Time.time;
                    if (s.Fire >= NodeStatus.FireCap)
                        Explode(s, false);
                }
                if (Time.time >= zone.until)
                    _fireZones.RemoveAt(i);
                else
                    _fireZones[i] = (zone.at, zone.until, Time.time + 1f);
            }

            NodeTick();
        }
    }
}
