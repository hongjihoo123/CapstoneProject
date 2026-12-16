using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public sealed class CampArm
    {
        public readonly Transform Shoulder, Upper, Fore, Hand;
        private readonly Transform _index, _middle, _pinky, _thumb;
        private readonly Transform[][] _fingers;
        private readonly Transform[] _thumbChain;

        public CampArm(Transform root, string side)
        {
            Shoulder = CampBones.Find(root, side + "Shoulder");
            Upper = CampBones.Find(root, side + "Arm");
            Fore = CampBones.Find(root, side + "ForeArm");
            Hand = CampBones.Find(root, side + "Hand");
            _index = CampBones.Find(root, side + "HandIndex1");
            _middle = CampBones.Find(root, side + "HandMiddle1");
            _pinky = CampBones.Find(root, side + "HandPinky1");
            _thumb = CampBones.Find(root, side + "HandThumb2");
            string[] names = { "Index", "Middle", "Ring", "Pinky" };
            _fingers = new Transform[names.Length][];
            for (int i = 0; i < names.Length; i++)
                _fingers[i] = Chain(root, side + "Hand" + names[i]);
            _thumbChain = Chain(root, side + "HandThumb");
        }

        private static Transform[] Chain(Transform root, string prefix)
        {
            var chain = new Transform[4];
            for (int i = 0; i < 4; i++)
                chain[i] = CampBones.Find(root, prefix + (i + 1));
            return chain;
        }

        public bool Valid => Upper != null && Fore != null && Hand != null;

        public float Length => Vector3.Distance(Upper.position, Fore.position) + Vector3.Distance(Fore.position, Hand.position);

        public Vector3 Palm => _middle != null ? Vector3.Lerp(Hand.position, _middle.position, 0.75f) : Hand.position;

        public Vector3 FingerDir => _middle != null ? (_middle.position - Hand.position).normalized : (Hand.position - Fore.position).normalized;

        public Vector3 PalmNormal
        {
            get
            {
                if (_index == null || _pinky == null)
                    return Vector3.down;
                Vector3 n = Vector3.Cross(_index.position - Hand.position, _pinky.position - Hand.position).normalized;
                if (_thumb != null && Vector3.Dot(n, _thumb.position - Hand.position) < 0f)
                    n = -n;
                return n;
            }
        }

        public Vector3 GripAxis => Vector3.Cross(FingerDir, PalmNormal).normalized;

        public void Reach(Vector3 palmTarget, Vector3 pole, float weight)
        {
            if (!Valid || weight <= 0.001f)
                return;
            Quaternion u = Upper.localRotation, f = Fore.localRotation;
            for (int i = 0; i < 2; i++)
                LimbIK.Solve(Upper, Fore, Hand, palmTarget - (Palm - Hand.position), pole);
            if (weight < 0.999f)
            {
                Upper.localRotation = Quaternion.Slerp(u, Upper.localRotation, weight);
                Fore.localRotation = Quaternion.Slerp(f, Fore.localRotation, weight);
            }
        }

        public void Curl(float amount)
        {
            if (amount <= 0.001f || _index == null || _pinky == null)
                return;
            Vector3 n = PalmNormal;
            foreach (Transform[] finger in _fingers)
                Bend(finger, n, amount, 62f, 78f, 55f);
            Bend(_thumbChain, n, amount * 0.6f, 15f, 30f, 25f);
        }

        private static void Bend(Transform[] chain, Vector3 normal, float amount, float a0, float a1, float a2)
        {
            float[] angles = { a0, a1, a2 };
            for (int i = 0; i < 3; i++)
            {
                Transform bone = chain[i], child = chain[i + 1];
                if (bone == null || child == null)
                    return;
                Vector3 d = child.position - bone.position;
                if (d.sqrMagnitude < 1e-10f)
                    return;
                Vector3 to = Vector3.RotateTowards(d, normal * d.magnitude, angles[i] * amount * Mathf.Deg2Rad, 0f);
                bone.rotation = Quaternion.FromToRotation(d, to) * bone.rotation;
            }
        }
    }

    public static class CampBones
    {
        public static Transform Find(Transform root, string bone)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == bone || t.name.EndsWith(":" + bone, System.StringComparison.Ordinal))
                    return t;
            }
            return null;
        }

        public static void Look(Transform neck, Transform head, Vector3 from, Vector3 target, float weight)
        {
            if (weight <= 0.001f || head == null)
                return;
            Vector3 to = target - head.position;
            if (to.sqrMagnitude < 1e-6f)
                return;
            Quaternion turn = Quaternion.FromToRotation(from, to.normalized);
            Quaternion part = Quaternion.Slerp(Quaternion.identity, turn, weight * 0.5f);
            if (neck != null)
                neck.rotation = part * neck.rotation;
            head.rotation = part * head.rotation;
        }

        public static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
    }

    public static class LimbIK
    {
        public static void Solve(Transform upper, Transform fore, Transform hand, Vector3 target, Vector3 pole)
        {
            Vector3 a = upper.position, b = fore.position, c = hand.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            if (l1 < 1e-4f || l2 < 1e-4f)
                return;

            Vector3 toTarget = target - a;
            float dist = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(l1 - l2) + 0.001f, l1 + l2 - 0.001f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-8f ? toTarget.normalized : (c - a).normalized;
            float cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);

            Vector3 side = Vector3.ProjectOnPlane(pole - a, dir);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.ProjectOnPlane(b - a, dir);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.ProjectOnPlane(Vector3.down, dir);
            side.Normalize();

            Vector3 elbow = a + (dir * cosA + side * sinA) * l1;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, a + dir * dist - fore.position) * fore.rotation;
        }
    }
}
