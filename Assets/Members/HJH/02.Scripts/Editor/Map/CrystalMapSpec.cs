using System;
using UnityEngine;

namespace HJH.EditorTools.Map
{
    public abstract class MapShape
    {
        public float K = 3f;
        public abstract float D(Vector2 p);
        public abstract Rect Bounds { get; }
    }

    public sealed class EllipseShape : MapShape
    {
        private readonly Vector2 c, r;
        public EllipseShape(Vector2 c, Vector2 r, float k = 3f) { this.c = c; this.r = r; K = k; }
        public override float D(Vector2 p)
        {
            var q = new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y);
            return (q.magnitude - 1f) * Mathf.Min(r.x, r.y);
        }
        public override Rect Bounds => new Rect(c - r, r * 2f);
    }

    public sealed class CircleShape : MapShape
    {
        private readonly Vector2 c; private readonly float r;
        public CircleShape(Vector2 c, float r, float k = 3f) { this.c = c; this.r = r; K = k; }
        public override float D(Vector2 p) => (p - c).magnitude - r;
        public override Rect Bounds => new Rect(c - Vector2.one * r, Vector2.one * r * 2f);
    }

    public sealed class BoxShape : MapShape
    {
        private readonly Vector2 min, max; private readonly float round;
        public BoxShape(Vector2 min, Vector2 max, float round, float k = 2.5f) { this.min = min; this.max = max; this.round = round; K = k; }
        public override float D(Vector2 p)
        {
            var c = (min + max) * 0.5f; var e = (max - min) * 0.5f;
            var d = new Vector2(Mathf.Abs(p.x - c.x) - e.x, Mathf.Abs(p.y - c.y) - e.y);
            var o = new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0));
            return o.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - round;
        }
        public override Rect Bounds => Rect.MinMaxRect(min.x - round, min.y - round, max.x + round, max.y + round);
    }

    public sealed class PathShape : MapShape
    {
        private readonly Vector2[] pts; private readonly float[] half;
        public PathShape(Vector2[] pts, float[] half, float k = 3f) { this.pts = pts; this.half = half; K = k; }
        public override float D(Vector2 p)
        {
            float n = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                var pa = p - a; var ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
                n = Mathf.Min(n, (pa - ba * h).magnitude - Mathf.Lerp(half[i], half[i + 1], h));
            }
            return n;
        }
        public override Rect Bounds
        {
            get
            {
                float m = 0; foreach (var h in half) m = Mathf.Max(m, h);
                var r = new Rect(pts[0], Vector2.zero);
                foreach (var q in pts) r = Rect.MinMaxRect(Mathf.Min(r.xMin, q.x), Mathf.Min(r.yMin, q.y), Mathf.Max(r.xMax, q.x), Mathf.Max(r.yMax, q.y));
                return Rect.MinMaxRect(r.xMin - m, r.yMin - m, r.xMax + m, r.yMax + m);
            }
        }
    }

    public sealed class SubtractShape : MapShape
    {
        private readonly MapShape a, b;
        public SubtractShape(MapShape a, MapShape b, float k = 3f) { this.a = a; this.b = b; K = k; }
        public override float D(Vector2 p) => Mathf.Max(a.D(p), -b.D(p));
        public override Rect Bounds => a.Bounds;
    }

    public sealed class MapHole
    {
        public Vector2 C, Dir = Vector2.right;
        public float HalfAlong, HalfAcross, Radius;
        public bool Water;

        public static MapHole Box(Vector2 c, Vector2 dir, float halfAlong, float halfAcross, bool water = false)
            => new MapHole { C = c, Dir = dir.normalized, HalfAlong = halfAlong, HalfAcross = halfAcross, Water = water };
        public static MapHole Round(Vector2 c, float r, bool water = false)
            => new MapHole { C = c, Radius = r, Water = water };

        public float Along(Vector2 p) => Vector2.Dot(p - C, Dir);
        public float Across(Vector2 p) => Vector2.Dot(p - C, new Vector2(-Dir.y, Dir.x));
        public float Depth(Vector2 p) => Radius > 0 ? Radius - (p - C).magnitude
            : Mathf.Min(HalfAlong - Mathf.Abs(Along(p)), HalfAcross - Mathf.Abs(Across(p)));
        public bool Contains(Vector2 p) => Depth(p) > 0f;
        public Rect Bounds
        {
            get
            {
                if (Radius > 0) return new Rect(C - Vector2.one * Radius, Vector2.one * Radius * 2);
                var perp = new Vector2(-Dir.y, Dir.x);
                var ex = new Vector2(Mathf.Abs(Dir.x) * HalfAlong + Mathf.Abs(perp.x) * HalfAcross, Mathf.Abs(Dir.y) * HalfAlong + Mathf.Abs(perp.y) * HalfAcross);
                return new Rect(C - ex, ex * 2);
            }
        }
    }

    public sealed class MapBridge
    {
        public Vector2 C, Dir;
        public float HalfW = 2.2f, HalfL;
        public MapBridge(Vector2 c, Vector2 dir, float halfL, float halfW = 2.2f) { C = c; Dir = dir.normalized; HalfL = halfL; HalfW = halfW; }
        public bool On(Vector2 p)
        {
            var d = p - C;
            return Mathf.Abs(Vector2.Dot(d, Dir)) < HalfL && Mathf.Abs(Vector2.Dot(d, new Vector2(-Dir.y, Dir.x))) < HalfW;
        }
    }

    public sealed class MapMine
    {
        public Vector2 Anchor, WallDir, RailTarget;
        public MapMine(Vector2 anchor, Vector2 wallDir, Vector2 railTarget) { Anchor = anchor; WallDir = wallDir.normalized; RailTarget = railTarget; }
    }

    public sealed class MapSpawner
    {
        public string Name; public Vector2 C; public int Count; public float Radius; public Vector2[] Points;
        public MapSpawner(string name, Vector2 c, int count, float radius, params Vector2[] points) { Name = name; C = c; Count = count; Radius = radius; Points = points; }
    }

    public sealed class MapProp
    {
        public string Prefab; public Vector2 P; public float Yaw, Scale;
        public MapProp(string prefab, Vector2 p, float yaw, float scale = 1f) { Prefab = prefab; P = p; Yaw = yaw; Scale = scale; }
    }

    public sealed class CrystalMapSpec
    {
        public string Id;
        public int Seed;
        public MapShape[] Shapes;
        public MapHole[] Holes = Array.Empty<MapHole>();
        public MapBridge[] Bridges = Array.Empty<MapBridge>();
        public Vector2 FarDir = new Vector2(0.3f, 1f);
        public float FarThreshold = 0.3f;
        public Vector2[] Route;
        public bool FarLeft = true;
        public bool Mood = true;
        public (Vector2 a, Vector2 b)[] BackLines = Array.Empty<(Vector2, Vector2)>();
        public Vector2 Start, Portal, PortalFace, Altar, EndCrystal;
        public Vector2[] Cover = Array.Empty<Vector2>();
        public Vector2[] Lamps = Array.Empty<Vector2>();
        public MapMine[] Mines = Array.Empty<MapMine>();
        public MapProp[] Extras = Array.Empty<MapProp>();
        public MapSpawner[] Spawners = Array.Empty<MapSpawner>();
        public (Vector2 p, Vector2 face)[] Shrines = Array.Empty<(Vector2, Vector2)>();
        public int Cracks = 16, Veins = 7;
        public Vector3[] Motes = Array.Empty<Vector3>();
        public Vector3[] Fills = Array.Empty<Vector3>();
    }
}
