using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Tutorial
{
    public sealed class DummyDebris : MonoBehaviour
    {
        private const float Gravity = 18f;
        private const float ShrinkTime = 0.45f;
        private const int ShardShapes = 6;

        private sealed class Piece
        {
            public Transform body;
            public Vector3 velocity;
            public Vector3 spin;
            public Vector3 scale;
            public float radius;
            public float life;
            public float age;
        }

        private static readonly Mesh[] Shards = new Mesh[ShardShapes];

        private readonly List<Piece> _pieces = new();
        private float _ground;
        private float _halfAngle;

        public static DummyDebris Create(Vector3 ground, float spreadAngle)
        {
            var go = new GameObject("DummyDebris");
            go.transform.position = ground;
            var debris = go.AddComponent<DummyDebris>();
            debris._ground = ground.y;
            debris._halfAngle = spreadAngle * 0.5f;
            return debris;
        }

        public void Chips(Material material, Vector3 origin, Vector3 direction, int count, float speed, Vector3 size, float life)
        {
            if (material == null)
                return;

            for (int i = 0; i < count; i++)
                Fling(material, origin + Random.insideUnitSphere * 0.2f, direction, speed, size, life);
        }

        public static float SurfaceArea(MeshFilter filter)
        {
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
                return 0f;

            Vector3[] vertices = filter.sharedMesh.vertices;
            int[] triangles = filter.sharedMesh.triangles;
            float area = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
                area += Area(vertices, triangles, i);
            return area;
        }

        public void Crumble(MeshFilter filter, Material material, Vector3 direction, int count, float speed, Vector3 size, float life)
        {
            float total = SurfaceArea(filter);
            if (total <= 0f || material == null)
                return;

            Vector3[] vertices = filter.sharedMesh.vertices;
            int[] triangles = filter.sharedMesh.triangles;
            float step = total / Mathf.Max(1, count);
            float next = step * Random.value;
            float passed = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                passed += Area(vertices, triangles, i);
                while (next < passed)
                {
                    float a = Mathf.Sqrt(Random.value);
                    float b = Random.value;
                    Vector3 point = vertices[triangles[i]] * (1f - a)
                                    + vertices[triangles[i + 1]] * (a * (1f - b))
                                    + vertices[triangles[i + 2]] * (a * b);
                    Fling(material, filter.transform.TransformPoint(point), direction, speed, size, life);
                    next += step;
                }
            }
        }

        private static float Area(Vector3[] vertices, int[] triangles, int i) =>
            Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]).magnitude * 0.5f;

        private void Fling(Material material, Vector3 position, Vector3 direction, float speed, Vector3 size, float life)
        {
            Vector3 heading = Quaternion.AngleAxis(Random.Range(-_halfAngle, _halfAngle), Vector3.up) * direction;
            Vector3 velocity = heading * (speed * Random.Range(0.3f, 1.4f));
            velocity.y = Random.Range(0.5f, 4.5f);

            var go = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(position, Random.rotation);
            Vector3 scale = size * Random.Range(0.55f, 1.35f);
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = Shard(Random.Range(0, ShardShapes));
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            _pieces.Add(new Piece
            {
                body = go.transform,
                velocity = velocity,
                spin = Random.insideUnitSphere * 720f,
                scale = scale,
                radius = Mathf.Max(0.015f, Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z)) * 0.4f),
                life = life * Random.Range(0.75f, 1.2f),
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece p = _pieces[i];
                p.age += dt;
                if (p.age >= p.life)
                {
                    Destroy(p.body.gameObject);
                    _pieces.RemoveAt(i);
                    continue;
                }

                p.velocity.y -= Gravity * dt;
                Vector3 position = p.body.position + p.velocity * dt;
                float floor = _ground + p.radius;
                if (position.y < floor)
                {
                    position.y = floor;
                    p.velocity.y = p.velocity.y < -1.5f ? -p.velocity.y * 0.3f : 0f;
                    float drag = Mathf.Exp(-5f * dt);
                    p.velocity.x *= drag;
                    p.velocity.z *= drag;
                    p.spin *= Mathf.Exp(-10f * dt);
                }

                p.body.position = position;
                p.body.Rotate(p.spin * dt, Space.World);
                p.body.localScale = p.scale * Mathf.Clamp01((p.life - p.age) / ShrinkTime);
            }

            if (_pieces.Count == 0)
                Destroy(gameObject);
        }

        private static Mesh Shard(int index)
        {
            if (Shards[index] != null)
                return Shards[index];

            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, (i & 4) == 0 ? -0.5f : 0.5f);
                float taper = (i & 4) == 0 ? 1f : Random.Range(0.25f, 0.8f);
                corner.x *= taper * Random.Range(0.6f, 1.2f);
                corner.y *= taper * Random.Range(0.6f, 1.2f);
                corner.z *= Random.Range(0.7f, 1.2f);
                corners[i] = corner;
            }

            int[] quads = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5 };
            var vertices = new Vector3[24];
            var uv = new Vector2[24];
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int start = face * 4;
                for (int k = 0; k < 4; k++)
                    vertices[start + k] = corners[quads[start + k]];
                uv[start + 1] = Vector2.up;
                uv[start + 2] = Vector2.one;
                uv[start + 3] = Vector2.right;

                int t = face * 6;
                triangles[t] = start;
                triangles[t + 1] = start + 1;
                triangles[t + 2] = start + 2;
                triangles[t + 3] = start;
                triangles[t + 4] = start + 2;
                triangles[t + 5] = start + 3;
            }

            var mesh = new Mesh { name = "DummyShard" + index, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Shards[index] = mesh;
            return mesh;
        }
    }
}
