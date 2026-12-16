using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public static class ElementNodeFx
    {
        private const string Dir = "HJH/ElementNode/";
        private static readonly Dictionary<string, Object> Cache = new();

        public static T Load<T>(string name) where T : Object
        {
            if (!Cache.TryGetValue(name, out Object cached) || cached == null)
                Cache[name] = cached = Resources.Load<T>(Dir + name);
            return cached as T;
        }

        public static GameObject Spawn(string name, Vector3 position, float scale = 1f, float life = 2f, Quaternion? rotation = null)
        {
            var prefab = Load<GameObject>(name);
            if (prefab == null)
                return null;
            GameObject go = Object.Instantiate(prefab, position, rotation ?? Quaternion.identity);
            go.transform.localScale = Vector3.one * scale;
            if (life > 0f)
                Object.Destroy(go, life);
            return go;
        }

        private static readonly Color WindTint = new(0.45f, 1f, 0.72f, 1f);

        public static FxHandle Real(string name, Vector3 at, float scale, float life, Quaternion? rotation = null, Color? tint = null)
        {
            if (!Cache.TryGetValue(name, out Object cached) || cached == null)
                Cache[name] = cached = Resources.Load<GameObject>("HJH/PbrFx/FX_" + name);
            var prefab = cached as GameObject;
            if (prefab == null)
                return null;
            FxHandle handle = Fx.HoldPrefab(prefab, at, rotation ?? Quaternion.identity, scale, tint ?? Color.white);
            Fx.After(life, () => handle?.Kill());
            return handle;
        }

        public static void Geyser(Vector3 ground, float scale = 1f) => Real("Water_PbrBurst", ground, scale * 1.2f, 1.6f);

        public static void Splash(Vector3 at, float scale = 1f) => Real("Water_PbrHit", at, scale, 0.9f);

        public static void Bubble(Transform target, float time)
        {
            FxHandle handle = Real("Water_BubblePbr", target.position + Vector3.up, 0.75f, time);
            if (handle != null)
                Fx.FollowFor(handle, target, Vector3.up, time);
        }

        public static void Wave(Vector3 ground, Vector3 direction, float distance, float time)
        {
            direction.y = 0f;
            direction.Normalize();
            FxHandle handle = Real("Water_WavePbr", ground, 0.75f, time + 0.25f, Quaternion.LookRotation(direction));
            if (handle != null)
                new GameObject("WaveCarry").AddComponent<FxCarry>().Setup(handle, ground, direction * (distance / time), time);
        }

        public static void Tsunami(Vector3 ground, float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                Wave(ground + direction, direction, radius, 0.45f);
            }
            Real("Water_WhirlpoolPbr", ground, radius * 0.4f, 1.2f);
            Geyser(ground, 1.7f);
        }

        public static void WindHit(Vector3 at, float scale = 1f) => Real("Wind_PbrHit", at, scale, 0.9f, null, WindTint);

        public static void Tornado(Vector3 ground, float scale, float time, Vector3 drift = default)
        {
            FxHandle handle = Real("Wind_TornadoHelix", ground, scale * 0.8f, time, null, WindTint);
            if (handle != null && drift != Vector3.zero)
                new GameObject("TornadoCarry").AddComponent<FxCarry>().Setup(handle, ground, drift, time);
        }

        public static void Blade(Vector3 from, Func<Vector3> target, float scale, float time, Action arrive, bool comeBack = false, Func<Vector3> home = null)
        {
            GameObject go = Spawn("FX_Wind_Blade", from, scale, 0f);
            if (go == null)
            {
                arrive?.Invoke();
                return;
            }
            go.AddComponent<FxThrown>().Setup(target, time, 0f, arrive, comeBack ? home : null, Random.Range(-1.6f, 1.6f));
        }

        public static void Spikes(Vector3 ground, float scale = 1f)
        {
            Spawn("FX_Earth_Spikes", ground, scale, 1.8f);
            Real("Earth_PbrHit", ground, scale * 0.7f, 1.2f);
        }

        public static void SpikeLine(Vector3 ground, Vector3 direction, int count, float step)
        {
            direction.y = 0f;
            direction.Normalize();
            for (int i = 1; i <= count; i++)
            {
                Vector3 at = ground + direction * (step * i);
                float size = 0.55f + 0.09f * i;
                Fx.After(0.06f * i, () => Spikes(at, size));
            }
        }

        public static void Quake(Vector3 ground, float scale, float time) => Real("Earth_QuakePbr", ground, scale * 1.1f, time);

        public static void Boulder(Vector3 ground, Action land)
        {
            GameObject go = Spawn("FX_Earth_Boulder", ground + Vector3.up * 8f, 1f, 0.6f);
            if (go != null)
                go.AddComponent<FxDrop>().Setup(ground, 0.45f);
            Fx.After(0.45f, () =>
            {
                Spikes(ground, 1.5f);
                Real("Earth_PbrBurst", ground, 1.6f, 1.6f);
                land?.Invoke();
            });
        }

        public static void Rock(Vector3 from, Func<Vector3> target, float time, Action arrive)
        {
            GameObject go = Spawn("FX_Earth_Rock", from, 1f, 0f);
            if (go == null)
            {
                arrive?.Invoke();
                return;
            }
            go.AddComponent<FxThrown>().Setup(target, time, 500f, arrive, null, Random.Range(-0.8f, 0.8f));
        }

        public static GameObject CrackMark(Transform target)
        {
            GameObject go = Spawn("FX_Earth_Crack", target.position + Vector3.up * 0.06f, 1f, 0f);
            if (go != null)
                go.AddComponent<FxTrackTarget>().Setup(target, Vector3.up * 0.06f);
            return go;
        }

        public static FxOrbit Orbit(Transform target, string item, float height, float radius, float speed) =>
            new GameObject("Orbit " + item).AddComponent<FxOrbit>().Setup(target, item, height, radius, speed);

        private static readonly Stack<FxZap> Zaps = new();
        private static readonly Dictionary<string, Stack<GameObject>> Pool = new();

        public static void Zap(Vector3 from, Vector3 to, float width = 0.055f)
        {
            var material = Load<Material>("M_Line");
            if (material == null)
                return;
            FxZap zap = null;
            while (Zaps.Count > 0 && zap == null)
                zap = Zaps.Pop();
            if (zap == null)
                zap = new GameObject("Zap").AddComponent<FxZap>();
            zap.gameObject.SetActive(true);
            zap.Setup(from, to, width, 0.17f, material);
        }

        public static void Release(FxZap zap)
        {
            zap.gameObject.SetActive(false);
            Zaps.Push(zap);
        }

        private static void Pooled(string name, Vector3 at, float scale, float life)
        {
            if (!Pool.TryGetValue(name, out Stack<GameObject> free))
                Pool[name] = free = new Stack<GameObject>();
            GameObject go = null;
            while (free.Count > 0 && go == null)
                go = free.Pop();
            if (go == null)
                go = Spawn(name, at, scale, 0f);
            if (go == null)
                return;
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            go.SetActive(true);
            foreach (ParticleSystem system in go.GetComponentsInChildren<ParticleSystem>())
            {
                system.Clear();
                system.Play();
            }
            Fx.After(life, () =>
            {
                if (go == null)
                    return;
                go.SetActive(false);
                free.Push(go);
            });
        }

        public static void Pop(Vector3 at, float scale = 1f)
        {
            Pooled("FX_Light_Pop", at, scale, 0.6f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 out_ = Quaternion.Euler(Random.Range(-20f, 35f), i * 120f + Random.Range(-40f, 40f), 0f) * Vector3.forward;
                Zap(at, at + out_ * Random.Range(1f, 1.9f) * scale, 0.045f);
            }
        }

        public static void Spark(Vector3 at, float scale = 1f) => Pooled("FX_Light_Spark", at, scale, 0.3f);
    }

    public sealed class FxCarry : MonoBehaviour
    {
        private FxHandle _handle;
        private Vector3 _at, _velocity;
        private float _until;

        public void Setup(FxHandle handle, Vector3 from, Vector3 velocity, float time)
        {
            _handle = handle;
            _at = from;
            _velocity = velocity;
            _until = Time.time + time;
        }

        private void Update()
        {
            if (Time.time >= _until)
            {
                Destroy(gameObject);
                return;
            }
            _at += _velocity * Time.deltaTime;
            _handle.MoveTo(_at);
        }
    }

    public sealed class FxTrackTarget : MonoBehaviour
    {
        private Transform _target;
        private Vector3 _offset;

        public void Setup(Transform target, Vector3 offset)
        {
            _target = target;
            _offset = offset;
        }

        private void LateUpdate()
        {
            if (_target == null)
                Destroy(gameObject);
            else
                transform.position = _target.position + _offset;
        }
    }

    public sealed class FxDrop : MonoBehaviour
    {
        private Vector3 _from, _to;
        private float _time, _age;

        public void Setup(Vector3 to, float time)
        {
            _from = transform.position;
            _to = to;
            _time = time;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _time);
            transform.position = Vector3.Lerp(_from, _to, t * t);
            transform.Rotate(220f * Time.deltaTime, 90f * Time.deltaTime, 0f);
        }
    }

    public sealed class FxThrown : MonoBehaviour
    {
        private Func<Vector3> _target, _home;
        private Vector3 _from, _last;
        private Action _arrive;
        private float _time, _age, _spin, _curve;

        public void Setup(Func<Vector3> target, float time, float spin, Action arrive, Func<Vector3> home, float curve)
        {
            _from = transform.position;
            _target = target;
            _time = time;
            _spin = spin;
            _arrive = arrive;
            _home = home;
            _curve = curve;
            _last = _from;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _time);
            _last = _target();
            Vector3 side = Vector3.Cross(Vector3.up, (_last - _from).normalized);
            transform.position = Vector3.Lerp(_from, _last, t) + side * (Mathf.Sin(t * Mathf.PI) * _curve) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f);
            Vector3 step = _last - transform.position;
            step.y = 0f;
            if (_spin != 0f)
                transform.Rotate(0f, _spin * Time.deltaTime, 0f, Space.World);
            else if (step.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(step);
            if (t < 1f)
                return;

            _arrive?.Invoke();
            if (_home != null)
            {
                Func<Vector3> home = _home;
                Setup(home, _time * 1.1f, _spin, _arrive, null, -_curve);
                _age = 0f;
                return;
            }
            Destroy(gameObject);
        }
    }

    public sealed class FxOrbit : MonoBehaviour
    {
        private readonly List<GameObject> _items = new();
        private Transform _target;
        private string _item;
        private float _height, _radius, _speed, _angle;

        public int Count => _items.Count;

        public FxOrbit Setup(Transform target, string item, float height, float radius, float speed)
        {
            _target = target;
            _item = item;
            _height = height;
            _radius = radius;
            _speed = speed;
            return this;
        }

        public void SetCount(int count, float scale = 1f)
        {
            while (_items.Count > count)
            {
                Destroy(_items[^1]);
                _items.RemoveAt(_items.Count - 1);
            }
            while (_items.Count < count)
            {
                GameObject go = ElementNodeFx.Spawn(_item, transform.position, scale, 0f);
                if (go == null)
                    return;
                go.transform.SetParent(transform, true);
                _items.Add(go);
            }
            Place();
        }

        public Vector3 ItemPosition(int index) => index < _items.Count ? _items[index].transform.position : transform.position;

        private void LateUpdate()
        {
            if (_target == null)
            {
                Destroy(gameObject);
                return;
            }
            _angle += _speed * Time.deltaTime;
            Place();
        }

        private void Place()
        {
            if (_target == null)
                return;
            transform.position = _target.position + Vector3.up * _height;
            for (int i = 0; i < _items.Count; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, _angle + i * 360f / _items.Count, 0f);
                _items[i].transform.SetPositionAndRotation(transform.position + turn * Vector3.forward * _radius, turn);
            }
        }
    }

    public sealed class FxZap : MonoBehaviour
    {
        private const int Points = 8;
        private const int Lines = 3;
        private const float Jitter = 0.035f;
        private static readonly Color Glow = new(0.42f, 0.5f, 1f, 0.75f);
        private static readonly Color Core = new(0.97f, 0.98f, 1f, 1f);

        private readonly LineRenderer[] _lines = new LineRenderer[Lines];
        private readonly float[] _widths = new float[Lines];
        private readonly Vector3[] _points = new Vector3[Points];
        private Vector3 _from, _to;
        private float _life, _age, _next;

        public void Setup(Vector3 from, Vector3 to, float width, float life, Material material)
        {
            _from = from;
            _to = to;
            _life = life;
            _age = _next = 0f;
            for (int i = 0; i < Lines; i++)
            {
                if (_lines[i] == null)
                {
                    var line = new GameObject("Line").AddComponent<LineRenderer>();
                    line.transform.SetParent(transform, false);
                    line.useWorldSpace = true;
                    line.positionCount = Points;
                    line.sortingOrder = i;
                    _lines[i] = line;
                }
                _lines[i].sharedMaterial = material;
                _widths[i] = width * (i == 0 ? 3f : i == 1 ? 1f : 0.5f);
            }
            Shape();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _next)
                Shape();
            float fade = 1f - Mathf.Clamp01(_age / _life);
            for (int i = 0; i < _lines.Length; i++)
            {
                Color color = i == 1 ? Core : Glow;
                color.a *= Mathf.Sqrt(fade);
                _lines[i].widthMultiplier = _widths[i] * (0.4f + 0.6f * fade);
                _lines[i].startColor = color;
                _lines[i].endColor = color;
            }
            if (_age >= _life)
                ElementNodeFx.Release(this);
        }

        private void Shape()
        {
            _next = _age + Jitter;
            Vector3 along = _to - _from;
            Vector3 side = Vector3.Cross(along, Vector3.up).sqrMagnitude > 0.01f ? Vector3.Cross(along, Vector3.up).normalized : Vector3.right;
            Vector3 lift = Vector3.Cross(side, along).normalized;
            float spread = Mathf.Min(0.34f, along.magnitude * 0.13f);
            for (int line = 0; line < Lines; line++)
            {
                if (line != 1)
                    for (int i = 0; i < Points; i++)
                    {
                        float t = i / (Points - 1f);
                        float zig = i % 2 == 0 ? 1f : -1f;
                        float pinch = Mathf.Sin(t * Mathf.PI);
                        float wide = line >= 2 ? 1.9f : 1f;
                        _points[i] = _from + along * t + (side * zig * Random.Range(0.2f, 1f) + lift * Random.Range(-1f, 1f)) * spread * wide * pinch;
                    }
                _lines[line].SetPositions(_points);
                if (line == 0)
                    _lines[1].SetPositions(_points);
            }
        }
    }
}
