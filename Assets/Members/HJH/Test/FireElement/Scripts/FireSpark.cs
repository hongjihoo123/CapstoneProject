using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public sealed class FireSpark : MonoBehaviour
    {
        private FireElementRig _rig;
        private ISkillContext _context;
        private SkillData _skill;
        private IDamageable _victim;
        private Vector3 _from;
        private Vector3 _last;
        private float _age;
        private float _duration;
        private float _arc;
        private int _stacks;

        public static void Launch(FireElementRig rig, Vector3 from, IDamageable victim, ISkillContext context, SkillData skill, int stackPayload = 0)
        {
            if (victim is not Component)
                return;

            var go = new GameObject("FireSpark");
            FireFx.SparkBody(go.transform, stackPayload > 0 ? 1.5f : 1f);
            go.transform.position = from;
            var spark = go.AddComponent<FireSpark>();
            spark._rig = rig;
            spark._context = context;
            spark._skill = skill;
            spark._victim = victim;
            spark._from = from;
            spark._last = from;
            spark._duration = Random.Range(0.45f, 0.9f);
            spark._arc = Random.Range(1.2f, 2.8f);
            spark._stacks = stackPayload;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float k = Mathf.Clamp01(_age / _duration);
            if (_victim is Component part && part != null && _victim.IsAlive)
                _last = part.transform.position + Vector3.up * 1.0f;

            transform.position = Vector3.Lerp(_from, _last, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * _arc;
            if (k >= 1f)
                Land();
        }

        private void Land()
        {
            FireFx.Explosion(_last, _stacks > 0 ? 0.9f : 0.5f, false);
            if (_victim is Component alive && alive != null && _victim.IsAlive)
            {
                if (_stacks > 0)
                    FireStackTarget.Of(_victim, _rig)?.Gain(_stacks, _context, _skill, true);
                else
                {
                    _context.DealDamage(_victim, 8f, null);
                    _rig.OnSparkLanded(_victim, _context, _skill);
                }
            }
            Destroy(gameObject);
        }
    }
}
