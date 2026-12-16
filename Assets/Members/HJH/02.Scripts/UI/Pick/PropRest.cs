using System.Collections.Generic;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class PropRest : MonoBehaviour
    {
        [SerializeField, Tooltip("이름이 이걸로 시작하는 손 소품을 내려 둠")] private string prefix = "Axe";
        [SerializeField, Tooltip("날이 향할 방향: 아래 + 바깥 + 앞")] private Vector3 restDirection = new(0.35f, -1f, 0.25f);

        private readonly List<(Transform prop, Vector3 localAxis)> _props = new();
        private Transform _facing;

        public void Bind(Transform facing)
        {
            _facing = facing;
            _props.Clear();
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith(prefix) || filter.sharedMesh == null)
                    continue;
                Bounds b = filter.sharedMesh.bounds;
                Vector3 axis = b.center;
                if (axis.sqrMagnitude < 1e-6f)
                {
                    Vector3 s = b.size;
                    axis = s.x >= s.y && s.x >= s.z ? Vector3.right : s.y >= s.z ? Vector3.up : Vector3.forward;
                }
                _props.Add((filter.transform, axis.normalized));
            }
        }

        private void LateUpdate() => Apply();

        public void Apply()
        {
            if (_facing == null)
                return;
            foreach (var (prop, localAxis) in _props)
            {
                if (prop == null)
                    continue;
                Vector3 local = _facing.InverseTransformPoint(prop.position);
                float side = local.x >= 0f ? 1f : -1f;
                Vector3 want = _facing.TransformDirection(new Vector3(restDirection.x * side, restDirection.y, restDirection.z)).normalized;
                Vector3 now = prop.TransformDirection(localAxis);
                prop.rotation = Quaternion.FromToRotation(now, want) * prop.rotation;
            }
        }
    }
}
