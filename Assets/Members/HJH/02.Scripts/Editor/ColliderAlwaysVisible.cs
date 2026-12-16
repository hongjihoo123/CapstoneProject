using UnityEditor;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Editor
{
    public static class ColliderAlwaysVisible
    {
        private const string PrefKey = "HJH_ColliderAlwaysVisible";
        private const string MenuPath = "HJH/콜라이더 항상 보기";
        private static readonly Color Fill = new Color(0.2f, 1f, 0.3f, 0.12f);
        private static readonly Color Line = new Color(0.4f, 1f, 0.5f, 1f);

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem(MenuPath)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            SceneView.RepaintAll();
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawBox(BoxCollider c, GizmoType type)
        {
            if (!Enabled || !c.enabled) return;
            var old = Gizmos.matrix;
            Gizmos.matrix = c.transform.localToWorldMatrix;
            Gizmos.color = Fill;
            Gizmos.DrawCube(c.center, c.size);
            Gizmos.color = Line;
            Gizmos.DrawWireCube(c.center, c.size);
            Gizmos.matrix = old;
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawSphere(SphereCollider c, GizmoType type)
        {
            if (!Enabled || !c.enabled) return;
            var old = Gizmos.matrix;
            Gizmos.matrix = c.transform.localToWorldMatrix;
            Gizmos.color = Line;
            Gizmos.DrawWireSphere(c.center, c.radius);
            Gizmos.matrix = old;
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawCapsule(CapsuleCollider c, GizmoType type)
        {
            if (!Enabled || !c.enabled) return;
            var old = Gizmos.matrix;
            Gizmos.matrix = c.transform.localToWorldMatrix;
            Gizmos.color = Line;
            var size = c.direction == 0 ? new Vector3(c.height, c.radius * 2, c.radius * 2)
                     : c.direction == 1 ? new Vector3(c.radius * 2, c.height, c.radius * 2)
                     : new Vector3(c.radius * 2, c.radius * 2, c.height);
            Gizmos.DrawWireCube(c.center, size);
            Gizmos.matrix = old;
        }
    }
}
