using System;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public static class NodeShowFx
    {
        public static readonly Color Blood = new(1f, 0.04f, 0.08f);
        public static readonly Color Gold = new(1f, 0.82f, 0.3f);
        public static readonly Color Rage = new(1f, 0.25f, 0.55f);

        public static void Splash(Vector3 at, float radius)
        {
            Fx.Explosion(at, radius * 0.6f, Blood, 1.6f);
            Fx.GroundSlam(Ground(at), Blood, radius * 0.7f);
            Fx.Shockwave(Ground(at), Blood, radius);
            for (int i = 0; i < 9; i++)
            {
                Vector3 to = at + Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * radius * UnityEngine.Random.Range(0.6f, 1f);
                to.y = 0.1f;
                Drop(at, to, Blood, 0.5f);
            }
        }

        public static void Blast(Vector3 at, float radius, Color color)
        {
            Fx.Explosion(at, radius * 0.7f, color, 1.8f);
            Fx.GroundSlam(Ground(at), color, radius);
            Fx.Shockwave(Ground(at), color, radius * 1.15f);
            ScreenPulse.Play(color, 0.35f, 0.25f);
        }

        public static void Slam(Vector3 ground, Color color, float radius) => Fx.GroundSlam(ground, color, radius);

        public static void Drop(Vector3 from, Vector3 to, Color color, float size, Action arrive = null)
        {
            var mover = new GameObject("KnightDrop").AddComponent<Mover>();
            mover.From = from;
            mover.To = to;
            mover.Time0 = 0.3f;
            mover.Arc = 1.4f;
            mover.Orb = Fx.Orb(from, color, size);
            mover.Arrive = arrive;
        }

        public static void Axe(Transform player, Vector3 from, Component target, Color color, float scale, Action<Vector3> arrive)
        {
            SkillNodeKit kit = SkillNodeKit.Instance;
            Mesh _blade = kit != null ? kit.blade : null;
            Material _steel = kit != null ? kit.bladeMaterial : null;
            var root = new GameObject("KnightBlade");
            root.transform.position = from;
            if (_blade != null)
            {
                var part = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(root.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = _blade;
                var body = part.GetComponent<MeshRenderer>();
                body.sharedMaterial = _steel;
                if (color == Rage || color == Blood)
                {
                    var tint = new MaterialPropertyBlock();
                    Color shade = Color.Lerp(Color.white, color, 0.75f) * 1.4f;
                    tint.SetColor("_BaseColor", shade);
                    tint.SetColor("_Color", shade);
                    body.SetPropertyBlock(tint);
                }
                Vector3 size = _blade.bounds.size;
                part.transform.localScale = Vector3.one * (scale * 1.25f / Mathf.Max(0.0001f, size.x, size.y, size.z));
                part.transform.localPosition = -_blade.bounds.center * part.transform.localScale.x;
            }

            var mover = root.AddComponent<Mover>();
            mover.From = from;
            mover.Target = target;
            mover.To = target != null ? target.transform.position + Vector3.up : from;
            mover.Time0 = 0.55f;
            mover.Curve = (_side = -_side) * 2.4f;
            mover.Spin = 1500f;
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = KnightFx.ArcMaterial;
            trail.time = 0.16f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.5f * scale, 1f, 0f);
            trail.startColor = new Color(color.r, color.g, color.b, 0.75f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            mover.Arrive = () =>
            {
                Fx.Hit(mover.To, mover.To - from, color, true);
                arrive?.Invoke(mover.To);
            };
        }

        private static int _side = 1;

        private static Vector3 Ground(Vector3 at) => new(at.x, 0.1f, at.z);

        private sealed class Mover : MonoBehaviour
        {
            public Vector3 From, To;
            public Component Target;
            public float Time0 = 0.3f, Arc, Spin, Curve;
            public FxHandle Orb;
            public Action Arrive;
            private float _t;

            private void Update()
            {
                if (Target != null)
                    To = Target.transform.position + Vector3.up;
                _t += Time.deltaTime / Time0;
                Vector3 p = Vector3.Lerp(From, To, _t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(_t) * Mathf.PI) * Arc;
                p += Vector3.Cross(Vector3.up, (To - From).normalized) * Mathf.Sin(Mathf.Clamp01(_t) * Mathf.PI) * Curve;
                transform.position = p;
                transform.rotation = Quaternion.Euler(0f, _t * Time0 * Spin, 0f);
                Orb?.MoveTo(p);
                if (_t < 1f)
                    return;
                Orb?.Kill();
                Arrive?.Invoke();
                Destroy(gameObject);
            }

            private void OnDestroy() => Orb?.Kill();
        }
    }
}
