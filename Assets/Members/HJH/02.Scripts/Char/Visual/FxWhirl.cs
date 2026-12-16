using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class FxWhirl : MonoBehaviour
    {
        private const int Segments = 40;
        private const float BladeArc = 235f;
        private const float FadeIn = 0.08f;
        private const float FadeOut = 0.2f;
        private const float MaxVisualTurns = 5f;

        private static readonly Color Edge = new(1f, 0.82f, 0.4f, 0.95f);
        private static readonly Color Body = new(1f, 0.42f, 0.04f, 0.75f);
        private static readonly Color Root = new(0.75f, 0.14f, 0.02f, 0f);
        private static readonly Color Disc = new(1f, 0.4f, 0.05f, 0.16f);
        private static readonly List<FxWhirl> Pool = new();

        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector2> _uv = new();
        private readonly List<Color> _colors = new();
        private readonly List<int> _triangles = new();
        private Color[] _painted;
        private Mesh _mesh;
        private Transform _follow;
        private float _turns, _angle, _age, _stopAge;

        public static FxWhirl Spawn(Material material, Transform follow, float radius, float turnsPerSecond)
        {
            Pool.RemoveAll(w => w == null);
            FxWhirl whirl = null;
            foreach (FxWhirl candidate in Pool)
                if (!candidate.gameObject.activeSelf)
                {
                    whirl = candidate;
                    break;
                }

            if (whirl == null)
            {
                whirl = new GameObject("[Whirl]", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<FxWhirl>();
                whirl.Setup(material);
                Pool.Add(whirl);
            }

            whirl.Play(follow, radius, turnsPerSecond);
            return whirl;
        }

        public void Stop()
        {
            if (_stopAge < 0f)
                _stopAge = _age;
        }

        private void Setup(Material material)
        {
            _mesh = new Mesh { name = "Whirl" };
            _mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        private void Play(Transform follow, float radius, float turnsPerSecond)
        {
            _follow = follow;
            _turns = Mathf.Min(turnsPerSecond, MaxVisualTurns);
            _angle = 0f;
            _age = 0f;
            _stopAge = -1f;
            Build(radius);
            gameObject.SetActive(true);
            LateUpdate();
        }

        private void Build(float radius)
        {
            _vertices.Clear();
            _uv.Clear();
            _colors.Clear();
            _triangles.Clear();

            AddDisc(radius * 0.92f, 0.55f);
            AddBlade(radius, radius * 0.3f, 0f, 0.95f);
            AddBlade(radius * 0.8f, radius * 0.22f, 180f, 0.65f);

            _painted = new Color[_colors.Count];
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
        }

        private void AddBlade(float radius, float width, float yaw, float height)
        {
            int start = _vertices.Count;
            for (int i = 0; i <= Segments; i++)
            {
                float k = i / (float)Segments;
                Vector3 direction = Quaternion.Euler(0f, yaw + k * BladeArc, 0f) * Vector3.forward;
                float taper = width * Mathf.Sin(Mathf.PI * Mathf.Clamp(0.05f + k * 0.9f, 0f, 1f));
                Add(direction * radius, height, new Vector2(k, 0.75f), Edge, k);
                Add(direction * (radius - taper * 0.3f), height, new Vector2(k, 0.5f), Body, k);
                Add(direction * (radius - taper), height, new Vector2(k, 0.2f), Root, k);
            }

            for (int i = 0; i < Segments; i++)
                for (int row = 0; row < 2; row++)
                {
                    int a = start + i * 3 + row;
                    Triangle(a, a + 3, a + 1);
                    Triangle(a + 1, a + 3, a + 4);
                }
        }

        private void AddDisc(float radius, float height)
        {
            int center = _vertices.Count;
            _vertices.Add(Vector3.up * height);
            _uv.Add(new Vector2(0.8f, 0.5f));
            _colors.Add(new Color(Disc.r, Disc.g, Disc.b, 0f));
            for (int i = 0; i <= Segments; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 360f / Segments, 0f) * Vector3.forward;
                _vertices.Add(direction * radius + Vector3.up * height);
                _uv.Add(new Vector2(0.8f, 0.5f));
                _colors.Add(Disc);
                if (i > 0)
                    Triangle(center, center + i, center + i + 1);
            }
        }

        private void Add(Vector3 flat, float height, Vector2 uv, Color color, float along)
        {
            color.a *= Mathf.SmoothStep(0f, 1f, along * 1.3f);
            _vertices.Add(flat + Vector3.up * height);
            _uv.Add(new Vector2(Mathf.Lerp(0.25f, 1f, uv.x), uv.y));
            _colors.Add(color);
        }

        private void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            float alpha = Mathf.Clamp01(_age / FadeIn);
            if (_stopAge >= 0f)
                alpha *= 1f - Mathf.Clamp01((_age - _stopAge) / FadeOut);

            if (_follow == null || _stopAge >= 0f && _age - _stopAge >= FadeOut)
            {
                gameObject.SetActive(false);
                return;
            }

            _angle += _turns * 360f * Time.deltaTime;
            transform.SetPositionAndRotation(_follow.position, Quaternion.Euler(0f, _angle, 0f));

            for (int i = 0; i < _painted.Length; i++)
            {
                _painted[i] = _colors[i];
                _painted[i].a *= alpha;
            }
            _mesh.colors = _painted;
        }

        private void OnDestroy() => Destroy(_mesh);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Pool.Clear();
    }
}
