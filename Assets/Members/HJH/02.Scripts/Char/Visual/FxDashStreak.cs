using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class FxDashStreak : MonoBehaviour
    {
        private const float FadeTime = 0.24f;
        private const float SmearInterval = 0.04f;
        private const float SmearLife = 0.26f;
        private const float SmearStretch = 2.3f;
        private const int MaxSmears = 5;

        private static readonly Vector3[] Offsets =
        {
            new(-0.32f, 1.35f, 0f), new(0.28f, 1.0f, 0f), new(-0.12f, 0.65f, 0f),
            new(0.4f, 0.4f, 0f), new(-0.42f, 0.2f, 0f),
        };
        private static readonly float[] Widths = { 0.18f, 0.3f, 0.16f, 0.13f, 0.11f };
        private static readonly Color Shade = new(0.03f, 0.02f, 0.05f, 0.6f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly List<FxDashStreak> Pool = new();
        private static Material _smearMaterial;

        private sealed class Smear
        {
            public GameObject Root;
            public readonly List<Mesh> Meshes = new();
            public readonly List<MeshRenderer> Renderers = new();
            public float Age;
        }

        private readonly List<Smear> _smears = new();
        private LineRenderer[] _lines;
        private MaterialPropertyBlock _block;
        private Transform _target;
        private Vector3 _start, _head, _direction;
        private Color _color;
        private float _fade, _nextSmear;
        private int _spawned;
        private bool _ended;

        public static FxDashStreak Begin(Material material, Transform target, Color color)
        {
            if (material == null || target == null)
                return null;

            Pool.RemoveAll(s => s == null);
            FxDashStreak streak = null;
            foreach (FxDashStreak candidate in Pool)
                if (!candidate.gameObject.activeSelf)
                {
                    streak = candidate;
                    break;
                }

            if (streak == null)
            {
                streak = new GameObject("[DashStreak]").AddComponent<FxDashStreak>();
                streak.Setup(material);
                Pool.Add(streak);
            }

            streak.Play(target, color);
            return streak;
        }

        public void End() => _ended = true;

        private void Setup(Material material)
        {
            _block = new MaterialPropertyBlock();
            _lines = new LineRenderer[Offsets.Length];
            for (int i = 0; i < _lines.Length; i++)
                _lines[i] = Line(material);
        }

        private LineRenderer Line(Material material)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = 3;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = 0;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.25f));
            return line;
        }

        private void Play(Transform target, Color color)
        {
            _target = target;
            _color = color;
            _start = _head = target.position;
            _direction = target.forward;
            _fade = 0f;
            _nextSmear = 0f;
            _spawned = 0;
            _ended = false;
            gameObject.SetActive(true);
            LateUpdate();
        }

        private void LateUpdate()
        {
            float delta = Time.deltaTime;
            if (!_ended && _target == null)
                _ended = true;

            if (!_ended)
            {
                _head = _target.position;
                Vector3 moved = _head - _start;
                moved.y = 0f;
                if (moved.sqrMagnitude > 0.01f)
                    _direction = moved.normalized;

                _nextSmear -= delta;
                if (_nextSmear <= 0f && _spawned < MaxSmears)
                {
                    _nextSmear = SmearInterval;
                    _spawned++;
                    SpawnSmear();
                }
            }
            else
            {
                _fade += delta;
            }

            float k = Mathf.Clamp01(_fade / FadeTime);
            Draw(k);
            bool smearing = TickSmears(delta);
            if (_ended && k >= 1f && !smearing)
                gameObject.SetActive(false);
        }

        private void Draw(float k)
        {
            float alpha = 1f - k;
            Vector3 tail = Vector3.Lerp(_start, _head, k * 0.85f);
            Vector3 side = Vector3.Cross(Vector3.up, _direction);

            for (int i = 0; i < _lines.Length; i++)
            {
                Vector3 offset = side * Offsets[i].x + Vector3.up * Offsets[i].y;
                Color color = i == 1 ? Color.Lerp(_color, Color.white, 0.6f) : Color.Lerp(_color, Color.white, 0.15f);
                SetLine(_lines[i], tail + offset, _head + offset - _direction * (0.15f + 0.1f * i),
                    Widths[i] * (1f - 0.6f * k), color, alpha);
            }
        }

        private static void SetLine(LineRenderer line, Vector3 tail, Vector3 head, float width, Color color, float alpha)
        {
            line.SetPosition(0, tail);
            line.SetPosition(1, Vector3.Lerp(tail, head, 0.7f));
            line.SetPosition(2, head);
            line.widthMultiplier = width;
            line.startColor = new Color(color.r, color.g, color.b, 0f);
            line.endColor = new Color(color.r, color.g, color.b, alpha);
        }

        private void SpawnSmear()
        {
            Material material = SmearMaterial();
            if (material == null)
                return;

            var smear = new Smear { Root = new GameObject("Smear") };
            smear.Root.transform.SetPositionAndRotation(_target.position, Quaternion.LookRotation(_direction));

            foreach (SkinnedMeshRenderer skin in _target.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled)
                    continue;
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
                part.transform.SetParent(smear.Root.transform, true);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var meshRenderer = part.GetComponent<MeshRenderer>();
                var materials = new Material[mesh.subMeshCount];
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = material;
                meshRenderer.sharedMaterials = materials;
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
                smear.Meshes.Add(mesh);
                smear.Renderers.Add(meshRenderer);
            }

            smear.Root.transform.localScale = new Vector3(0.85f, 0.95f, SmearStretch);
            _smears.Add(smear);
            Paint(smear);
        }

        private bool TickSmears(float delta)
        {
            for (int i = _smears.Count - 1; i >= 0; i--)
            {
                Smear smear = _smears[i];
                smear.Age += delta;
                if (smear.Age >= SmearLife)
                {
                    Release(smear);
                    _smears.RemoveAt(i);
                }
                else
                {
                    Paint(smear);
                }
            }
            return _smears.Count > 0;
        }

        private void Paint(Smear smear)
        {
            Color color = Color.Lerp(Shade, _color, 0.12f);
            color.a = 0.85f * (1f - smear.Age / SmearLife);
            _block.SetColor(BaseColor, color);
            foreach (MeshRenderer meshRenderer in smear.Renderers)
                meshRenderer.SetPropertyBlock(_block);
        }

        private static void Release(Smear smear)
        {
            foreach (Mesh mesh in smear.Meshes)
                Destroy(mesh);
            if (smear.Root != null)
                Destroy(smear.Root);
        }

        private static Material SmearMaterial()
        {
            if (_smearMaterial != null)
                return _smearMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                return null;

            _smearMaterial = new Material(shader) { hideFlags = HideFlags.DontSave, name = "DashSmear" };
            _smearMaterial.SetFloat("_Surface", 1f);
            _smearMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            _smearMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            _smearMaterial.SetFloat("_ZWrite", 0f);
            _smearMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _smearMaterial.renderQueue = (int)RenderQueue.Transparent;
            return _smearMaterial;
        }

        private void OnDestroy()
        {
            foreach (Smear smear in _smears)
                Release(smear);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Pool.Clear();
    }
}
