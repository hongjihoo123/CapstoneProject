using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.Char.Visual
{
    public static class KnightFx
    {
        public static bool CanSlash => Library != null && Library.knightArc != null;
        public static Material ArcMaterial => CanSlash ? Library.knightArc : null;

        private static FxLibrary Library
        {
            get
            {
                using (FxLibrary.UseDefault())
                    return FxLibrary.Loaded;
            }
        }

        public static void Slash(in CrescentShape shape)
        {
            if (CanSlash)
                FxCrescent.Spawn(Library.knightArc, shape);
        }

        public static void CrossSlash(Transform follow, Vector3 forward, float radius, float arc, float width, float duration)
        {
            var shape = new CrescentShape
            {
                Follow = follow, Forward = forward, Radius = radius, Arc = arc, Width = width,
                Height = 0.9f, Duration = duration, Roll = 22f, Clockwise = true
            };
            Slash(shape);
            shape.Roll = -22f;
            shape.Clockwise = false;
            Slash(shape);
        }

        public static FxWhirl Whirl(Transform follow, float radius, float turnsPerSecond) =>
            CanSlash && follow != null ? FxWhirl.Spawn(Library.knightArc, follow, radius, turnsPerSecond) : null;

        public static void Spark(Vector3 position) => Spawn(Library != null ? Library.knightSpark : null, position);

        public static void Burst(Vector3 position) => Spawn(Library != null ? Library.knightBurst : null, position);

        public static void Chips(Vector3 ground) => Spawn(Library != null ? Library.knightChips : null, ground);

        private static void Spawn(GameObject prefab, Vector3 position)
        {
            if (prefab != null)
                Fx.Spawn(prefab, position, Quaternion.identity, 1f, Color.white);
        }
    }
}
