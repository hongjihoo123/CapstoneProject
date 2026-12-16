using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public struct CrescentShape
    {
        public Transform Follow;
        public Vector3 Position;
        public Vector3 Forward;
        public float Radius, Arc, Yaw, Roll, Width, Height, Delay, Duration;
        public bool Clockwise;
        public bool Finisher;
    }

    public sealed class FxCrescent : MonoBehaviour
    {
        private const int Segments = 32;
        private const float Tail = 0.85f;
        private const float FadeTime = 0.2f;
        private const int MaxPooled = 12;

        private static readonly Color Outer = new(1f, 0.85f, 0.45f, 1f);
        private static readonly Color Middle = new(1f, 0.43f, 0.04f, 1f);
        private static readonly Color Inner = new(0.85f, 0.2f, 0.04f, 0f);
        private static readonly Color HeavyOuter = new(1f, 0.55f, 0.45f, 1f);
        private static readonly Color HeavyMiddle = new(0.9f, 0f, 0.03f, 1f);
        private static readonly Color HeavyInner = new(0.35f, 0f, 0.02f, 0f);
        private static readonly List<FxCrescent> Pool = new();

        private readonly Vector3[] _vertices = new Vector3[(Segments + 1) * 3];
        private readonly Color[] _colors = new Color[(Segments + 1) * 3];
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private CrescentShape _shape;
        private bool _following;
        private float _time;

        public static void Spawn(Material material, in CrescentShape shape)
        {
            Pool.RemoveAll(c => c == null);
            FxCrescent free = null;
            foreach (FxCrescent candidate in Pool)
                if (!candidate.enabled)
                {
                    free = candidate;
                    break;
                }

            if (free == null)
            {
                if (Pool.Count >= MaxPooled)
                {
                    free = Pool[0];
                    Pool.RemoveAt(0);
                }
                else
                {
                    free = new GameObject("[Crescent]", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<FxCrescent>();
                    free.Build(material);
                }
                Pool.Add(free);
            }

            free.Play(shape);
        }

        private void Play(in CrescentShape shape)
        {
            _shape = shape;
            _following = shape.Follow != null;
            _time = 0f;
            _renderer.enabled = false;
            enabled = true;
        }

        private void Build(Material material)
        {
            var uv = new Vector2[_vertices.Length];
            var triangles = new int[Segments * 12];
            for (int i = 0; i <= Segments; i++)
                for (int row = 0; row < 3; row++)
                    uv[i * 3 + row] = new Vector2(Mathf.Lerp(0.25f, 1f, i / (float)Segments), row == 0 ? 0.75f : row == 1 ? 0.5f : 0.2f);

            int t = 0;
            for (int i = 0; i < Segments; i++)
                for (int row = 0; row < 2; row++)
                {
                    int a = i * 3 + row, b = a + 1, c = a + 3, d = a + 4;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }

            _mesh = new Mesh { name = "Crescent" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.uv = uv;
            _mesh.triangles = triangles;
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            _renderer = GetComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
        }

        private void LateUpdate()
        {
            _time += Time.deltaTime;
            float local = _time - _shape.Delay;
            float duration = Mathf.Max(0.05f, _shape.Duration);
            float fade = Mathf.Clamp01((local - duration) / FadeTime);
            if (_following && _shape.Follow == null || fade >= 1f)
            {
                _renderer.enabled = false;
                enabled = false;
                return;
            }
            if (local < 0f)
                return;

            float sweep = Mathf.Clamp01(local / duration);
            float arc = _shape.Arc;
            float head = Mathf.Lerp(-arc * 0.5f, arc * 0.5f, 1f - (1f - sweep) * (1f - sweep));
            float tail = Mathf.Lerp(Mathf.Max(-arc * 0.5f, head - arc * Tail), head, fade);
            float sign = _shape.Clockwise ? 1f : -1f;

            Vector3 forward = _shape.Forward.sqrMagnitude > 0.0001f || !_following ? _shape.Forward : _shape.Follow.forward;
            forward.y = 0f;
            Quaternion facing = Quaternion.LookRotation(forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward)
                                * Quaternion.Euler(0f, _shape.Yaw, _shape.Roll);
            Vector3 center = _following ? _shape.Follow.position : _shape.Position;
            transform.SetPositionAndRotation(center + Vector3.up * _shape.Height, facing);

            float alpha = 1f - fade;
            for (int i = 0; i <= Segments; i++)
            {
                float k = i / (float)Segments;
                Vector3 direction = Quaternion.Euler(0f, Mathf.Lerp(tail, head, k) * sign, 0f) * Vector3.forward;
                float width = _shape.Width * Mathf.Sin(Mathf.PI * Mathf.Clamp(0.08f + k * 0.88f, 0f, 1f)) * (1f - 0.5f * fade);
                Set(i * 3, direction * _shape.Radius, _shape.Finisher ? HeavyOuter : Outer, alpha);
                Set(i * 3 + 1, direction * (_shape.Radius - width * 0.35f), _shape.Finisher ? HeavyMiddle : Middle, alpha);
                Set(i * 3 + 2, direction * (_shape.Radius - width), _shape.Finisher ? HeavyInner : Inner, alpha);
            }

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
            _renderer.enabled = true;
        }

        private void Set(int index, Vector3 point, Color color, float alpha)
        {
            _vertices[index] = point;
            color.a *= alpha;
            _colors[index] = color;
        }

        private void OnDestroy() => Destroy(_mesh);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Pool.Clear();
    }
}
