using System;
using System.Collections.Generic;
using Assets.Members.HJH._02.Scripts.Char.FSM_Skill_Module.ElementSkill;
using Assets.Members.HJH._02.Scripts.Char.Visual;
using Assets.Members.HJH.TEST.FireElement;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.SkillNodes
{
    public static class NodeFxLibrary
    {
        private static readonly string[] Folders = { "Fire", "Water", "Wind", "Earth", "Electric" };

        public static void Fly(Vector3 from, Component target, Color color, float size, Action<Vector3> arrive)
        {
            var flyer = new GameObject("KnightFlyer").AddComponent<Flyer>();
            flyer.From = from;
            flyer.Target = target;
            flyer.Element = ElementOf(color);
            flyer.Color = color;
            flyer.Orb = Fx.Orb(from, color, Mathf.Max(0.3f, size * 2f));
            flyer.transform.position = from;
            if (flyer.Element == El.Fire)
                FireFx.SparkBody(flyer.transform, 1f);
            flyer.Last = target != null ? target.transform.position + Vector3.up : from;
            flyer.Arrive = arrive;
        }

        public static void Bolt(Vector3 from, Vector3 to, Color color, float width = 0.12f)
        {
            int element = ElementOf(color);
            Vector3 along = to - from;
            if (element == El.Bolt)
            {
                ElementNodeFx.Zap(from, to);
                ElementNodeFx.Spark(to);
                return;
            }
            if (element == El.Wind)
            {
                Spawn(element, "Cast", from, along, 0.9f);
                for (int i = 1; i <= 3; i++)
                {
                    Vector3 p = from + along * (i / 3f);
                    Fx.After(0.05f * i, () => Spawn(El.Wind, "Hit", p, along, 1f));
                }
                Fx.Beam(from, to, color, width * 0.8f, 0.16f);
                return;
            }

            Fx.Beam(from, to, color, width * 2f, 0.18f);
            Spawn(El.Bolt, "Impact", to, along, 1.2f);
        }

        public static void Ring(Vector3 center, float radius, Color color, float time = 0.25f)
        {
            int element = ElementOf(color);
            float scale = radius / ElementSkillCast.AuthoredRadius;
            switch (element)
            {
                case El.Fire:
                    Spawn(element, "Ring", center, Vector3.forward, scale * 0.7f);
                    break;
                case El.Water:
                    ElementNodeFx.Geyser(center, radius * 0.5f);
                    break;
                case El.Wind:
                    Spawn(element, "Tornado", center, Vector3.forward, scale);
                    break;
                default:
                    Fx.Shockwave(center + Vector3.up * 0.1f, color, radius);
                    break;
            }
        }
        public static FxHandle Hold(int element, string part, Vector3 at, float scale) =>
            Load(element, part) is { } prefab ? Fx.HoldPrefab(prefab, at, Quaternion.identity, scale, El.Colors[element]) : null;

        public static void Burst(GameObject prefab, Vector3 at, float scale)
        {
            if (prefab == null)
                return;
            GameObject go = UnityEngine.Object.Instantiate(prefab, at, Quaternion.identity);
            go.transform.localScale *= scale;
            UnityEngine.Object.Destroy(go, 2f);
        }


        private static int ElementOf(Color color)
        {
            int best = -1;
            float closest = 0.15f;
            for (int i = 0; i < El.Count; i++)
            {
                Color c = El.Colors[i];
                float d = Mathf.Abs(c.r - color.r) + Mathf.Abs(c.g - color.g) + Mathf.Abs(c.b - color.b);
                if (d < closest)
                {
                    closest = d;
                    best = i;
                }
            }
            return best;
        }

        private static GameObject Load(int element, string part) =>
            SkillNodeKit.Instance != null ? SkillNodeKit.Instance.Effect("FX_" + Folders[element] + "_" + part) : null;

        private static void Spawn(int element, string part, Vector3 at, Vector3 direction, float scale)
        {
            if (element < 0)
                return;
            if (part is "Hit" or "Impact" && element is El.Water or El.Bolt)
            {
                if (element == El.Water)
                    ElementNodeFx.Splash(at, scale);
                else
                    ElementNodeFx.Spark(at, scale);
                return;
            }
            GameObject prefab = Load(element, part);
            if (prefab == null)
                return;
            direction.y = 0f;
            Quaternion rotation = direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            FxHandle handle = Fx.HoldPrefab(prefab, at, rotation, scale, El.Colors[element]);
            Fx.After(part == "Ring" ? 1f : 1.4f, () => handle?.Kill());
        }

        private sealed class Flyer : MonoBehaviour
        {
            public Vector3 From, Last;
            public Component Target;
            public Action<Vector3> Arrive;
            public FxHandle Orb;
            public Color Color;
            public int Element;
            private float _t;

            private void Update()
            {
                if (Target != null)
                    Last = Target.transform.position + Vector3.up;
                _t += Time.deltaTime / 0.18f;
                Vector3 p = Vector3.Lerp(From, Last, _t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(_t) * Mathf.PI) * 0.8f;
                Orb?.MoveTo(p);
                transform.position = p;
                if (_t < 1f)
                    return;
                Spawn(Element, "Hit", Last, Last - From, 1f);
                Orb?.Kill();
                enabled = false;
                Arrive?.Invoke(Last);
                Destroy(gameObject);
            }

            private void OnDestroy() => Orb?.Kill();
        }
    }
}
