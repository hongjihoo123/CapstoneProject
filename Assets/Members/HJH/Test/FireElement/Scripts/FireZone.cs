using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using RobotWeapons;
using UnityEngine;

namespace Assets.Members.HJH.TEST.FireElement
{
    public sealed class FireZone : MonoBehaviour
    {
        private const float Life = 3.2f;

        private FireElementRig _rig;
        private ISkillContext _context;
        private SkillData _skill;
        private float _radius;
        private float _age;
        private float _nextTick;
        private Light _light;
        private GameObject _ring;

        private static readonly System.Collections.Generic.List<FireZone> Active = new();

        private void OnDestroy() => Active.Remove(this);

        public static void Create(FireElementRig rig, Vector3 center, float radius, ISkillContext context, SkillData skill)
        {
            Active.RemoveAll(z => z == null);
            foreach (FireZone near in Active)
            {
                Vector3 offset = near.transform.position - center;
                offset.y = 0f;
                if (offset.sqrMagnitude > radius * radius * 0.81f)
                    continue;
                if (near._age > Life - 0.8f)
                    FireFx.SetEmitting(near._ring, true);
                near._age = 0f;
                near._nextTick = 0.5f;
                return;
            }

            var go = new GameObject("FireZone");
            go.transform.position = center;
            var zone = go.AddComponent<FireZone>();
            zone._rig = rig;
            zone._context = context;
            zone._skill = skill;
            zone._radius = radius;
            zone._nextTick = 0.5f;
            Active.Add(zone);
            zone.Build();
        }

        private void Build()
        {
            _ring = FireFx.GroundFire(transform, _radius);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = Vector3.up * 1.2f;
            _light = lightGo.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.45f, 0.1f);
            _light.range = _radius * 2.2f;
            _light.intensity = 4f;
            _light.shadows = LightShadows.None;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float fade = Mathf.Clamp01((Life - _age) / 0.8f);
            _light.intensity = 4f * fade * (0.85f + 0.15f * Mathf.Sin(Time.time * 18f));
            if (_age > Life - 0.8f)
                FireFx.SetEmitting(_ring, false);
            FireFx.FadeScorch(_ring, fade);

            if (_age >= _nextTick)
            {
                _nextTick += 1f;
                foreach (IDamageable target in new System.Collections.Generic.List<IDamageable>(_context.OverlapSphere(transform.position + Vector3.up * 0.5f, _radius)))
                    FireStackTarget.Of(target, _rig)?.Gain(1, _context, _skill, true);
            }

            if (_age >= Life)
            {
                Destroy(gameObject);
            }
        }
    }
}
