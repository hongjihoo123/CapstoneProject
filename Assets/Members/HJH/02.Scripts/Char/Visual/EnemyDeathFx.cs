using Assets.Members.HJH._02.Scripts.Char.Audio;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class EnemyDeathFx : MonoBehaviour
    {
        private const float LaunchTime = 0.32f;
        private const float LaunchDistance = 1.3f;
        private const float LaunchHeight = 0.55f;
        private const float DissolveDelay = 0.22f;
        private const float DissolveTime = 0.75f;
        private const float SoulTime = 0.55f;

        private Transform _visual;
        private Transform _receiver;
        private Vector3 _from;
        private Vector3 _push;
        private Vector3 _ground;
        private Color _color;
        private float _time;
        private float _nextMote;
        private bool _soulSent;

        public static void Play(Component target, Transform receiver, Vector3 direction, Color color)
        {
            if (target == null || target.TryGetComponent(out EnemyDeathFx _))
                return;

            var fx = target.gameObject.AddComponent<EnemyDeathFx>();
            fx.Begin(receiver, direction, color);
        }

        private void Begin(Transform receiver, Vector3 direction, Color color)
        {
            _receiver = receiver;
            _color = color;
            _ground = transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : -transform.forward;

            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.transform != transform)
            {
                _visual = animator.transform;
                _from = _visual.position;
                _push = direction * LaunchDistance;
            }

            Vector3 body = _ground + Vector3.up;
            HitFlash.Flash(this, Color.white, 0.18f);
            Fx.Hit(body, direction, Color.white, true);
            Fx.Hit(body, -direction, color, true);
            Fx.Hit(body, Vector3.up, color, true);
            Fx.Shockwave(_ground + Vector3.up * 0.1f, color, 2.4f);
            Dissolve.Begin(this, color, DissolveDelay, DissolveTime);
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;

            if (_visual != null && _time <= LaunchTime + Time.deltaTime)
            {
                float t = Mathf.Clamp01(_time / LaunchTime);
                float ease = 1f - (1f - t) * (1f - t);
                _visual.position = _from + _push * ease + Vector3.up * (Mathf.Sin(t * Mathf.PI) * LaunchHeight);
            }

            if (_time > DissolveDelay && _time < DissolveDelay + DissolveTime && _time >= _nextMote)
            {
                _nextMote = _time + 0.14f;
                Vector3 around = Random.insideUnitSphere * 0.55f;
                Fx.Hit(Body() + around, Vector3.up, _color, false);
            }

            if (_soulSent || _time < SoulTime)
                return;

            _soulSent = true;
            Vector3 body = Body();
            Fx.Explosion(body, 1.1f, _color);
            Fx.Shockwave(new Vector3(body.x, _ground.y + 0.1f, body.z), Color.Lerp(_color, Color.white, 0.5f), 1.4f);
            if (_receiver == null)
                return;

            var enemy = GetComponent<global::Members.JJH._02_Scripts.Agents.Enemies.AbstractEnemy>();
            var data = enemy != null ? enemy.EnemyData : null;
            int gold = data != null ? data.Gold : 0;
            int soul = data != null ? data.Soul : 0;
            for (int i = 0; i < Orbs(gold); i++)
                FxRunner.Instance.Add(new SoulFx(body, _receiver, GoldColor, 0.26f, i * 0.06f));
            for (int i = 0; i < Orbs(soul); i++)
                FxRunner.Instance.Add(new SoulFx(body, _receiver, SoulColor, 0.4f, 0.15f + i * 0.08f));
        }

        private static readonly Color GoldColor = new(1f, 0.8f, 0.28f);
        private static readonly Color SoulColor = new(0.72f, 0.48f, 1f);

        private static int Orbs(int amount) => amount <= 0 ? 0 : Mathf.Clamp(1 + amount / 10, 1, 4);

        private Vector3 Body() => (_visual != null ? _visual.position : transform.position) + Vector3.up;

        private sealed class SoulFx : FxInstance
        {
            private const float Duration = 0.5f;

            private readonly Transform _receiver;
            private readonly Vector3 _start;
            private readonly Vector3 _bend;
            private readonly Color _color;
            private readonly float _size;
            private FxHandle _orb;
            private float _time;

            public SoulFx(Vector3 start, Transform receiver, Color color, float size, float delay)
            {
                _start = start;
                _receiver = receiver;
                _color = color;
                _size = size;
                _time = -delay;
                Vector2 side = Random.insideUnitCircle.normalized * 1.6f;
                _bend = new Vector3(side.x, 2.2f, side.y);
            }

            public override bool Tick(float deltaTime)
            {
                _time += deltaTime;
                if (_time < 0f)
                    return _receiver != null;
                _orb ??= Fx.Orb(_start, _color, _size);
                if (_receiver == null)
                {
                    _orb.Kill();
                    return false;
                }

                float t = Mathf.Clamp01(_time / Duration);
                float k = t * t;
                Vector3 end = _receiver.position + Vector3.up;
                Vector3 middle = _start + _bend;
                _orb.MoveTo(Vector3.Lerp(Vector3.Lerp(_start, middle, k), Vector3.Lerp(middle, end, k), k));
                if (t < 1f)
                    return true;

                _orb.Kill();
                Fx.Hit(end, Vector3.up, _color, false);
                if (SoundManager.Library != null)
                    SoundManager.Play(SoundManager.Library.weakpointHit, end, 0.35f, 1.5f);
                return false;
            }
        }
    }
}
