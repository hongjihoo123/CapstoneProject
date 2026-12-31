using System;
using System.Collections.Generic;
using Members.JJH._02_Scripts.Systems.ModuleSystem;
using Members.KYR._01.Scripts.Currency;
using Members.KYR._01.Scripts.Modules;
using Members.KYR._01.Scripts.Player;
using RobotWeapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Members.KYR._01.Scripts.Relic
{
    public class RelicInventory : AbstractModule
    {
        public const int Capacity = 9;

        private sealed class Owned
        {
            public RelicSo Relic;
            public readonly List<RelicEffect> Effects = new();
        }

        [SerializeField] private List<RelicSo> debugRelics = new();
        [SerializeField] private RelicTagSo debugTag;
        [SerializeField] private RelicPickup dropPrefab;
        [SerializeField] private float dropDistance = 1.5f;

        private readonly List<Owned> _owned = new();
        private readonly List<RelicSo> _relics = new();
        private readonly Dictionary<RelicTagSo, int> _tagCounts = new();
        private readonly Dictionary<RelicTagSo, RelicTagSo.Tier> _activeTiers = new();
        private readonly HashSet<RelicTagSo> _tagBuffer = new();
        private readonly Dictionary<RelicTagSo, List<RelicEffect>> _tierEffects = new();

        private PlayerAgent _player;
        private PlayerStatsModule _stats;
        private PlayerWeapon _weapon;
        private RelicContext _context;

        public static RelicInventory Current { get; private set; }

        public IReadOnlyList<RelicSo> Relics => _relics;
        public IReadOnlyDictionary<RelicTagSo, int> TagCounts => _tagCounts;
        public bool IsFull => _owned.Count >= Capacity;

        public event Action Changed;
        public event Action<RelicPickup> SwapRequested;

        public void TryPickup(RelicPickup pickup)
        {
            if (pickup == null || pickup.Relic == null)
                return;

            RelicSo relic = pickup.Relic;
            if (pickup.Price > 0)
            {
                CurrencyService currency = GameBootstrap.Currency;
                if (currency != null && currency.TrySpend(CurrencyType.RunGold, pickup.Price))
                    pickup.Set(relic);
                return;
            }

            if (Has(relic))
                return;

            if (!IsFull)
            {
                if (Add(relic))
                    pickup.Set(null);
                return;
            }

            SwapRequested?.Invoke(pickup);
        }

        public bool Discard(RelicSo relic)
        {
            if (!Remove(relic))
                return false;

            if (dropPrefab == null)
                return true;

            Transform origin = _player != null ? _player.transform : transform;
            Vector3 forward = origin.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.forward;

            RelicPickup pickup = Instantiate(dropPrefab, origin.position + forward.normalized * dropDistance, Quaternion.identity);
            pickup.Set(relic);
            return true;
        }

        public bool SwapWith(RelicPickup pickup, RelicSo discard)
        {
            if (pickup == null || pickup.Price > 0 || !Replace(discard, pickup.Relic))
                return false;

            pickup.Set(discard);
            return true;
        }

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _player = owner as PlayerAgent;
            _stats = owner.GetModule<PlayerStatsModule>();
            _weapon = owner.GetModule<PlayerWeapon>();
            _context = new RelicContext(_player, _stats, this);
            Current = this;

            if (_player != null)
            {
                _player.DamageDealt += HandleDamageDealt;
                _player.DamageTaken += HandleDamageTaken;
            }

            if (_weapon != null)
                _weapon.OnWeaponFired += HandleWeaponFired;
        }

        private void OnDestroy()
        {
            if (_player != null)
            {
                _player.DamageDealt -= HandleDamageDealt;
                _player.DamageTaken -= HandleDamageTaken;
            }

            if (_weapon != null)
                _weapon.OnWeaponFired -= HandleWeaponFired;

            Clear();
            if (Current == this)
                Current = null;
        }

        public bool Has(RelicSo relic) => relic != null && _relics.Contains(relic);

        public bool CanAdd(RelicSo relic) => relic != null && !Has(relic) && !IsFull;

        public int GetStacks(RelicTagSo tag) =>
            tag != null && _tagCounts.TryGetValue(tag, out int count) ? Mathf.Min(count, RelicTagSo.MaxStacks) : 0;

        public RelicTagSo.Tier GetActiveTier(RelicTagSo tag) =>
            tag != null && _activeTiers.TryGetValue(tag, out RelicTagSo.Tier tier) ? tier : null;

        public bool Add(RelicSo relic)
        {
            if (!CanAdd(relic) || _context == null)
                return false;

            var owned = new Owned { Relic = relic };
            foreach (RelicStatBonus bonus in relic.StatBonuses)
                bonus.ApplyTo(_stats, owned);

            EquipEffects(relic.Effects, owned.Effects);

            _owned.Add(owned);
            _relics.Add(relic);
            ChangeTags(relic, 1);
            Changed?.Invoke();
            return true;
        }

        public bool Remove(RelicSo relic)
        {
            int index = relic != null ? _relics.IndexOf(relic) : -1;
            if (index < 0)
                return false;

            Unequip(_owned[index]);
            _owned.RemoveAt(index);
            _relics.RemoveAt(index);
            ChangeTags(relic, -1);
            Changed?.Invoke();
            return true;
        }

        public bool Replace(RelicSo discard, RelicSo incoming)
        {
            if (incoming == null || Has(incoming) || !Has(discard))
                return false;

            Remove(discard);
            return Add(incoming);
        }

        public void Clear()
        {
            if (_owned.Count == 0)
                return;

            for (int i = _owned.Count - 1; i >= 0; i--)
                Unequip(_owned[i]);

            foreach (RelicTagSo tag in _activeTiers.Keys)
                _stats?.RemoveModifiers(tag);

            foreach (List<RelicEffect> effects in _tierEffects.Values)
                UnequipEffects(effects);
            _tierEffects.Clear();

            _owned.Clear();
            _relics.Clear();
            _tagCounts.Clear();
            _activeTiers.Clear();
            Changed?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            TickDebugKeys();

            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                List<RelicEffect> effects = _owned[i].Effects;
                for (int e = 0; e < effects.Count; e++)
                    effects[e].Tick(_context, deltaTime);
            }

            foreach (List<RelicEffect> effects in _tierEffects.Values)
            {
                for (int e = 0; e < effects.Count; e++)
                    effects[e].Tick(_context, deltaTime);
            }
        }

        private void HandleDamageDealt(DamageDealtInfo hit)
        {
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                List<RelicEffect> effects = _owned[i].Effects;
                for (int e = 0; e < effects.Count; e++)
                {
                    effects[e].OnHit(_context, hit);
                    if (hit.Killed)
                        effects[e].OnKill(_context, hit);
                }
            }
        }

        private void HandleDamageTaken(float amount, GameObject source)
        {
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                List<RelicEffect> effects = _owned[i].Effects;
                for (int e = 0; e < effects.Count; e++)
                    effects[e].OnDamaged(_context, amount, source);
            }
        }

        private void HandleWeaponFired(AttackFeedback feedback)
        {
            if (!feedback.IsFire)
                return;

            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                List<RelicEffect> effects = _owned[i].Effects;
                for (int e = 0; e < effects.Count; e++)
                    effects[e].OnBasicAttack(_context);
            }
        }

        private void Unequip(Owned owned)
        {
            UnequipEffects(owned.Effects);
            _stats?.RemoveModifiers(owned);
        }

        private void EquipEffects(IReadOnlyList<RelicEffect> templates, List<RelicEffect> into)
        {
            foreach (RelicEffect template in templates)
            {
                if (template == null)
                    continue;

                RelicEffect effect = Instantiate(template);
                into.Add(effect);
                effect.OnEquip(_context);
            }
        }

        private void UnequipEffects(List<RelicEffect> effects)
        {
            foreach (RelicEffect effect in effects)
            {
                effect.OnUnequip(_context);
                _stats?.RemoveModifiers(effect);
                Destroy(effect);
            }

            effects.Clear();
        }

        private void ChangeTags(RelicSo relic, int delta)
        {
            _tagBuffer.Clear();
            foreach (RelicTagSo tag in relic.Tags)
            {
                if (tag != null)
                    _tagBuffer.Add(tag);
            }

            foreach (RelicTagSo tag in _tagBuffer)
                ChangeTag(tag, delta);
        }

        private void ChangeTag(RelicTagSo tag, int delta)
        {
            int count = (_tagCounts.TryGetValue(tag, out int current) ? current : 0) + delta;
            if (count > 0)
                _tagCounts[tag] = count;
            else
                _tagCounts.Remove(tag);

            RefreshTag(tag);
        }

        private void TickDebugKeys()
        {
            if (!Application.isEditor)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            int delta = keyboard.numpadPlusKey.wasPressedThisFrame || keyboard.equalsKey.wasPressedThisFrame ? 1
                : keyboard.numpadMinusKey.wasPressedThisFrame || keyboard.minusKey.wasPressedThisFrame ? -1
                : 0;
            if (delta == 0)
                return;

            _tagBuffer.Clear();
            if (debugTag != null)
                _tagBuffer.Add(debugTag);
            else
                _tagBuffer.UnionWith(_tagCounts.Keys);

            if (_tagBuffer.Count == 0)
                return;

            foreach (RelicTagSo tag in _tagBuffer)
                ChangeTag(tag, delta);
            Changed?.Invoke();
        }

        private void RefreshTag(RelicTagSo tag)
        {
            RelicTagSo.Tier tier = tag.GetTier(GetStacks(tag));
            if (tier == GetActiveTier(tag))
                return;

            _stats?.RemoveModifiers(tag);
            if (_tierEffects.TryGetValue(tag, out List<RelicEffect> active))
            {
                UnequipEffects(active);
                _tierEffects.Remove(tag);
            }

            if (tier == null)
            {
                _activeTiers.Remove(tag);
                return;
            }

            _activeTiers[tag] = tier;
            foreach (RelicStatBonus bonus in tier.bonuses)
                bonus.ApplyTo(_stats, tag);

            var equipped = new List<RelicEffect>();
            EquipEffects(tier.effects, equipped);
            if (equipped.Count > 0)
                _tierEffects[tag] = equipped;
        }

        [ContextMenu("Add Debug Relics")]
        private void AddDebugRelics()
        {
            foreach (RelicSo relic in debugRelics)
                Add(relic);
        }

        [ContextMenu("Clear Relics")]
        private void ClearRelics() => Clear();
    }
}
