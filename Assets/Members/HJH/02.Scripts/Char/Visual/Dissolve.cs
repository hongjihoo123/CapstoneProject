using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public sealed class Dissolve : MonoBehaviour
    {
        private const string ShaderPath = "HJH/EnemyDissolve";
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static Shader _shader;

        private readonly List<Material> _materials = new();
        private readonly List<Renderer> _renderers = new();
        private Color _edge;
        private float _delay;
        private float _duration;
        private float _time;
        private bool _swapped;

        public static void Begin(Component target, Color edge, float delay, float duration)
        {
            if (target == null || target.TryGetComponent(out Dissolve _))
                return;

            if (_shader == null)
                _shader = Resources.Load<Shader>(ShaderPath);
            if (_shader == null)
                return;

            var dissolve = target.gameObject.AddComponent<Dissolve>();
            dissolve._edge = edge;
            dissolve._delay = delay;
            dissolve._duration = Mathf.Max(0.05f, duration);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time < _delay)
                return;

            if (!_swapped)
                Swap();

            float t = Mathf.Clamp01((_time - _delay) / _duration);
            foreach (Material material in _materials)
                material.SetFloat(DissolveId, t * 1.05f);

            if (t < 1f)
                return;

            foreach (Renderer r in _renderers)
            {
                if (r != null)
                    r.enabled = false;
            }
            enabled = false;
        }

        private void Swap()
        {
            _swapped = true;
            if (TryGetComponent(out HitFlash flash))
                flash.enabled = false;

            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r is not (MeshRenderer or SkinnedMeshRenderer) || !r.enabled)
                    continue;

                Material[] originals = r.sharedMaterials;
                var replaced = new Material[originals.Length];
                for (int i = 0; i < originals.Length; i++)
                    replaced[i] = Copy(originals[i]);
                r.sharedMaterials = replaced;
                r.SetPropertyBlock(null);
                _renderers.Add(r);
            }
        }

        private Material Copy(Material source)
        {
            var material = new Material(_shader) { hideFlags = HideFlags.HideAndDontSave };
            if (source != null)
            {
                Texture texture = source.HasProperty(BaseMapId) ? source.GetTexture(BaseMapId) : source.mainTexture;
                if (texture != null)
                    material.SetTexture(BaseMapId, texture);
                if (source.HasProperty(BaseColorId))
                    material.SetColor(BaseColorId, source.GetColor(BaseColorId));
            }
            material.SetColor(EdgeColorId, _edge);
            _materials.Add(material);
            return material;
        }

        private void OnDestroy()
        {
            foreach (Material material in _materials)
                Destroy(material);
        }
    }
}
