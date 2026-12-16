using RobotWeapons;
using UnityEngine;

namespace Members.KYR._01.Scripts.Relic
{
    public abstract class RelicEffect : ScriptableObject
    {
        [SerializeField, TextArea] private string description;

        public string Description => description;

        public virtual void OnEquip(RelicContext context) { }
        public virtual void OnUnequip(RelicContext context) { }
        public virtual void Tick(RelicContext context, float deltaTime) { }
        public virtual void OnBasicAttack(RelicContext context) { }
        public virtual void OnHit(RelicContext context, DamageDealtInfo hit) { }
        public virtual void OnKill(RelicContext context, DamageDealtInfo hit) { }
        public virtual void OnDamaged(RelicContext context, float amount, GameObject source) { }
    }
}
